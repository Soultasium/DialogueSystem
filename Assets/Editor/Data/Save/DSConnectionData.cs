using System;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Serializable data for a connection between two nodes
    /// </summary>
    [Serializable]
    public class DSConnectionData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _sourceNodeId;
        [SerializeField] private int _sourcePortIndex;
        [SerializeField] private string _targetNodeId;
        [SerializeField] private int _targetPortIndex;

        public string Id => _id;
        public string SourceNodeId => _sourceNodeId;
        public int SourcePortIndex => _sourcePortIndex;
        public string TargetNodeId => _targetNodeId;
        public int TargetPortIndex => _targetPortIndex;

        public DSConnectionData()
        {
            _id = Guid.NewGuid().ToString();
            _sourceNodeId = string.Empty;
            _sourcePortIndex = 0;
            _targetNodeId = string.Empty;
            _targetPortIndex = 0;
        }

        public DSConnectionData(string sourceNodeId, int sourcePortIndex, string targetNodeId, int targetPortIndex = 0)
        {
            _id = Guid.NewGuid().ToString();
            _sourceNodeId = sourceNodeId;
            _sourcePortIndex = sourcePortIndex;
            _targetNodeId = targetNodeId;
            _targetPortIndex = targetPortIndex;
        }

        // Setters
        public void SetId(string id) => _id = id;
        public void SetSourceNodeId(string nodeId) => _sourceNodeId = nodeId;
        public void SetSourcePortIndex(int index) => _sourcePortIndex = index;
        public void SetTargetNodeId(string nodeId) => _targetNodeId = nodeId;
        public void SetTargetPortIndex(int index) => _targetPortIndex = index;

        /// <summary>
        /// Creates a unique key for this connection (useful for comparison)
        /// </summary>
        public string GetConnectionKey()
        {
            return $"{_sourceNodeId}:{_sourcePortIndex}->{_targetNodeId}:{_targetPortIndex}";
        }

        public DSConnectionData Clone()
        {
            return new DSConnectionData
            {
                _id = _id,
                _sourceNodeId = _sourceNodeId,
                _sourcePortIndex = _sourcePortIndex,
                _targetNodeId = _targetNodeId,
                _targetPortIndex = _targetPortIndex
            };
        }

        public override bool Equals(object obj)
        {
            if (obj is DSConnectionData other)
            {
                return _sourceNodeId == other._sourceNodeId &&
                       _sourcePortIndex == other._sourcePortIndex &&
                       _targetNodeId == other._targetNodeId &&
                       _targetPortIndex == other._targetPortIndex;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_sourceNodeId, _sourcePortIndex, _targetNodeId, _targetPortIndex);
        }
    }
}
