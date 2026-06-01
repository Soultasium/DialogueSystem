using System;
using System.Collections.Generic;
using Soulpace.Dialogues.Data;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Serializable data for a single dialogue node.
    /// Contains all node properties including choices and events.
    /// </summary>
    [Serializable]
    public class DSNodeData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _name;
        [SerializeField] private string _text;
        [SerializeField] private DSDialogueType _dialogueType;
        [SerializeField] private Vector2 _position;
        [SerializeField] private string _groupId;
        [SerializeField] private bool _isTextExpanded = true;
        [SerializeField] private Vector2 _customSize = Vector2.zero;
        
        [SerializeField] private List<DSChoiceData> _choices = new List<DSChoiceData>();
        [SerializeField] private List<DSEventData> _events = new List<DSEventData>();

        // Properties
        public string Id => _id;
        public string Name => _name;
        public string Text => _text;
        public DSDialogueType DialogueType => _dialogueType;
        public Vector2 Position => _position;
        public string GroupId => _groupId;
        public bool IsTextExpanded => _isTextExpanded;
        public Vector2 CustomSize => _customSize;
        
        public IReadOnlyList<DSChoiceData> Choices => _choices;
        public IReadOnlyList<DSEventData> Events => _events;

        /// <summary>
        /// Create a new node with default values
        /// </summary>
        public DSNodeData()
        {
            _id = Guid.NewGuid().ToString();
            _name = "New Dialogue";
            _text = "Dialogue text";
            _dialogueType = DSDialogueType.SingleChoice;
            _position = Vector2.zero;
            _groupId = null;
            _isTextExpanded = true;
            _choices = new List<DSChoiceData>();
            _events = new List<DSEventData>();
        }

        /// <summary>
        /// Create a node with specified values
        /// </summary>
        public DSNodeData(string name, DSDialogueType dialogueType, Vector2 position)
        {
            _id = Guid.NewGuid().ToString();
            _name = name;
            _text = "Dialogue text";
            _dialogueType = dialogueType;
            _position = position;
            _groupId = null;
            _isTextExpanded = true;
            _choices = new List<DSChoiceData>();
            _events = new List<DSEventData>();
        }

        // Setters (for modification operations)
        public void SetId(string id) => _id = id;
        public void SetName(string name) => _name = name;
        public void SetText(string text) => _text = text;
        public void SetDialogueType(DSDialogueType type) => _dialogueType = type;
        public void SetPosition(Vector2 position) => _position = position;
        public void SetGroupId(string groupId) => _groupId = groupId;
        public void SetTextExpanded(bool expanded) => _isTextExpanded = expanded;
        public void SetCustomSize(Vector2 size) => _customSize = size;

        #region Choice Operations

        public void AddChoice(DSChoiceData choice)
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

        public void SetChoices(List<DSChoiceData> choices)
        {
            _choices = choices ?? new List<DSChoiceData>();
        }

        #endregion

        #region Event Operations

        public void AddEvent(DSEventData eventData)
        {
            if (eventData == null) throw new ArgumentNullException(nameof(eventData));
            _events.Add(eventData);
        }

        public void RemoveEvent(int index)
        {
            if (index >= 0 && index < _events.Count)
            {
                _events.RemoveAt(index);
            }
        }

        public void RemoveEvent(string eventId)
        {
            _events.RemoveAll(e => e.Id == eventId);
        }

        public void ClearEvents()
        {
            _events.Clear();
        }

        public void SetEvents(List<DSEventData> events)
        {
            _events = events ?? new List<DSEventData>();
        }

        #endregion

        /// <summary>
        /// Creates a deep copy of this node data
        /// </summary>
        public DSNodeData Clone()
        {
            var clone = new DSNodeData
            {
                _id = _id,
                _name = _name,
                _text = _text,
                _dialogueType = _dialogueType,
                _position = _position,
                _groupId = _groupId,
                _isTextExpanded = _isTextExpanded,
                _customSize = _customSize
            };

            clone._choices = new List<DSChoiceData>();
            foreach (var choice in _choices)
            {
                clone._choices.Add(choice.Clone());
            }

            clone._events = new List<DSEventData>();
            foreach (var evt in _events)
            {
                clone._events.Add(evt.Clone());
            }

            return clone;
        }
    }

    /// <summary>
    /// Serializable data for a dialogue choice/option
    /// </summary>
    [Serializable]
    public class DSChoiceData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _text;
        [SerializeField] private int _portIndex;

        public string Id => _id;
        public string Text => _text;
        public int PortIndex => _portIndex;

        public DSChoiceData()
        {
            _id = Guid.NewGuid().ToString();
            _text = "Next Dialogue";
            _portIndex = 0;
        }

        public DSChoiceData(string text, int portIndex = 0)
        {
            _id = Guid.NewGuid().ToString();
            _text = text;
            _portIndex = portIndex;
        }

        public void SetId(string id) => _id = id;
        public void SetText(string text) => _text = text;
        public void SetPortIndex(int index) => _portIndex = index;

        public DSChoiceData Clone()
        {
            return new DSChoiceData
            {
                _id = _id,
                _text = _text,
                _portIndex = _portIndex
            };
        }
    }

    /// <summary>
    /// Serializable data for an event output port
    /// </summary>
    [Serializable]
    public class DSEventData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _eventName;

        public string Id => _id;
        public string EventName => _eventName;

        public DSEventData()
        {
            _id = Guid.NewGuid().ToString();
            _eventName = "New Event";
        }

        public DSEventData(string eventName)
        {
            _id = Guid.NewGuid().ToString();
            _eventName = eventName;
        }

        public DSEventData(string id, string eventName)
        {
            _id = id;
            _eventName = eventName;
        }

        public void SetId(string id) => _id = id;
        public void SetEventName(string name) => _eventName = name;

        public DSEventData Clone()
        {
            return new DSEventData
            {
                _id = _id,
                _eventName = _eventName
            };
        }
    }
}