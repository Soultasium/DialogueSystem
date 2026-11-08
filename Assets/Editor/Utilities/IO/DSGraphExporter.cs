using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Exports a saved dialogue graph as one readable <see cref="DialogueGraphAsset"/>.
    /// <para>
    /// Flow connections become <c>Next</c>, <c>Fallback</c>, choice <c>Next</c> or generic <c>Links</c>. Event nodes
    /// attached to OnStart/OnEnd become event IDs on the owning node, and Condition nodes attached to a choice
    /// become that choice's <c>Condition</c>. Event and Condition nodes themselves are exported once, in the
    /// asset-level <c>Events</c> and <c>Conditions</c> lists, and are not part of <c>Nodes</c>.
    /// </para>
    /// </summary>
    public static class DSGraphExporter
    {
        private const string ASSET_EXTENSION = ".asset";

        /// <summary>
        /// Exports the graph to <c>&lt;RuntimeDialoguesPath&gt;/&lt;GraphName&gt;.asset</c>. An existing asset is
        /// updated in place, so its GUID (and every reference to it) is kept. Returns null on failure.
        /// </summary>
        public static DialogueGraphAsset Export(DSDialogueGraphData graphData, DSEditorConfig config)
        {
            if (graphData == null || config == null)
                return null;

            string path = GetAssetPath(graphData, config);

            try
            {
                EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));

                DialogueGraphAsset built = Build(graphData);
                DialogueGraphAsset existing = AssetDatabase.LoadAssetAtPath<DialogueGraphAsset>(path);
                DialogueGraphAsset result;

                if (existing != null)
                {
                    EditorUtility.CopySerialized(built, existing);
                    existing.InvalidateCache();
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(built);
                    result = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(built, path);
                    result = built;
                }

                AssetDatabase.SaveAssets();
                return result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to export graph '{graphData.GraphName}' to '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Path of the asset an export of this graph writes to.
        /// </summary>
        public static string GetAssetPath(DSDialogueGraphData graphData, DSEditorConfig config)
        {
            string fileName = string.IsNullOrWhiteSpace(graphData.GraphName) ? "Dialogue" : graphData.GraphName;

            foreach (char invalid in Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(invalid.ToString(), string.Empty);

            return $"{config.RuntimeDialoguesPath}/{fileName}{ASSET_EXTENSION}";
        }

        /// <summary>
        /// Builds an in-memory asset from the graph. Nothing is written to disk.
        /// The caller owns the returned object.
        /// </summary>
        public static DialogueGraphAsset Build(DSDialogueGraphData graphData)
        {
            if (graphData == null)
                throw new ArgumentNullException(nameof(graphData));

            var asset = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            asset.name = graphData.GraphName;
            asset.GraphName = graphData.GraphName;
            asset.Version = graphData.Version;

            var context = new ExportContext(graphData);

            foreach (NodeData node in graphData.Nodes)
            {
                if (node.TypeId == BridgeNode.TYPE_ID)
                {
                    // A bridge only extends a link, the asset links the real nodes directly.
                    continue;
                }

                if (node.TypeId == EventNode.TYPE_ID)
                {
                    asset.Events.Add(new DialogueEventBase { Id = node.Id });
                }
                else if (node.TypeId == ConditionNode.TYPE_ID)
                {
                    asset.Conditions.Add(new DialogueConditionBase { Id = node.Id });
                }
                else
                {
                    asset.Nodes.Add(BuildEntry(node, context));
                }
            }

            foreach (DSGroupData group in graphData.Groups)
            {
                var entry = new DialogueGroupEntry { Title = group.Title };
                entry.NodeIds.AddRange(group.NodeIds.Where(context.IsFlowNode));
                asset.Groups.Add(entry);
            }

            asset.Start = FindStart(graphData, context);
            asset.Overview = DialogueOverviewBuilder.Build(asset);

            return asset;
        }

        /// <summary>
        /// The node the dialogue starts with: the first node (by position) that no flow connection leads to.
        /// When every node has an incoming link (a loop), the first node by position is used.
        /// </summary>
        public static string FindStart(DSDialogueGraphData graphData, ExportContext context = null)
        {
            context ??= new ExportContext(graphData);

            List<NodeData> flowNodes = graphData.Nodes
                .Where(n => context.IsFlowNode(n.Id))
                .OrderBy(n => n.Position.x)
                .ThenBy(n => n.Position.y)
                .ToList();

            NodeData start = flowNodes.FirstOrDefault(n => !context.HasIncomingFlow(n.Id)) ?? flowNodes.FirstOrDefault();
            return start?.Id ?? string.Empty;
        }

        private static DialogueNodeEntry BuildEntry(NodeData node, ExportContext context)
        {
            var entry = new DialogueNodeEntry
            {
                Id = node.Id,
                Type = node.TypeId,
                Group = context.GetGroupTitle(node.GroupId)
            };

            entry.OnStart.AddRange(context.GetEvents(node.Id, PortIds.ON_START));
            entry.OnEnd.AddRange(context.GetEvents(node.Id, PortIds.ON_END));

            switch (node.TypeId)
            {
                case TextNode.TYPE_ID:
                    entry.Text = node.Text;
                    entry.Next = context.GetFlowTarget(node.Id, PortIds.EXIT);
                    break;

                case ChoiceNode.TYPE_ID:
                    entry.Fallback = context.GetFlowTarget(node.Id, PortIds.FALLBACK);

                    foreach (ChoiceData choice in node.Choices)
                    {
                        entry.Choices.Add(new DialogueChoiceEntry
                        {
                            Text = choice.Text,
                            Condition = context.GetCondition(node.Id, PortIds.ChoiceCondition(choice.Id)),
                            Next = context.GetFlowTarget(node.Id, PortIds.ChoiceExit(choice.Id))
                        });
                    }

                    break;

                default:
                    AddCustomData(entry, node, context);
                    break;
            }

            return entry;
        }

        private static void AddCustomData(DialogueNodeEntry entry, NodeData node, ExportContext context)
        {
            foreach (DSConnectionData connection in context.GetOutgoingFlow(node.Id))
            {
                entry.Links.Add(new DialogueLink { Port = connection.SourcePortId, Target = connection.TargetNodeId });
            }

            // Let the node class add its own data. The node is only created to read it, never shown.
            NodeBase instance = null;

            try
            {
                instance = NodeRegistry.Create(node.TypeId);
                if (instance == null)
                    return;

                instance.ApplyData(node);
                instance.ExportTo(entry);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Node '{node.Id}' ({node.TypeId}) could not add its own export data: {ex.Message}");
            }
        }

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);

            if (!string.IsNullOrEmpty(parent))
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>
        /// Lookup tables over the saved connections, so building the asset does not rescan them per node.
        /// </summary>
        public sealed class ExportContext
        {
            private readonly Dictionary<string, NodeData> _nodes = new Dictionary<string, NodeData>();
            private readonly Dictionary<string, string> _groupTitles = new Dictionary<string, string>();
            private readonly Dictionary<string, string> _flowTargets = new Dictionary<string, string>();
            private readonly Dictionary<string, List<string>> _events = new Dictionary<string, List<string>>();
            private readonly Dictionary<string, string> _conditions = new Dictionary<string, string>();
            private readonly Dictionary<string, List<DSConnectionData>> _outgoingFlow =
                new Dictionary<string, List<DSConnectionData>>();
            private readonly HashSet<string> _hasIncomingFlow = new HashSet<string>();

            public ExportContext(DSDialogueGraphData graphData)
            {
                foreach (NodeData node in graphData.Nodes)
                    _nodes[node.Id] = node;

                foreach (DSGroupData group in graphData.Groups)
                    _groupTitles[group.Id] = group.Title;

                // Links that pass through bridges are followed to the real nodes behind them.
                IEnumerable<DSConnectionData> connections = BridgeResolver.ResolveConnections(
                    graphData.Connections,
                    id => _nodes.TryGetValue(id ?? string.Empty, out NodeData n) && n.TypeId == BridgeNode.TYPE_ID);

                foreach (DSConnectionData connection in connections)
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

            public bool IsFlowNode(string id)
            {
                return _nodes.TryGetValue(id ?? string.Empty, out NodeData node) &&
                       node.TypeId != EventNode.TYPE_ID && node.TypeId != ConditionNode.TYPE_ID &&
                       node.TypeId != BridgeNode.TYPE_ID;
            }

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
                bool sourceIsEvent = IsType(connection.SourceNodeId, EventNode.TYPE_ID);
                bool targetIsEvent = IsType(connection.TargetNodeId, EventNode.TYPE_ID);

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
                bool sourceIsCondition = IsType(connection.SourceNodeId, ConditionNode.TYPE_ID);
                bool targetIsCondition = IsType(connection.TargetNodeId, ConditionNode.TYPE_ID);

                if (sourceIsCondition == targetIsCondition)
                    return;

                string conditionId = sourceIsCondition ? connection.SourceNodeId : connection.TargetNodeId;
                string ownerId = sourceIsCondition ? connection.TargetNodeId : connection.SourceNodeId;
                string ownerPort = sourceIsCondition ? connection.TargetPortId : connection.SourcePortId;

                _conditions[Key(ownerId, ownerPort)] = conditionId;
            }

            private bool IsType(string nodeId, string typeId) =>
                _nodes.TryGetValue(nodeId ?? string.Empty, out NodeData node) && node.TypeId == typeId;

            private static string Key(string nodeId, string portId) => $"{nodeId}:{portId}";
        }
    }
}
