using System;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Serializable data for a connection between two ports.
    /// Ports are addressed by node ID plus port ID (never by index), so layout changes cannot break saved links.
    /// </summary>
    [Serializable]
    public class DSConnectionData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _sourceNodeId;
        [SerializeField] private string _sourcePortId;
        [SerializeField] private string _targetNodeId;
        [SerializeField] private string _targetPortId;
        [SerializeField] private PortKind _kind;

        public string Id => _id;
        public string SourceNodeId => _sourceNodeId;
        public string SourcePortId => _sourcePortId;
        public string TargetNodeId => _targetNodeId;
        public string TargetPortId => _targetPortId;
        public PortKind Kind => _kind;

        public DSConnectionData()
        {
            _id = Guid.NewGuid().ToString();
            _sourceNodeId = string.Empty;
            _sourcePortId = string.Empty;
            _targetNodeId = string.Empty;
            _targetPortId = string.Empty;
            _kind = PortKind.Flow;
        }

        public DSConnectionData(string sourceNodeId, string sourcePortId, string targetNodeId, string targetPortId, PortKind kind)
        {
            _id = Guid.NewGuid().ToString();
            _sourceNodeId = sourceNodeId;
            _sourcePortId = sourcePortId;
            _targetNodeId = targetNodeId;
            _targetPortId = targetPortId;
            _kind = kind;
        }

        // Setters
        public void SetId(string id) => _id = id;
        public void SetSourceNodeId(string nodeId) => _sourceNodeId = nodeId;
        public void SetSourcePortId(string portId) => _sourcePortId = portId;
        public void SetTargetNodeId(string nodeId) => _targetNodeId = nodeId;
        public void SetTargetPortId(string portId) => _targetPortId = portId;
        public void SetKind(PortKind kind) => _kind = kind;

        /// <summary>
        /// Creates a unique key for this connection (useful for comparison)
        /// </summary>
        public string GetConnectionKey()
        {
            return $"{_sourceNodeId}:{_sourcePortId}->{_targetNodeId}:{_targetPortId}";
        }

        public DSConnectionData Clone()
        {
            return new DSConnectionData
            {
                _id = _id,
                _sourceNodeId = _sourceNodeId,
                _sourcePortId = _sourcePortId,
                _targetNodeId = _targetNodeId,
                _targetPortId = _targetPortId,
                _kind = _kind
            };
        }

        public override bool Equals(object obj)
        {
            if (obj is DSConnectionData other)
            {
                return _sourceNodeId == other._sourceNodeId &&
                       _sourcePortId == other._sourcePortId &&
                       _targetNodeId == other._targetNodeId &&
                       _targetPortId == other._targetPortId;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_sourceNodeId, _sourcePortId, _targetNodeId, _targetPortId);
        }
    }
}
