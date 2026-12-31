using AnimaForge.Dialogues.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// The JRPG style panel: a name box above a fixed text window. Choices take the place of the line.
    /// </summary>
    public class StaticPanelView : TextDialogueView
    {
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

        protected override void ShowSpeaker(SpeakerDefinition speaker)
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

        protected override void HideSpeaker()
        {
            _nameBox.gameObject.SetActive(false);
            ShowPortrait(null);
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
    }
}
