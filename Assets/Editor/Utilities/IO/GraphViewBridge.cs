using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.Utilities.UndoRedo;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;
using GraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Bridge between the visual DSGraphView and the data model DSDialogueGraphData.
    /// Handles synchronization between visual elements and data.
    /// Uses UndoBus for undo/redo support (its own snapshot history, not Unity's Undo system).
    /// </summary>
    public class GraphViewBridge
    {
        private readonly GraphView _graphView;
        private DSDialogueGraphData _graphData;
        private UndoBus _undoBus;
        
        private Dictionary<string, NodeBase> _nodeElementMap = new Dictionary<string, NodeBase>();
        private Dictionary<string, DSGroup> _groupElementMap = new Dictionary<string, DSGroup>();
        private Dictionary<string, Edge> _connectionElementMap = new Dictionary<string, Edge>();
        
        private bool _isSyncing = false;

        public event Action OnGraphModified;

        public GraphViewBridge(GraphView graphView)
        {
            _graphView = graphView ?? throw new ArgumentNullException(nameof(graphView));
        }

        /// <summary>
        /// Initialize with graph data and undo bus
        /// </summary>
        public void Initialize(DSDialogueGraphData graphData, UndoBus undoBus)
        {
            _graphData = graphData;
            _undoBus = undoBus;
            ClearMaps();
        }

        /// <summary>
        /// Load graph data into the visual graph view
        /// </summary>
        public void LoadGraphToView()
        {
            if (_graphData == null)
                return;

            _isSyncing = true;
            _graphView.SuppressModificationEvents = true;

            try
            {
                // Clear existing elements
                _graphView.ClearGraph();
                ClearMaps();

                // Create groups first
                foreach (var groupData in _graphData.Groups)
                {
                    CreateGroupElement(groupData);
                }

                // Create nodes
                foreach (var nodeData in _graphData.Nodes)
                {
                    CreateNodeElement(nodeData);
                }

                // Create connections
                foreach (var connectionData in _graphData.Connections)
                {
                    CreateConnectionElement(connectionData);
                }

                // Bridges show their kind and occupied corners from the restored links.
                _graphView.RefreshBridges();
            }
            finally
            {
                _graphView.SuppressModificationEvents = false;
                _isSyncing = false;
            }
        }

        /// <summary>
        /// Extract current visual state back to the data model.
        /// Records an undo step before syncing, but only when <paramref name="undoDescription"/> is given.
        /// </summary>
        /// <param name="undoDescription">Description for the undo step. Null syncs without recording history.</param>
        public void SaveViewToGraph(string undoDescription = null)
        {
            if (_graphData == null)
                return;

            _isSyncing = true;

            try
            {
                // Only real edits are recorded. Saving, auto-save and export sync the data without a history step.
                if (undoDescription != null)
                    _undoBus?.RecordUndo(undoDescription);
                
                _graphData.Clear();

                // Save groups
                _graphView.graphElements.ForEach(element =>
                {
                    if (element is DSGroup group)
                    {
                        var groupData = CreateGroupDataFromElement(group);
                        _graphData.AddGroup(groupData);
                    }
                });

                // Save nodes
                _graphView.graphElements.ForEach(element =>
                {
                    if (element is NodeBase node)
                    {
                        var nodeData = CreateNodeDataFromElement(node);
                        _graphData.AddNode(nodeData);
                    }
                });

                // Save connections
                _graphView.graphElements.ForEach(element =>
                {
                    if (element is Edge edge)
                    {
                        var connectionData = CreateConnectionDataFromElement(edge);
                        if (connectionData != null)
                        {
                            _graphData.AddConnection(connectionData);
                        }
                    }
                });

                _graphData.SetVersion(DSDialogueGraphData.CURRENT_VERSION);
                _graphData.MarkModified();
                EditorUtility.SetDirty(_graphData);
            }
            finally
            {
                _isSyncing = false;
            }
        }

        #region Element Creation (Data -> View)

        private DSGroup CreateGroupElement(DSGroupData groupData)
        {
            var group = new DSGroup(groupData.Title, groupData.Position);
            group.ID = groupData.Id;
            
            _graphView.AddElement(group);
            _groupElementMap[groupData.Id] = group;

            return group;
        }

        private NodeBase CreateNodeElement(NodeData nodeData)
        {
            // Graphs saved before node IDs became readable stored a GUID as the id and the readable name separately.
            // The readable ID is the identity now, so fall back to the old name for those nodes.
            string desiredId = Guid.TryParse(nodeData.Id, out _) ? nodeData.LegacyName : nodeData.Id;
            if (string.IsNullOrWhiteSpace(desiredId))
                desiredId = null;

            string typeId = string.IsNullOrEmpty(nodeData.TypeId) ? TextNode.TYPE_ID : nodeData.TypeId;

            var node = _graphView.CreateNode(
                typeId,
                nodeData.Position,
                shouldDraw: false,
                desiredId: desiredId);

            if (node == null)
                return null;

            node.ApplyData(nodeData);
            node.Draw();
            
            _graphView.AddElement(node);
            _nodeElementMap[nodeData.Id] = node;

            // Add to group if specified
            if (!string.IsNullOrEmpty(nodeData.GroupId) && _groupElementMap.TryGetValue(nodeData.GroupId, out var group))
            {
                group.AddElement(node);
                node.Group = group;
            }

            return node;
        }

        private Edge CreateConnectionElement(DSConnectionData connectionData)
        {
            if (!_nodeElementMap.TryGetValue(connectionData.SourceNodeId, out var sourceNode))
                return null;
            if (!_nodeElementMap.TryGetValue(connectionData.TargetNodeId, out var targetNode))
                return null;

            // Ports are looked up by id. Connections from graphs saved before typed ports have no port ids and are skipped.
            Port outputPort = sourceNode.GetPort(connectionData.SourcePortId);
            Port inputPort = targetNode.GetPort(connectionData.TargetPortId);

            if (outputPort == null || inputPort == null)
                return null;

            if (outputPort.direction != Direction.Output || !PortCompatibility.AreCompatible(outputPort, inputPort))
                return null;

            var edge = outputPort.ConnectTo<DSEdge>(inputPort);
            _graphView.AddElement(edge);
            _connectionElementMap[connectionData.Id] = edge;

            return edge;
        }

        #endregion

        #region Data Creation (View -> Data)

        private DSGroupData CreateGroupDataFromElement(DSGroup group)
        {
            var groupData = new DSGroupData(group.title, group.GetPosition().position);
            groupData.SetId(group.ID);

            // Add contained node IDs
            foreach (var element in group.containedElements)
            {
                if (element is NodeBase node)
                {
                    groupData.AddNodeId(node.ID);
                }
            }

            return groupData;
        }

        private NodeData CreateNodeDataFromElement(NodeBase nodeBase)
        {
            return nodeBase.ToData();
        }

        private DSConnectionData CreateConnectionDataFromElement(Edge edge)
        {
            if (edge.output?.node is not NodeBase outputNode)
                return null;
            if (edge.input?.node is not NodeBase inputNode)
                return null;

            if (edge.output.userData is not DSPortInfo outputInfo || edge.input.userData is not DSPortInfo inputInfo)
                return null;

            return new DSConnectionData(
                outputNode.ID,
                outputInfo.Id,
                inputNode.ID,
                inputInfo.Id,
                BridgeResolver.GetEffectiveKind(edge.output));
        }

        #endregion

        #region Sync Utilities

        /// <summary>
        /// Refresh the internal maps by scanning the graph view
        /// </summary>
        public void RefreshMaps()
        {
            _nodeElementMap.Clear();
            _groupElementMap.Clear();
            _connectionElementMap.Clear();

            _graphView.graphElements.ForEach(element =>
            {
                switch (element)
                {
                    case NodeBase node:
                        _nodeElementMap[node.ID] = node;
                        break;
                    case DSGroup group:
                        _groupElementMap[group.ID] = group;
                        break;
                }
            });
        }

        private void ClearMaps()
        {
            _nodeElementMap.Clear();
            _groupElementMap.Clear();
            _connectionElementMap.Clear();
        }

        /// <summary>
        /// Get a node element by ID
        /// </summary>
        public NodeBase GetNodeElement(string nodeId)
        {
            return _nodeElementMap.TryGetValue(nodeId, out var node) ? node : null;
        }

        /// <summary>
        /// Get a group element by ID
        /// </summary>
        public DSGroup GetGroupElement(string groupId)
        {
            return _groupElementMap.TryGetValue(groupId, out var group) ? group : null;
        }

        /// <summary>
        /// Notify that the graph was modified (for dirty tracking)
        /// </summary>
        public void NotifyModified()
        {
            if (!_isSyncing)
            {
                OnGraphModified?.Invoke();
            }
        }

        #endregion
    }
}