using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using TMPro;
using UnityEngine;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// A view that shows one turn at a time in a scrollable text: a line, or the choices in its place. Derived
    /// views decide how the speaker is shown and where things are.
    /// </summary>
    public abstract class TextDialogueView : DialogueViewBase
    {
        [Header("Text")]
        [SerializeField] private TMP_Text _lineText;
        [SerializeField] private DialogueScrollArea _scrollArea;

        [Tooltip("Optional mark after the last character, shown once the line is complete. A child of the line text.")]
        [SerializeField] private RectTransform _continueMarker;

        private int _characterCount;

        protected TMP_Text LineText => _lineText;
        protected DialogueScrollArea ScrollArea => _scrollArea;

        public override int ShowLine(DialogueLine line)
        {
            ShowSpeaker(line.Speaker);

            _lineText.gameObject.SetActive(true);
            _lineText.text = line.Text;
            _lineText.maxVisibleCharacters = 0;
            _lineText.ForceMeshUpdate();
            _characterCount = _lineText.textInfo.characterCount;

            SetMarkerVisible(false);
            OnTextChanged();
            _scrollArea.ScrollToTop();

            return _characterCount;
        }

        public override void SetVisibleCharacters(int count)
        {
            _lineText.maxVisibleCharacters = count;
            SetMarkerVisible(count >= _characterCount);
        }

        public override void ShowChoices(SpeakerDefinition speaker, IReadOnlyList<string> choices)
        {
            ClearLine();
            ShowSpeaker(speaker);
            base.ShowChoices(speaker, choices);
            OnTextChanged();
            _scrollArea.ScrollToTop();
        }

        public override void RemoveFrom(int stepIndex, DialogueLine remaining)
        {
            if (remaining != null)
            {
                SetVisibleCharacters(ShowLine(remaining));
                return;
            }

            ClearLine();
            HideSpeaker();
        }

        public override bool CanScrollText(bool down) => _scrollArea.CanScroll(down);

        public override bool TryScrollToEnd() => _scrollArea.TryScrollToEnd();

        protected abstract void ShowSpeaker(SpeakerDefinition speaker);

        protected abstract void HideSpeaker();

        /// <summary>
        /// The text or the choices changed, before the view scrolls to their top.
        /// </summary>
        protected virtual void OnTextChanged()
        {
        }

        protected void ClearLine()
        {
            _lineText.text = string.Empty;
            _characterCount = 0;
            SetMarkerVisible(false);

            // Takes no room in the layout, so choices below start at the top.
            _lineText.gameObject.SetActive(false);
        }

        private void SetMarkerVisible(bool visible)
        {
            if (_continueMarker == null)
                return;

            visible &= _characterCount > 0;
            _continueMarker.gameObject.SetActive(visible);

            if (!visible)
                return;

            _lineText.ForceMeshUpdate();
            TMP_CharacterInfo last = _lineText.textInfo.characterInfo[_characterCount - 1];
            _continueMarker.localPosition = new Vector3(last.xAdvance, (last.ascender + last.descender) * 0.5f);
        }
    }
}
