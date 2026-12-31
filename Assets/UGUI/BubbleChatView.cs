using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using UnityEngine;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// A messenger style chat: every line and every answer stays as a bubble, choices are listed across the
    /// bottom.
    /// <para>
    /// With rewind available the mouse wheel rewinds, and the history is scrolled by dragging it. Without, the
    /// wheel scrolls the history.
    /// </para>
    /// </summary>
    public class BubbleChatView : DialogueViewBase
    {
        [SerializeField] private DialogueScrollArea _history;
        [SerializeField] private DialogueBubble _bubblePrefab;

        [Tooltip("Messengers usually leave out your own name.")]
        [SerializeField] private bool _showPlayerName;

        private readonly List<DialogueBubble> _bubbles = new List<DialogueBubble>();

        private DialogueBubble _latestLine;
        private float _wheelSensitivity;
        private bool _rewindAvailable;

        public IReadOnlyList<DialogueBubble> Bubbles => _bubbles;

        protected override void Awake()
        {
            base.Awake();
            _wheelSensitivity = _history.ScrollRect.scrollSensitivity;
        }

        public override void Show()
        {
            // A new conversation. Hiding keeps the bubbles, so they stay while the window closes.
            RemoveBubbles(0);
            base.Show();
        }

        public override int ShowLine(DialogueLine line)
        {
            _latestLine = AddBubble(line, out int characterCount);
            _latestLine.SetVisibleCharacters(0);
            _history.ScrollToBottom();

            return characterCount;
        }

        public override void SetVisibleCharacters(int count)
        {
            if (_latestLine != null)
                _latestLine.SetVisibleCharacters(count);
        }

        public override void ShowChoices(SpeakerDefinition speaker, IReadOnlyList<string> choices)
        {
            base.ShowChoices(speaker, choices);

            // The list takes room from the history.
            _history.ScrollToBottom();
        }

        public override void ShowAnswer(DialogueLine answer)
        {
            AddBubble(answer, out int characterCount).SetVisibleCharacters(characterCount);
            _history.ScrollToBottom();
        }

        public override void RemoveFrom(int stepIndex, DialogueLine remaining)
        {
            RemoveBubbles(stepIndex);
            _history.ScrollToBottom();
        }

        public override void SetRewindAvailable(bool available)
        {
            _rewindAvailable = available;
            _history.ScrollRect.scrollSensitivity = available ? 0f : _wheelSensitivity;
        }

        public override bool CanScrollText(bool down) => !_rewindAvailable && _history.CanScroll(down);

        public override bool TryScrollToEnd() => _history.TryScrollToEnd();

        private DialogueBubble AddBubble(DialogueLine line, out int characterCount)
        {
            DialogueBubble bubble = Instantiate(_bubblePrefab, _history.ScrollRect.content);
            characterCount = bubble.Bind(line, _showPlayerName || !line.Speaker.IsPlayer);
            _bubbles.Add(bubble);

            return bubble;
        }

        private void RemoveBubbles(int fromStep)
        {
            for (int i = _bubbles.Count - 1; i >= 0; i--)
            {
                DialogueBubble bubble = _bubbles[i];

                if (bubble != null && bubble.StepIndex < fromStep)
                    continue;

                _bubbles.RemoveAt(i);

                if (bubble == null)
                    continue;

                // Destroy waits for the end of the frame; inactive bubbles leave the layout at once.
                bubble.gameObject.SetActive(false);

                if (Application.isPlaying)
                    Destroy(bubble.gameObject);
                else
                    DestroyImmediate(bubble.gameObject);
            }

            _latestLine = null;
        }
    }
}
