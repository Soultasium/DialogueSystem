using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// Tells whether the mouse wheel would still scroll a <see cref="ScrollRect"/>, and shows marks while there
    /// is more to read above or below.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class DialogueScrollArea : MonoBehaviour
    {
        private const float TOLERANCE = 4f;

        [Tooltip("Optional, shown while text is hidden above. Keep it outside the masked viewport.")]
        [SerializeField] private RectTransform _moreAbove;

        [Tooltip("Optional, shown while text is hidden below.")]
        [SerializeField] private RectTransform _moreBelow;

        [Tooltip("How fast advancing scrolls to the end of the text, in canvas units per second.")]
        [SerializeField, Min(1f)] private float _scrollSpeed = 600f;

        [Header("Mark movement")]
        [SerializeField] private float _bobDistance = 4f;
        [SerializeField] private float _bobSpeed = 4f;

        private float _bob;
        private bool _isScrollingToEnd;
        private float _lastPosition; // as the animation left it, to notice when the player scrolls

        private ScrollRect _scrollRect;
        private bool _canScrollDown;
        private bool _canScrollUp;

        public ScrollRect ScrollRect => _scrollRect != null ? _scrollRect : _scrollRect = GetComponent<ScrollRect>();

        public bool CanScroll(bool down) => isActiveAndEnabled && (down ? _canScrollDown : _canScrollUp);

        public void ScrollToTop() => SetPosition(1f);

        public void ScrollToBottom() => SetPosition(0f);

        /// <summary>
        /// If something is hidden below, start scrolling to the end and return true. Called again on the way, it
        /// arrives at once.
        /// </summary>
        public bool TryScrollToEnd()
        {
            Canvas.ForceUpdateCanvases();

            if (!isActiveAndEnabled || Overflow * ScrollRect.verticalNormalizedPosition <= TOLERANCE)
                return false;

            if (_isScrollingToEnd)
            {
                ScrollToBottom();
            }
            else
            {
                _isScrollingToEnd = true;
                _lastPosition = ScrollRect.verticalNormalizedPosition;
            }

            return true;
        }

        /// <summary>
        /// Advance the scrolling started by <see cref="TryScrollToEnd"/>. Happens every frame.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (!_isScrollingToEnd)
                return;

            float position = ScrollRect.verticalNormalizedPosition;
            float overflow = Overflow;

            // The wheel or a drag moved the text: the player takes over.
            if (overflow <= 0f || Mathf.Abs(position - _lastPosition) > 0.001f)
            {
                _isScrollingToEnd = false;
                return;
            }

            ScrollRect.verticalNormalizedPosition =
                Mathf.MoveTowards(position, 0f, _scrollSpeed * deltaTime / overflow);
            _lastPosition = ScrollRect.verticalNormalizedPosition;
            _isScrollingToEnd = _lastPosition > 0f;
        }

        private RectTransform Viewport =>
            ScrollRect.viewport != null ? ScrollRect.viewport : (RectTransform)ScrollRect.transform;

        // Height of the text that does not fit.
        private float Overflow => ScrollRect.content.rect.height - Viewport.rect.height;

        // Measured at the end of the frame: in the next one, the ScrollRect and the dialogue both react to the same
        // wheel step, in no fixed order, and the answer must be the one from before that step.
        private void LateUpdate()
        {
            Step(Time.unscaledDeltaTime);
            Refresh();
            Bob(Mathf.Sin(Time.unscaledTime * _bobSpeed) * _bobDistance);
        }

        /// <summary>
        /// Measure the text and update the marks. Happens every frame.
        /// </summary>
        public void Refresh()
        {
            float overflow = Overflow;
            float fromBottom = overflow * ScrollRect.verticalNormalizedPosition;
            bool below = overflow > TOLERANCE && fromBottom > TOLERANCE;
            bool above = overflow > TOLERANCE && overflow - fromBottom > TOLERANCE;

            SetShown(_moreBelow, below);
            SetShown(_moreAbove, above);

            // The wheel only reaches the text while the pointer is over it.
            bool pointed = IsPointerOver(Viewport);

            _canScrollDown = below && pointed;
            _canScrollUp = above && pointed;
        }

        private static void SetShown(RectTransform mark, bool shown)
        {
            if (mark != null && mark.gameObject.activeSelf != shown)
                mark.gameObject.SetActive(shown);
        }

        // Moves both marks, each away from the text and back.
        private void Bob(float offset)
        {
            float change = offset - _bob;
            _bob = offset;

            if (_moreBelow != null)
                _moreBelow.anchoredPosition -= new Vector2(0f, change);

            if (_moreAbove != null)
                _moreAbove.anchoredPosition += new Vector2(0f, change);
        }

        private void SetPosition(float position)
        {
            _isScrollingToEnd = false;

            Canvas.ForceUpdateCanvases();
            ScrollRect.verticalNormalizedPosition = position;

            _canScrollDown = false;
            _canScrollUp = false;
        }

        private bool IsPointerOver(RectTransform area)
        {
            if (Mouse.current == null)
                return false;

            Canvas canvas = area.GetComponentInParent<Canvas>().rootCanvas;
            Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            return RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)ScrollRect.transform, Mouse.current.position.ReadValue(), eventCamera);
        }
    }
}
