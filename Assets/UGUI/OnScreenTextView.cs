using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// Text on a plain box at the bottom middle of the screen, like subtitles. The box is as high as its text, up
    /// to a limit where the text scrolls. Choices appear in the middle of the screen.
    /// </summary>
    public class OnScreenTextView : TextDialogueView
    {
        [Header("Box")]
        [SerializeField] private RectTransform _box;

        [Tooltip("Above the line, in the speaker's colour. Optional.")]
        [SerializeField] private TMP_Text _nameText;

        [SerializeField, Min(0f)] private float _bottomMargin = 60f;
        [SerializeField, Min(0f)] private float _minHeight = 100f;
        [SerializeField, Min(0f)] private float _maxHeight = 260f;

        [Tooltip("Space above and below the text together.")]
        [SerializeField, Min(0f)] private float _verticalPadding = 40f;

        public override int ShowLine(DialogueLine line)
        {
            _box.gameObject.SetActive(true);
            return base.ShowLine(line);
        }

        // The choices have their own place, so the box makes way for them.
        public override void ShowChoices(SpeakerDefinition speaker, IReadOnlyList<string> choices)
        {
            ClearLine();
            _box.gameObject.SetActive(false);
            ChoiceList.Show(choices, SelectChoice);
        }

        public override void RemoveFrom(int stepIndex, DialogueLine remaining)
        {
            base.RemoveFrom(stepIndex, remaining);

            if (remaining == null)
                _box.gameObject.SetActive(false);
        }

        protected override void ShowSpeaker(SpeakerDefinition speaker)
        {
            if (_nameText == null)
                return;

            bool hasName = !string.IsNullOrEmpty(speaker.DisplayName);
            _nameText.gameObject.SetActive(hasName);
            _nameText.text = speaker.DisplayName;
            _nameText.color = speaker.Color;
        }

        protected override void HideSpeaker()
        {
            if (_nameText != null)
                _nameText.gameObject.SetActive(false);
        }

        // Sized for the whole line at once, so the box does not move while the text appears.
        protected override void OnTextChanged()
        {
            RectTransform content = ScrollArea.ScrollRect.content;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);

            float height = Mathf.Clamp(content.rect.height + _verticalPadding, _minHeight, _maxHeight);
            _box.sizeDelta = new Vector2(_box.sizeDelta.x, height);

            // The pivot is in the middle for the opening animation; this keeps the bottom edge in place.
            _box.anchoredPosition = new Vector2(_box.anchoredPosition.x, _bottomMargin + height * 0.5f);
        }
    }
}
