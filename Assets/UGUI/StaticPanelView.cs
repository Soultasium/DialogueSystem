using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// The JRPG style panel: a name box above a fixed text window. Choices take the place of the line.
    /// </summary>
    public class StaticPanelView : DialogueViewBase
    {
        [Header("Text")]
        [SerializeField] private TMP_Text _lineText;
        [SerializeField] private DialogueScrollArea _scrollArea;

        [Tooltip("Optional mark after the last character, shown once the line is complete. A child of the line text.")]
        [SerializeField] private RectTransform _continueMarker;

        [Header("Name box")]
        [SerializeField] private RectTransform _nameBox;
        [SerializeField] private TMP_Text _nameText;

        [Tooltip("Tinted with the speaker's colour.")]
        [SerializeField] private Graphic _nameFrame;

        [SerializeField] private bool _tintNameText;

        [Tooltip("Move the name box to the right for speakers on the right side, such as the player.")]
        [SerializeField] private bool _moveNameToSpeakerSide = true;

        private int _characterCount;

        public override int ShowLine(DialogueLine line)
        {
            ShowSpeaker(line.Speaker);

            _lineText.gameObject.SetActive(true);
            _lineText.text = line.Text;
            _lineText.maxVisibleCharacters = 0;
            _lineText.ForceMeshUpdate();
            _characterCount = _lineText.textInfo.characterCount;

            SetMarkerVisible(false);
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
            _nameBox.gameObject.SetActive(false);
        }

        public override bool CanScrollText(bool down) => _scrollArea.CanScroll(down);

        public override bool TryScrollToEnd() => _scrollArea.TryScrollToEnd();

        protected virtual void ShowSpeaker(SpeakerDefinition speaker)
        {
            bool hasName = !string.IsNullOrEmpty(speaker.DisplayName);
            _nameBox.gameObject.SetActive(hasName);

            if (!hasName)
                return;

            _nameText.text = speaker.DisplayName;

            if (_tintNameText)
                _nameText.color = speaker.Color;

            if (_nameFrame != null)
                _nameFrame.color = speaker.Color;

            PlaceNameBox(_moveNameToSpeakerSide && speaker.Side == SpeakerSide.Right);
        }

        // The box is laid out for the left side; the right side mirrors it.
        protected virtual void PlaceNameBox(bool onRight)
        {
            float x = onRight ? 1f : 0f;
            float inset = Mathf.Abs(_nameBox.anchoredPosition.x);

            _nameBox.anchorMin = new Vector2(x, _nameBox.anchorMin.y);
            _nameBox.anchorMax = new Vector2(x, _nameBox.anchorMax.y);
            _nameBox.pivot = new Vector2(x, _nameBox.pivot.y);
            _nameBox.anchoredPosition = new Vector2(onRight ? -inset : inset, _nameBox.anchoredPosition.y);
        }

        private void ClearLine()
        {
            _lineText.text = string.Empty;
            _characterCount = 0;
            SetMarkerVisible(false);

            // Takes no room in the layout, so the choices start at the top.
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
