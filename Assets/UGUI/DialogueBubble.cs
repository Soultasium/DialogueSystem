using AnimaForge.Dialogues.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// One message of a chat: the speaker's name above a bubble in the speaker's colour, on the speaker's side.
    /// A line without a speaker is narration, in the middle. The bubble is as wide as the whole text from the
    /// start, and grows downwards as new lines appear.
    /// </summary>
    public class DialogueBubble : MonoBehaviour
    {
        [SerializeField] private VerticalLayoutGroup _row;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private Graphic _background;
        [SerializeField] private LayoutElement _bubbleSize;

        [Tooltip("Placed at the top left of the bubble, at its final size, so words do not move while it grows.")]
        [SerializeField] private TMP_Text _messageText;

        [Tooltip("Space between the bubble's edge and the text.")]
        [SerializeField] private RectOffset _padding;

        [Tooltip("A bubble is as wide as its text up to this width, then the text wraps.")]
        [SerializeField, Min(50f)] private float _maxTextWidth = 560f;

        [SerializeField] private Color _narrationColor = new Color(0.16f, 0.14f, 0.2f, 0.9f);
        [SerializeField] private Color _darkTextColor = new Color(0.08f, 0.06f, 0.1f);
        [SerializeField] private Color _lightTextColor = new Color(0.97f, 0.96f, 0.98f);

        /// <summary>
        /// The dialogue step the message belongs to, see <see cref="DialogueLine.StepIndex"/>.
        /// </summary>
        public int StepIndex { get; private set; }

        /// <summary>Returns the number of characters of the message.</summary>
        public virtual int Bind(DialogueLine line, bool showName)
        {
            StepIndex = line.StepIndex;

            SpeakerDefinition speaker = line.Speaker;
            bool narration = !speaker.IsPlayer && string.IsNullOrEmpty(speaker.DisplayName);

            _row.childAlignment = narration ? TextAnchor.UpperCenter
                : speaker.Side == SpeakerSide.Right ? TextAnchor.UpperRight
                : TextAnchor.UpperLeft;

            _nameText.gameObject.SetActive(showName && !string.IsNullOrEmpty(speaker.DisplayName));
            _nameText.text = speaker.DisplayName;
            _nameText.color = speaker.Color;

            Color color = narration ? _narrationColor : speaker.Color;
            _background.color = color;
            _messageText.color = IsLight(color) ? _darkTextColor : _lightTextColor;

            _messageText.text = line.Text;
            _messageText.maxVisibleCharacters = int.MaxValue;

            float width = Mathf.Min(Mathf.Ceil(_messageText.GetPreferredValues(line.Text).x), _maxTextWidth);
            float height = Mathf.Ceil(_messageText.GetPreferredValues(line.Text, width, 0f).y);
            _messageText.rectTransform.sizeDelta = new Vector2(width, height);
            _messageText.ForceMeshUpdate();
            _bubbleSize.preferredWidth = width + _padding.horizontal;

            int characterCount = _messageText.textInfo.characterCount;
            FitHeight(characterCount);

            return characterCount;
        }

        public void SetVisibleCharacters(int count)
        {
            _messageText.maxVisibleCharacters = count;
            _messageText.ForceMeshUpdate();
            FitHeight(count);
        }

        // Sizes the bubble down to the line the last visible character is on.
        private void FitHeight(int count)
        {
            TMP_TextInfo info = _messageText.textInfo;
            float height = 0f;

            if (info.lineCount > 0)
            {
                // An empty bubble is as high as the first line.
                int visible = Mathf.Min(count, info.characterCount);
                int lastLine = visible > 0 ? info.characterInfo[visible - 1].lineNumber : 0;

                // The text hangs from its top left corner, so positions below it are negative.
                height = -info.lineInfo[lastLine].descender;
            }

            _bubbleSize.preferredHeight = Mathf.Ceil(height) + _padding.vertical;
        }

        // Perceived brightness, to keep the text readable on any speaker colour.
        private static bool IsLight(Color color) => 0.299f * color.r + 0.587f * color.g + 0.114f * color.b > 0.55f;
    }
}
