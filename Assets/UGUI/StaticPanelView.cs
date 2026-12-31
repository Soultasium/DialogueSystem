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

        [Header("Portrait")]
        [Tooltip("Optional. Shows the speaker's picture on the speaker's side of the panel.")]
        [SerializeField] private Image _portrait;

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
            ShowPortrait(null);
        }

        public override bool CanScrollText(bool down) => _scrollArea.CanScroll(down);

        public override bool TryScrollToEnd() => _scrollArea.TryScrollToEnd();

        protected virtual void ShowSpeaker(SpeakerDefinition speaker)
        {
            ShowPortrait(speaker);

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
        protected virtual void PlaceNameBox(bool onRight) => PlaceOnSide(_nameBox, onRight);

        /// <summary>
        /// A speaker without a picture shows none. Pass null to hide it.
        /// </summary>
        protected virtual void ShowPortrait(SpeakerDefinition speaker)
        {
            if (_portrait == null)
                return;

            Sprite sprite = speaker?.Portrait;
            _portrait.gameObject.SetActive(sprite != null);

            if (sprite == null)
                return;

            _portrait.sprite = sprite;
            PlaceOnSide(_portrait.rectTransform, speaker.Side == SpeakerSide.Right);
        }

        // Keeps the distance from the edge, measured from the side it is on.
        private static void PlaceOnSide(RectTransform rect, bool onRight)
        {
            float x = onRight ? 1f : 0f;
            float inset = Mathf.Abs(rect.anchoredPosition.x);

            rect.anchorMin = new Vector2(x, rect.anchorMin.y);
            rect.anchorMax = new Vector2(x, rect.anchorMax.y);
            rect.pivot = new Vector2(x, rect.pivot.y);
            rect.anchoredPosition = new Vector2(onRight ? -inset : inset, rect.anchoredPosition.y);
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
