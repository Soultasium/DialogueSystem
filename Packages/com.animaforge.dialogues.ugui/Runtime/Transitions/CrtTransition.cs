using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// Switches the window on and off like an old CRT television: a bright line appears, then unfolds vertically.
    /// Closing plays it backwards.
    /// </summary>
    public class CrtTransition : DialogueTransition
    {
        [Tooltip("Scaled around its pivot, so put the pivot in its middle.")]
        [SerializeField] private RectTransform _window;

        [Tooltip("Optional white overlay covering the window, brightest while it is a thin line.")]
        [SerializeField] private Graphic _flash;

        [Tooltip("Part of the animation spent stretching the line, before it unfolds.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _linePart = 0.35f;

        [SerializeField, Range(0.005f, 0.2f)] private float _lineThickness = 0.015f;
        [SerializeField, Range(0f, 1f)] private float _lineStartWidth = 0.05f;

        protected override void Apply(float progress)
        {
            float line = Mathf.Clamp01(progress / _linePart);
            float unfold = Mathf.Clamp01((progress - _linePart) / (1f - _linePart));

            float width = Mathf.Lerp(_lineStartWidth, 1f, EaseOut(line));
            float height = Mathf.Lerp(_lineThickness, 1f, EaseOut(unfold));
            _window.localScale = new Vector3(width, height, 1f);

            if (_flash == null)
                return;

            float brightness = 1f - unfold;
            Color color = _flash.color;
            color.a = brightness * brightness;
            _flash.color = color;
            _flash.enabled = color.a > 0f;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
