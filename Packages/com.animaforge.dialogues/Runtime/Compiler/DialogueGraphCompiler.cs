using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Turns a saved graph (nodes, ports and connections) into the <see cref="DialogueGraphAsset"/> the
    /// <see cref="DialogueRunner"/> plays.
    /// <para>
    /// Flow connections become <c>Next</c>, <c>Fallback</c>, choice <c>Next</c> or generic <c>Links</c>. Event nodes
    /// attached to OnStart/OnEnd become event IDs on the owning node, and Condition nodes attached to a choice
    /// become that choice's <c>Condition</c>. Event and Condition nodes themselves are listed once, in the
    /// asset-level <c>Events</c> and <c>Conditions</c> lists, and are not part of <c>Nodes</c>. Bridges disappear:
    /// the nodes on both sides are linked directly.
    /// </para>
    /// </summary>
    public class DialogueGraphCompiler
    {
        private readonly Dictionary<string, IDialogueNodeCompiler> _nodeCompilers =
            new Dictionary<string, IDialogueNodeCompiler>();

        public DialogueGraphCompiler(IEnumerable<IDialogueNodeCompiler> nodeCompilers = null)
        {
            if (nodeCompilers == null)
                return;

            foreach (IDialogueNodeCompiler compiler in nodeCompilers)
            {
                if (compiler == null)
                    continue;

                if (_nodeCompilers.ContainsKey(compiler.TypeId))
                    Debug.LogError($"Two node compilers handle the type '{compiler.TypeId}'. {compiler.GetType().Name} is ignored.");
                else
                    _nodeCompilers.Add(compiler.TypeId, compiler);
            }
        }

        /// <summary>
        /// Builds an in-memory dialogue from the graph. The graph is not changed.
        /// The caller owns the returned object and destroys it when done.
        /// </summary>
        public DialogueGraphAsset Compile(DSDialogueGraphData graph)
        {
            if (graph == null)
                throw new ArgumentNullException(nameof(graph));

            var asset = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            asset.name = graph.GraphName;
            asset.GraphName = graph.GraphName;
            asset.Version = graph.Version;

            var links = new GraphLinks(graph);

            foreach (NodeData node in graph.Nodes)
            {
                switch (node.TypeId)
                {
                    case NodeTypeIds.BRIDGE:
                        break;
                    case NodeTypeIds.EVENT:
                        asset.Events.Add(new DialogueEventBase { Id = node.Id, UndoOnRewind = node.IsUndoneOnRewind });
                        break;
                    case NodeTypeIds.CONDITION:
                        asset.Conditions.Add(new DialogueConditionBase { Id = node.Id });
                        break;
                    default:
                        asset.Nodes.Add(CompileNode(node, links));
                        break;
                }
            }

            foreach (DSGroupData group in graph.Groups)
            {
                var entry = new DialogueGroupEntry { Title = group.Title };
                entry.NodeIds.AddRange(group.NodeIds.Where(links.IsFlowNode));
                asset.Groups.Add(entry);
            }

            asset.Start = FindStart(graph, links);

            return asset;
        }

        private DialogueNodeEntry CompileNode(NodeData node, GraphLinks links)
        {
            var entry = new DialogueNodeEntry
            {
                Id = node.Id,
                Type = node.TypeId,
                Group = links.GetGroupTitle(node.GroupId),
                Speaker = node.Speaker.Trim()
            };

            entry.OnStart.AddRange(links.GetEvents(node.Id, PortIds.ON_START));
            entry.OnEnd.AddRange(links.GetEvents(node.Id, PortIds.ON_END));

            switch (node.TypeId)
            {
                case NodeTypeIds.TEXT:
                    entry.Text = node.Text;
                    entry.Next = links.GetFlowTarget(node.Id, PortIds.EXIT);
                    break;

                case NodeTypeIds.CHOICE:
                    entry.Speaker = string.Empty; // always the player's turn
                    CompileChoices(node, entry, links);
                    break;

                default:
                    CompileCustomNode(node, entry, links);
                    break;
            }

            return entry;
        }

        private static void CompileChoices(NodeData node, DialogueNodeEntry entry, GraphLinks links)
        {
            entry.Fallback = links.GetFlowTarget(node.Id, PortIds.FALLBACK);

            if (node.Choices == null)
                return;

            foreach (ChoiceData choice in node.Choices)
            {
                entry.Choices.Add(new DialogueChoiceEntry
                {
                    Text = choice.Text,
                    Condition = links.GetCondition(node.Id, PortIds.ChoiceCondition(choice.Id)),
                    Next = links.GetFlowTarget(node.Id, PortIds.ChoiceExit(choice.Id))
                });
            }
        }

        private void CompileCustomNode(NodeData node, DialogueNodeEntry entry, GraphLinks links)
        {
            foreach (DSConnectionData connection in links.GetOutgoingFlow(node.Id))
            {
                entry.Links.Add(new DialogueLink { Port = connection.SourcePortId, Target = connection.TargetNodeId });
            }

            if (!_nodeCompilers.TryGetValue(node.TypeId ?? string.Empty, out IDialogueNodeCompiler compiler))
                return;

            try
            {
                compiler.Compile(node, entry);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Node '{node.Id}' ({node.TypeId}) could not add its own data: {ex.Message}");
            }
        }

        // The node the dialogue starts with: the first node (by position) that no flow connection leads to.
        // When every node has an incoming link (a loop), the first node by position is used.
        private static string FindStart(DSDialogueGraphData graph, GraphLinks links)
        {
            List<NodeData> flowNodes = graph.Nodes
                .Where(n => links.IsFlowNode(n.Id))
                .OrderBy(n => n.Position.x)
                .ThenBy(n => n.Position.y)
                .ToList();

            NodeData start = flowNodes.FirstOrDefault(n => !links.HasIncomingFlow(n.Id)) ?? flowNodes.FirstOrDefault();
            return start?.Id ?? string.Empty;
        }

        /// <summary>
        /// Lookup tables over the saved connections, so compiling does not rescan them per node.
        /// </summary>
        private sealed class GraphLinks
        {
            private readonly Dictionary<string, NodeData> _nodes = new Dictionary<string, NodeData>();
            private readonly Dictionary<string, string> _groupTitles = new Dictionary<string, string>();
            private readonly Dictionary<string, string> _flowTargets = new Dictionary<string, string>();
            private readonly Dictionary<string, List<string>> _events = new Dictionary<string, List<string>>();
            private readonly Dictionary<string, string> _conditions = new Dictionary<string, string>();
            private readonly Dictionary<string, List<DSConnectionData>> _outgoingFlow =
                new Dictionary<string, List<DSConnectionData>>();
            private readonly HashSet<string> _hasIncomingFlow = new HashSet<string>();

            public GraphLinks(DSDialogueGraphData graph)
            {
                foreach (NodeData node in graph.Nodes)
                    _nodes[node.Id] = node;

                foreach (DSGroupData group in graph.Groups)
                    _groupTitles[group.Id] = group.Title;

                foreach (DSConnectionData connection in ResolveBridges(graph.Connections))
                {
                    switch (connection.Kind)
                    {
                        case PortKind.Flow:
                            AddFlow(connection);
                            break;
                        case PortKind.Event:
                            AddEvent(connection);
                            break;
                        case PortKind.Condition:
                            AddCondition(connection);
                            break;
                    }
                }
            }

            public bool IsFlowNode(string id) =>
                _nodes.TryGetValue(id ?? string.Empty, out NodeData node) &&
                node.TypeId != NodeTypeIds.EVENT && node.TypeId != NodeTypeIds.CONDITION &&
                node.TypeId != NodeTypeIds.BRIDGE;

            public bool HasIncomingFlow(string id) => _hasIncomingFlow.Contains(id);

            public string GetGroupTitle(string groupId) =>
                groupId != null && _groupTitles.TryGetValue(groupId, out string title) ? title : string.Empty;

            public string GetFlowTarget(string nodeId, string portId) =>
                _flowTargets.TryGetValue(Key(nodeId, portId), out string target) ? target : string.Empty;

            public IReadOnlyList<string> GetEvents(string nodeId, string portId) =>
                _events.TryGetValue(Key(nodeId, portId), out List<string> ids) ? ids : new List<string>();

            public string GetCondition(string nodeId, string portId) =>
                _conditions.TryGetValue(Key(nodeId, portId), out string id) ? id : string.Empty;

            public IReadOnlyList<DSConnectionData> GetOutgoingFlow(string nodeId) =>
                _outgoingFlow.TryGetValue(nodeId, out List<DSConnectionData> list)
                    ? list
                    : new List<DSConnectionData>();

            // Follows every connection that ends in a bridge to the real node behind it. Connections that start
            // at a bridge, and chains that end nowhere or loop, are dropped.
            private List<DSConnectionData> ResolveBridges(IReadOnlyList<DSConnectionData> connections)
            {
                // A bridge passes one connection through, so it has one outgoing connection.
                var leavingBridge = new Dictionary<string, DSConnectionData>();

                foreach (DSConnectionData connection in connections.Where(c => IsBridge(c.SourceNodeId)))
                    leavingBridge[connection.SourceNodeId] = connection;

                var result = new List<DSConnectionData>();

                foreach (DSConnectionData connection in connections)
                {
                    if (IsBridge(connection.SourceNodeId))
                        continue;

                    if (!IsBridge(connection.TargetNodeId))
                    {
                        result.Add(connection);
                        continue;
                    }

                    var visited = new HashSet<string>();
                    string current = connection.TargetNodeId;

                    while (visited.Add(current) && leavingBridge.TryGetValue(current, out DSConnectionData next))
                    {
                        if (!IsBridge(next.TargetNodeId))
                        {
                            result.Add(new DSConnectionData(connection.SourceNodeId, connection.SourcePortId,
                                next.TargetNodeId, next.TargetPortId, connection.Kind));
                            break;
                        }

                        current = next.TargetNodeId;
                    }
                }

                return result;
            }

            private void AddFlow(DSConnectionData connection)
            {
                // Connections that point at an Event/Condition node cannot be flow, but stay safe against bad data.
                if (!IsFlowNode(connection.SourceNodeId) || !IsFlowNode(connection.TargetNodeId))
                    return;

                string key = Key(connection.SourceNodeId, connection.SourcePortId);

                if (!_flowTargets.ContainsKey(key))
                    _flowTargets[key] = connection.TargetNodeId;

                if (!_outgoingFlow.TryGetValue(connection.SourceNodeId, out List<DSConnectionData> list))
                    _outgoingFlow[connection.SourceNodeId] = list = new List<DSConnectionData>();

                list.Add(connection);
                _hasIncomingFlow.Add(connection.TargetNodeId);
            }

            private void AddEvent(DSConnectionData connection)
            {
                // Owner = the node whose OnStart/OnEnd port holds the link; the other end is the Event node.
                bool sourceIsEvent = IsType(connection.SourceNodeId, NodeTypeIds.EVENT);
                bool targetIsEvent = IsType(connection.TargetNodeId, NodeTypeIds.EVENT);

                if (sourceIsEvent == targetIsEvent)
                    return;

                string eventId = sourceIsEvent ? connection.SourceNodeId : connection.TargetNodeId;
                string ownerId = sourceIsEvent ? connection.TargetNodeId : connection.SourceNodeId;
                string ownerPort = sourceIsEvent ? connection.TargetPortId : connection.SourcePortId;

                string key = Key(ownerId, ownerPort);

                if (!_events.TryGetValue(key, out List<string> ids))
                    _events[key] = ids = new List<string>();

                if (!ids.Contains(eventId))
                    ids.Add(eventId);
            }

            private void AddCondition(DSConnectionData connection)
            {
                bool sourceIsCondition = IsType(connection.SourceNodeId, NodeTypeIds.CONDITION);
                bool targetIsCondition = IsType(connection.TargetNodeId, NodeTypeIds.CONDITION);

                if (sourceIsCondition == targetIsCondition)
                    return;

                string conditionId = sourceIsCondition ? connection.SourceNodeId : connection.TargetNodeId;
                string ownerId = sourceIsCondition ? connection.TargetNodeId : connection.SourceNodeId;
                string ownerPort = sourceIsCondition ? connection.TargetPortId : connection.SourcePortId;

                _conditions[Key(ownerId, ownerPort)] = conditionId;
            }

            private bool IsBridge(string nodeId) => IsType(nodeId, NodeTypeIds.BRIDGE);

            private bool IsType(string nodeId, string typeId) =>
                _nodes.TryGetValue(nodeId ?? string.Empty, out NodeData node) && node.TypeId == typeId;

            private static string Key(string nodeId, string portId) => $"{nodeId}:{portId}";
        }
    }
}
