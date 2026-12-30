using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace AnimaForge.Dialogues.Runtime.Data
{
    /// <summary>
    /// Serializable data for a single dialogue node.
    /// The node ID is the human-readable, graph-unique ID and is the node's identity.
    /// </summary>
    [Serializable]
    public class NodeData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _typeId;
        [SerializeField] private string _text;
        [SerializeField] private string _speaker;
        [SerializeField] private bool _undoOnRewind;
        [SerializeField] private Vector2 _position;
        [SerializeField] private string _groupId;
        [SerializeField] private bool _isTextExpanded = true;
        [SerializeField] private Vector2 _customSize = Vector2.zero;

        [SerializeField] private List<ChoiceData> _choices;

        // Graphs saved before node IDs became readable stored a GUID as the id and the readable name here.
        [SerializeField, HideInInspector, FormerlySerializedAs("_name")] private string _legacyName;

        // Properties
        public string Id => _id;
        public string TypeId => _typeId;
        public string Text => _text;
        public string Speaker => _speaker ?? string.Empty;
        public bool IsUndoneOnRewind => _undoOnRewind;
        public Vector2 Position => _position;
        public string GroupId => _groupId;
        public bool IsTextExpanded => _isTextExpanded;
        public Vector2 CustomSize => _customSize;
        public string LegacyName => _legacyName;

        public IReadOnlyList<ChoiceData> Choices => _choices;

        /// <summary>
        /// Create a new node with default values
        /// </summary>
        public NodeData()
        {
            _id = Guid.NewGuid().ToString();
            _typeId = string.Empty;
            _text = "Dialogue text";
            _position = Vector2.zero;
            _groupId = null;
            _isTextExpanded = true;
            _choices = new List<ChoiceData>();
        }

        /// <summary>
        /// Create a node with specified values
        /// </summary>
        public NodeData(string id, string typeId, Vector2 position) : this()
        {
            _id = id;
            _typeId = typeId;
            _position = position;
        }

        // Setters (for modification operations)
        public void SetId(string id) => _id = id;
        public void SetTypeId(string typeId) => _typeId = typeId;
        public void SetText(string text) => _text = text;
        public void SetSpeaker(string speaker) => _speaker = speaker;
        public void SetUndoOnRewind(bool undo) => _undoOnRewind = undo;
        public void SetPosition(Vector2 position) => _position = position;
        public void SetGroupId(string groupId) => _groupId = groupId;
        public void SetTextExpanded(bool expanded) => _isTextExpanded = expanded;
        public void SetCustomSize(Vector2 size) => _customSize = size;

        #region Choice Operations

        public void AddChoice(ChoiceData choice)
        {
            if (choice == null) throw new ArgumentNullException(nameof(choice));
            _choices.Add(choice);
        }

        public void RemoveChoice(int index)
        {
            if (index >= 0 && index < _choices.Count)
            {
                _choices.RemoveAt(index);
            }
        }

        public void RemoveChoice(string choiceId)
        {
            _choices.RemoveAll(c => c.Id == choiceId);
        }

        public void ClearChoices()
        {
            _choices.Clear();
        }

        public void SetChoices(List<ChoiceData> choices)
        {
            _choices = choices ?? new List<ChoiceData>();
        }

        #endregion

        /// <summary>
        /// Creates a deep copy of this node data
        /// </summary>
        public NodeData Clone()
        {
            var clone = new NodeData
            {
                _id = _id,
                _typeId = _typeId,
                _text = _text,
                _speaker = _speaker,
                _undoOnRewind = _undoOnRewind,
                _position = _position,
                _groupId = _groupId,
                _isTextExpanded = _isTextExpanded,
                _customSize = _customSize,
                _legacyName = _legacyName
            };

            clone._choices = new List<ChoiceData>();
            foreach (var choice in _choices)
            {
                clone._choices.Add(choice.Clone());
            }

            return clone;
        }
    }

    /// <summary>
    /// Serializable data for a dialogue choice/option
    /// </summary>
    [Serializable]
    public class ChoiceData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _text;

        public string Id => _id;
        public string Text => _text;

        public ChoiceData()
        {
            _id = Guid.NewGuid().ToString();
            _text = "Next Dialogue";
        }

        public ChoiceData(string text)
        {
            _id = Guid.NewGuid().ToString();
            _text = text;
        }

        public void SetId(string id) => _id = id;
        public void SetText(string text) => _text = text;

        public ChoiceData Clone()
        {
            return new ChoiceData
            {
                _id = _id,
                _text = _text
            };
        }
    }
}
