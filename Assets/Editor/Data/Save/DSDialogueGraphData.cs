using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Complete dialogue graph data stored in a single ScriptableObject.
    /// This structure is designed to be easily serializable to JSON.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueGraph", menuName = "Dialogue System/Dialogue Graph", order = 1)]
    public class DSDialogueGraphData : ScriptableObject
    {
        /// <summary>
        /// Format version. 2 = readable node IDs and connections addressed by port id.
        /// </summary>
        public const int CURRENT_VERSION = 2;

        [SerializeField] private string _graphId;
        [SerializeField] private string _graphName;
        [SerializeField] private long _lastModifiedTimestamp;
        [SerializeField] private int _version = 1;
        
        [SerializeField] private List<NodeData> _nodes = new List<NodeData>();
        [SerializeField] private List<DSGroupData> _groups = new List<DSGroupData>();
        [SerializeField] private List<DSConnectionData> _connections = new List<DSConnectionData>();
        
        // Properties
        public string GraphId => _graphId;
        public string GraphName => _graphName;
        public long LastModifiedTimestamp => _lastModifiedTimestamp;
        public int Version => _version;
        
        public IReadOnlyList<NodeData> Nodes => _nodes;
        public IReadOnlyList<DSGroupData> Groups => _groups;
        public IReadOnlyList<DSConnectionData> Connections => _connections;

        /// <summary>
        /// Initialize a new graph with the given name
        /// </summary>
        public void Initialize(string graphName)
        {
            _graphId = Guid.NewGuid().ToString();
            _graphName = graphName;
            _lastModifiedTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _version = CURRENT_VERSION;
            
            _nodes = new List<NodeData>();
            _groups = new List<DSGroupData>();
            _connections = new List<DSConnectionData>();
        }

        /// <summary>
        /// Update the graph name
        /// </summary>
        public void SetGraphName(string graphName)
        {
            _graphName = graphName;
            MarkModified();
        }

        public void SetVersion(int version) => _version = version;

        /// <summary>
        /// Mark the graph as modified (updates timestamp)
        /// </summary>
        public void MarkModified()
        {
            _lastModifiedTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        #region Node Operations

        public void AddNode(NodeData node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            _nodes.Add(node);
            MarkModified();
        }

        public void RemoveNode(string nodeId)
        {
            _nodes.RemoveAll(n => n.Id == nodeId);
            // Also remove any connections involving this node
            _connections.RemoveAll(c => c.SourceNodeId == nodeId || c.TargetNodeId == nodeId);
            MarkModified();
        }

        public void UpdateNode(NodeData node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var index = _nodes.FindIndex(n => n.Id == node.Id);
            if (index >= 0)
            {
                _nodes[index] = node;
                MarkModified();
            }
        }

        public NodeData GetNode(string nodeId)
        {
            return _nodes.Find(n => n.Id == nodeId);
        }

        #endregion

        #region Group Operations

        public void AddGroup(DSGroupData group)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            _groups.Add(group);
            MarkModified();
        }

        public void RemoveGroup(string groupId)
        {
            _groups.RemoveAll(g => g.Id == groupId);
            // Ungroup any nodes in this group
            foreach (var node in _nodes)
            {
                if (node.GroupId == groupId)
                {
                    node.SetGroupId(null);
                }
            }
            MarkModified();
        }

        public void UpdateGroup(DSGroupData group)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            var index = _groups.FindIndex(g => g.Id == group.Id);
            if (index >= 0)
            {
                _groups[index] = group;
                MarkModified();
            }
        }

        public DSGroupData GetGroup(string groupId)
        {
            return _groups.Find(g => g.Id == groupId);
        }

        #endregion

        #region Connection Operations

        public void AddConnection(DSConnectionData connection)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            // Prevent duplicate connections
            if (!_connections.Exists(c => c.Id == connection.Id))
            {
                _connections.Add(connection);
                MarkModified();
            }
        }

        public void RemoveConnection(string connectionId)
        {
            _connections.RemoveAll(c => c.Id == connectionId);
            MarkModified();
        }

        public void RemoveConnectionByPorts(string sourceNodeId, string sourcePortId, string targetNodeId, string targetPortId)
        {
            _connections.RemoveAll(c => 
                c.SourceNodeId == sourceNodeId && 
                c.SourcePortId == sourcePortId && 
                c.TargetNodeId == targetNodeId &&
                c.TargetPortId == targetPortId);
            MarkModified();
        }

        public List<DSConnectionData> GetConnectionsFromNode(string nodeId)
        {
            return _connections.FindAll(c => c.SourceNodeId == nodeId);
        }

        public List<DSConnectionData> GetConnectionsToNode(string nodeId)
        {
            return _connections.FindAll(c => c.TargetNodeId == nodeId);
        }

        #endregion

        #region Serialization

        /// <summary>
        /// Creates a deep copy of this graph data
        /// </summary>
        public DSDialogueGraphData Clone()
        {
            var clone = CreateInstance<DSDialogueGraphData>();
            clone._graphId = _graphId;
            clone._graphName = _graphName;
            clone._lastModifiedTimestamp = _lastModifiedTimestamp;
            clone._version = _version;
            
            clone._nodes = new List<NodeData>();
            foreach (var node in _nodes)
            {
                clone._nodes.Add(node.Clone());
            }
            
            clone._groups = new List<DSGroupData>();
            foreach (var group in _groups)
            {
                clone._groups.Add(group.Clone());
            }
            
            clone._connections = new List<DSConnectionData>();
            foreach (var connection in _connections)
            {
                clone._connections.Add(connection.Clone());
            }
            
            return clone;
        }

        /// <summary>
        /// Export to a JSON-friendly format
        /// </summary>
        public DSDialogueGraphJson ToJson()
        {
            return new DSDialogueGraphJson
            {
                GraphId = _graphId,
                GraphName = _graphName,
                LastModifiedTimestamp = _lastModifiedTimestamp,
                Version = _version,
                Nodes = _nodes,
                Groups = _groups,
                Connections = _connections
            };
        }

        /// <summary>
        /// Import from JSON format
        /// </summary>
        public void FromJson(DSDialogueGraphJson json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            
            _graphId = json.GraphId;
            _graphName = json.GraphName;
            _lastModifiedTimestamp = json.LastModifiedTimestamp;
            _version = json.Version;
            _nodes = json.Nodes ?? new List<NodeData>();
            _groups = json.Groups ?? new List<DSGroupData>();
            _connections = json.Connections ?? new List<DSConnectionData>();
        }

        /// <summary>
        /// Clear all data from the graph
        /// </summary>
        public void Clear()
        {
            _nodes.Clear();
            _groups.Clear();
            _connections.Clear();
            MarkModified();
        }

        /// <summary>
        /// Copy data from another graph
        /// </summary>
        public void CopyFrom(DSDialogueGraphData other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            
            _graphId = other._graphId;
            _graphName = other._graphName;
            _lastModifiedTimestamp = other._lastModifiedTimestamp;
            _version = other._version;
            
            _nodes = new List<NodeData>();
            foreach (var node in other._nodes)
            {
                _nodes.Add(node.Clone());
            }
            
            _groups = new List<DSGroupData>();
            foreach (var group in other._groups)
            {
                _groups.Add(group.Clone());
            }
            
            _connections = new List<DSConnectionData>();
            foreach (var connection in other._connections)
            {
                _connections.Add(connection.Clone());
            }
        }

        #endregion
    }

    /// <summary>
    /// JSON-serializable format for the graph data
    /// </summary>
    [Serializable]
    public class DSDialogueGraphJson
    {
        public string GraphId;
        public string GraphName;
        public long LastModifiedTimestamp;
        public int Version;
        public List<NodeData> Nodes;
        public List<DSGroupData> Groups;
        public List<DSConnectionData> Connections;
    }
}
