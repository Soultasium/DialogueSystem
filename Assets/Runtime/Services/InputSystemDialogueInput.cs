using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Reads the actions of a <see cref="DialogueInputConfig"/>. Dispose it to turn off the actions it turned on.
    /// </summary>
    public class InputSystemDialogueInput : IDialogueInput, IDisposable
    {
        private readonly DialogueInputConfig _config;

        // A touchpad swipe reports a scroll in many frames; it should count as one step.
        private readonly float _scrollCooldown;

        private readonly List<InputAction> _enabledHere = new List<InputAction>();

        private float _nextScrollTime;
        private int _scrollFrame = -1;
        private int _scroll;

        /// <param name="config">Without one there are no shortcuts.</param>
        public InputSystemDialogueInput(DialogueInputConfig config, float scrollCooldown = 0.15f)
        {
            _config = config;
            _scrollCooldown = scrollCooldown;

            if (_config == null)
                return;

            Enable(_config.Advance);
            Enable(_config.Skip);
            Enable(_config.Scroll);

            foreach (InputActionReference choice in _config.Choices)
                Enable(choice);
        }

        public bool Advance => _config != null && WasPressed(_config.Advance);
        public bool Skip => _config != null && (ActionOf(_config.Skip)?.IsPressed() ?? false);
        public bool WheelAdvance => ScrollStep < 0;
        public bool Rewind => ScrollStep > 0;

        public int ChoiceIndex
        {
            get
            {
                if (_config == null)
                    return -1;

                for (int i = 0; i < _config.Choices.Length; i++)
                {
                    if (WasPressed(_config.Choices[i]))
                        return i;
                }

                return -1;
            }
        }

        public void Dispose()
        {
            foreach (InputAction action in _enabledHere)
                action.Disable();

            _enabledHere.Clear();
        }

        // -1 down, 1 up, 0 none. Read once per frame, so WheelAdvance and Rewind agree.
        private int ScrollStep
        {
            get
            {
                if (_scrollFrame == Time.frameCount)
                    return _scroll;

                _scrollFrame = Time.frameCount;
                _scroll = 0;

                InputAction action = ActionOf(_config != null ? _config.Scroll : null);
                float value = action != null ? action.ReadValue<float>() : 0f;

                if (value != 0f && Time.unscaledTime >= _nextScrollTime)
                {
                    _scroll = value > 0f ? 1 : -1;
                    _nextScrollTime = Time.unscaledTime + _scrollCooldown;
                }

                return _scroll;
            }
        }

        private static InputAction ActionOf(InputActionReference reference) =>
            reference != null ? reference.action : null;

        private static bool WasPressed(InputActionReference reference) =>
            ActionOf(reference)?.WasPerformedThisFrame() ?? false;

        // Actions the game already enabled stay the game's to disable.
        private void Enable(InputActionReference reference)
        {
            InputAction action = ActionOf(reference);

            if (action == null || action.enabled)
                return;

            action.Enable();
            _enabledHere.Add(action);
        }
    }
}
