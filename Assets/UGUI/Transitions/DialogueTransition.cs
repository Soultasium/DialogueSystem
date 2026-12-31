using System;
using UnityEngine;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// Opening and closing animation of a dialogue window. Derive from it for your own: only
    /// <see cref="Apply"/> has to draw a given point of the animation.
    /// </summary>
    public abstract class DialogueTransition : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _openDuration = 0.35f;
        [SerializeField, Min(0f)] private float _closeDuration = 0.3f;

        private Action _onClosed;
        private float _progress; // 0 closed, 1 open
        private float _direction; // 1 opening, -1 closing, 0 still

        public bool IsOpening => _direction > 0f;
        public bool IsClosing => _direction < 0f;

        /// <summary>
        /// Open from wherever the window is now, so closing can be interrupted.
        /// </summary>
        public void Open()
        {
            _onClosed = null;
            _direction = 1f;
            Step(0f);
        }

        public void Close(Action onClosed)
        {
            _onClosed = onClosed;
            _direction = -1f;
            Step(0f);
        }

        /// <summary>
        /// Advance the animation. Called every frame.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_direction == 0f)
                return;

            float duration = _direction > 0f ? _openDuration : _closeDuration;
            float change = duration > 0f ? deltaTime / duration : 1f;

            _progress = Mathf.Clamp01(_progress + _direction * change);
            Apply(_progress);

            if (_direction > 0f && _progress >= 1f)
            {
                _direction = 0f;
            }
            else if (_direction < 0f && _progress <= 0f)
            {
                _direction = 0f;

                Action closed = _onClosed;
                _onClosed = null;
                closed?.Invoke();
            }
        }

        /// <param name="progress">0 is closed, 1 is open.</param>
        protected abstract void Apply(float progress);

        // Unscaled, so a dialogue can open while the game is paused.
        private void Update() => Step(Time.unscaledDeltaTime);
    }
}
