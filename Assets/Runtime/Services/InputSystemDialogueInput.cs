using UnityEngine;
using UnityEngine.InputSystem;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Mouse wheel down advances, wheel up rewinds, keys 1-9 pick a choice.
    /// </summary>
    public class InputSystemDialogueInput : IDialogueInput
    {
        // A touchpad swipe reports a scroll in many frames; it should count as one step.
        private readonly float _scrollCooldown;

        private float _nextScrollTime;
        private int _scrollFrame = -1;
        private int _scroll;

        public InputSystemDialogueInput(float scrollCooldown = 0.15f)
        {
            _scrollCooldown = scrollCooldown;
        }

        public bool Advance => Scroll < 0;
        public bool Rewind => Scroll > 0;

        public int ChoiceIndex
        {
            get
            {
                Keyboard keyboard = Keyboard.current;

                if (keyboard == null)
                    return -1;

                for (int i = 0; i < 9; i++)
                {
                    if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
                        return i;
                }

                return -1;
            }
        }

        // -1 down, 1 up, 0 none. Read once per frame, so Advance and Rewind agree.
        private int Scroll
        {
            get
            {
                if (_scrollFrame == Time.frameCount)
                    return _scroll;

                _scrollFrame = Time.frameCount;
                _scroll = 0;

                float delta = Mouse.current?.scroll.ReadValue().y ?? 0f;

                if (delta != 0f && Time.unscaledTime >= _nextScrollTime)
                {
                    _scroll = delta > 0f ? 1 : -1;
                    _nextScrollTime = Time.unscaledTime + _scrollCooldown;
                }

                return _scroll;
            }
        }
    }
}
