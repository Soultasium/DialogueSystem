using System;
using System.Collections.Generic;
using Soulpace.Dialogues.Data;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Serializable data for a single dialogue node.
    /// Contains all node properties including events.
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
        
        [SerializeField] private List<DSChoiceData> _choices = new List<DSChoiceData>();
        [SerializeField] private List<DSDialogueEventData> _onStartEvents = new List<DSDialogueEventData>();
        [SerializeField] private List<DSDialogueEventData> _onEndEvents = new List<DSDialogueEventData>();

        // Properties
        public string Id => _id;
        public string Name => _name;
        public string Text => _text;
        public DSDialogueType DialogueType => _dialogueType;
        public Vector2 Position => _position;
        public string GroupId => _groupId;
        
        public IReadOnlyList<DSChoiceData> Choices => _choices;
        public IReadOnlyList<DSDialogueEventData> OnStartEvents => _onStartEvents;
        public IReadOnlyList<DSDialogueEventData> OnEndEvents => _onEndEvents;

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
            _choices = new List<DSChoiceData>();
            _onStartEvents = new List<DSDialogueEventData>();
            _onEndEvents = new List<DSDialogueEventData>();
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
            _choices = new List<DSChoiceData>();
            _onStartEvents = new List<DSDialogueEventData>();
            _onEndEvents = new List<DSDialogueEventData>();
        }

        // Setters (for modification operations)
        public void SetId(string id) => _id = id;
        public void SetName(string name) => _name = name;
        public void SetText(string text) => _text = text;
        public void SetDialogueType(DSDialogueType type) => _dialogueType = type;
        public void SetPosition(Vector2 position) => _position = position;
        public void SetGroupId(string groupId) => _groupId = groupId;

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

        public void UpdateChoice(int index, DSChoiceData choice)
        {
            if (index >= 0 && index < _choices.Count && choice != null)
            {
                _choices[index] = choice;
            }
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

        public void AddOnStartEvent(DSDialogueEventData eventData)
        {
            if (eventData == null) throw new ArgumentNullException(nameof(eventData));
            _onStartEvents.Add(eventData);
        }

        public void RemoveOnStartEvent(string eventId)
        {
            _onStartEvents.RemoveAll(e => e.Id == eventId);
        }

        public void ClearOnStartEvents()
        {
            _onStartEvents.Clear();
        }

        public void AddOnEndEvent(DSDialogueEventData eventData)
        {
            if (eventData == null) throw new ArgumentNullException(nameof(eventData));
            _onEndEvents.Add(eventData);
        }

        public void RemoveOnEndEvent(string eventId)
        {
            _onEndEvents.RemoveAll(e => e.Id == eventId);
        }

        public void ClearOnEndEvents()
        {
            _onEndEvents.Clear();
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
                _groupId = _groupId
            };

            clone._choices = new List<DSChoiceData>();
            foreach (var choice in _choices)
            {
                clone._choices.Add(choice.Clone());
            }

            clone._onStartEvents = new List<DSDialogueEventData>();
            foreach (var evt in _onStartEvents)
            {
                clone._onStartEvents.Add(evt.Clone());
            }

            clone._onEndEvents = new List<DSDialogueEventData>();
            foreach (var evt in _onEndEvents)
            {
                clone._onEndEvents.Add(evt.Clone());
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
}
