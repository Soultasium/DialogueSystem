using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI.Samples
{
    /// <summary>
    /// Example of a game reacting to dialogue events: an Event node whose ID is listed here changes the background,
    /// and rewinding past it brings the previous one back (tick "Undo on rewind" on the node).
    /// </summary>
    public class DialogueBackground : MonoBehaviour
    {
        [Serializable]
        private struct Background
        {
            public string EventId;
            public Sprite Sprite;
        }

        [SerializeField] private DialogueBootstrap _bootstrap;
        [SerializeField] private Image _image;
        [SerializeField] private List<Background> _backgrounds = new List<Background>();

        // What was shown before each change, newest last.
        private readonly Stack<(string eventId, Sprite previous)> _changes = new Stack<(string, Sprite)>();

        private DialogueSystem _dialogues;

        public Sprite Current => _image.enabled ? _image.sprite : null;

        private void Awake() => Show(null);

        // In Start: the bootstrap creates the system in its Awake.
        private void Start()
        {
            _dialogues = _bootstrap != null ? _bootstrap.Dialogues : null;

            if (_dialogues == null)
                return;

            _dialogues.Started += Forget;
            _dialogues.EventRaised += OnEventRaised;
            _dialogues.EventReverted += OnEventReverted;
        }

        private void OnDestroy()
        {
            if (_dialogues == null)
                return;

            _dialogues.Started -= Forget;
            _dialogues.EventRaised -= OnEventRaised;
            _dialogues.EventReverted -= OnEventReverted;
        }

        /// <summary>
        /// Switch to the background of the event, if it has one.
        /// </summary>
        public void Apply(string eventId)
        {
            int index = _backgrounds.FindIndex(background => background.EventId == eventId);

            if (index < 0)
                return;

            _changes.Push((eventId, Current));
            Show(_backgrounds[index].Sprite);
        }

        /// <summary>
        /// Take back the latest change, if this event made it.
        /// </summary>
        public void Revert(string eventId)
        {
            if (_changes.Count > 0 && _changes.Peek().eventId == eventId)
                Show(_changes.Pop().previous);
        }

        private void OnEventRaised(DialogueEventBase dialogueEvent) => Apply(dialogueEvent.Id);

        private void OnEventReverted(DialogueEventBase dialogueEvent) => Revert(dialogueEvent.Id);

        // A new dialogue cannot rewind into the one before.
        private void Forget() => _changes.Clear();

        private void Show(Sprite sprite)
        {
            _image.sprite = sprite;
            _image.enabled = sprite != null;
        }
    }
}
