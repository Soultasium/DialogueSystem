using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Serializable data for a dialogue group (visual grouping of nodes)
    /// </summary>
    [Serializable]
    public class DSGroupData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _title;
        [SerializeField] private Vector2 _position;
        [SerializeField] private List<string> _nodeIds = new List<string>();

        public string Id => _id;
        public string Title => _title;
        public Vector2 Position => _position;
        public IReadOnlyList<string> NodeIds => _nodeIds;

        public DSGroupData()
        {
            _id = Guid.NewGuid().ToString();
            _title = "New Group";
            _position = Vector2.zero;
            _nodeIds = new List<string>();
        }

        public DSGroupData(string title, Vector2 position)
        {
            _id = Guid.NewGuid().ToString();
            _title = title;
            _position = position;
            _nodeIds = new List<string>();
        }

        // Setters
        public void SetId(string id) => _id = id;
        public void SetTitle(string title) => _title = title;
        public void SetPosition(Vector2 position) => _position = position;

        public void AddNodeId(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId) && !_nodeIds.Contains(nodeId))
            {
                _nodeIds.Add(nodeId);
            }
        }

        public void RemoveNodeId(string nodeId)
        {
            _nodeIds.Remove(nodeId);
        }

        public void ClearNodeIds()
        {
            _nodeIds.Clear();
        }

        public bool ContainsNode(string nodeId)
        {
            return _nodeIds.Contains(nodeId);
        }

        public DSGroupData Clone()
        {
            var clone = new DSGroupData
            {
                _id = _id,
                _title = _title,
                _position = _position,
                _nodeIds = new List<string>(_nodeIds)
            };
            return clone;
        }
    }
}
