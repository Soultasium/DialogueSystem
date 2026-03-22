using System;
using System.Collections.Generic;
using System.Linq;
using Soulpace.Dialogues.Data;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Elements;
using Soulpace.Dialogues.Editor.Utilities.UndoRedo;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Bridge between the visual DSGraphView and the data model DSDialogueGraphData.
    /// Handles synchronization between visual elements and data.
    /// Uses UndoBus for undo/redo support via Unity's built-in Undo system.
    /// </summary>
    public class DSGraphViewBridge
    {
        private readonly DSGraphView _graphView;
        private DSDialogueGraphData _graphData;
        private UndoBus _undoBus;
        
        private Dictionary<string, DSNode> _nodeElementMap = new Dictionary<string, DSNode>();
        private Dictionary<string, DSGroup> _groupElementMap = new Dictionary<string, DSGroup>();
        private Dictionary<string, Edge> _connectionElementMap = new Dictionary<string, Edge>();
        
        private bool _isSyncing = false;

        public event Action OnGraphModified;

        public DSGraphViewBridge(DSGraphView graphView)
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
            }
            finally
            {
                _graphView.SuppressModificationEvents = false;
                _isSyncing = false;
            }
        }

        /// <summary>
        /// Extract current visual state back to the data model.
        /// Records undo state before syncing.
        /// </summary>
        /// <param name="undoDescription">Description for the undo operation</param>
        public void SaveViewToGraph(string undoDescription = "Modify Dialogue Graph")
        {
            if (_graphData == null)
                return;

            _isSyncing = true;

            try
            {
                // Record state for undo BEFORE making any changes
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
                    if (element is DSNode node)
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

        private DSNode CreateNodeElement(DSNodeData nodeData)
        {
            var node = _graphView.CreateNode(
                nodeData.Name,
                nodeData.DialogueType,
                nodeData.Position,
                shouldDraw: false);

            if (node == null)
                return null;

            node.ID = nodeData.Id;
            node.Text = nodeData.Text;
            
            // Convert choices
            node.Choices = nodeData.Choices.Select(c => new DSChoiceSaveData
            {
                Text = c.Text,
                NodeID = null // Will be set by connections
            }).ToList();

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

            // Get output port at the specified index
            var outputPorts = sourceNode.outputContainer.Children().OfType<Port>().ToList();
            if (connectionData.SourcePortIndex >= outputPorts.Count)
                return null;

            var outputPort = outputPorts[connectionData.SourcePortIndex];
            
            // Get input port (usually index 0)
            var inputPort = targetNode.inputContainer.Children().OfType<Port>().FirstOrDefault();
            if (inputPort == null)
                return null;

            var edge = outputPort.ConnectTo(inputPort);
            _graphView.AddElement(edge);
            _connectionElementMap[connectionData.Id] = edge;

            // Update the choice's NodeID
            if (connectionData.SourcePortIndex < sourceNode.Choices.Count)
            {
                sourceNode.Choices[connectionData.SourcePortIndex].NodeID = connectionData.TargetNodeId;
            }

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
                if (element is DSNode node)
                {
                    groupData.AddNodeId(node.ID);
                }
            }

            return groupData;
        }

        private DSNodeData CreateNodeDataFromElement(DSNode node)
        {
            var nodeData = new DSNodeData(node.DialogueName, node.DialogueType, node.GetPosition().position);
            nodeData.SetId(node.ID);
            nodeData.SetText(node.Text);
            nodeData.SetGroupId(node.Group?.ID);

            // Add choices
            foreach (var choice in node.Choices)
            {
                nodeData.AddChoice(new DSChoiceData(choice.Text));
            }

            return nodeData;
        }

        private DSConnectionData CreateConnectionDataFromElement(Edge edge)
        {
            if (edge.output?.node is not DSNode outputNode)
                return null;
            if (edge.input?.node is not DSNode inputNode)
                return null;

            // Find port index
            var outputPorts = outputNode.outputContainer.Children().OfType<Port>().ToList();
            int portIndex = outputPorts.IndexOf(edge.output);

            if (portIndex < 0)
                return null;

            return new DSConnectionData(
                outputNode.ID,
                portIndex,
                inputNode.ID,
                0);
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
                    case DSNode node:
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
        public DSNode GetNodeElement(string nodeId)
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