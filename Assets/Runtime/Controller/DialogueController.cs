using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// All behaviour between the runner and a view: typing, advancing, skipping, rewinding and choices.
    /// </summary>
    public class DialogueController : IDisposable
    {
        private readonly DialogueRunner _runner;
        private readonly IDialogueView _view;
        private readonly IDialogueInput _input;
        private readonly DialogueViewConfig _config;
        private readonly IDialoguePreferences _preferences;
        private readonly IDialogueAudio _audio;

        private SpeakerRegistry _speakers;

        // Lines still on the way taken, oldest first. Answers are not lines of the dialogue.
        private readonly List<DialogueLine> _lines = new List<DialogueLine>();

        private float _revealed;
        private int _shownCharacters;
        private int _totalCharacters;
        private bool _showNextLineAtOnce;
        private float _skipTime; // how long the line has been up while skipping

        public DialogueController(DialogueRunner runner, IDialogueView view, IDialogueInput input,
            SpeakerRegistry speakers, DialogueViewConfig config, IDialoguePreferences preferences,
            IDialogueAudio audio)
        {
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _speakers = speakers ?? throw new ArgumentNullException(nameof(speakers));
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            _audio = audio ?? throw new ArgumentNullException(nameof(audio));

            _runner.OnDialogueStarted += HandleStarted;
            _runner.OnDialogueText += HandleText;
            _runner.OnChoicesPresented += HandleChoices;
            _runner.OnRewound += HandleRewound;
            _runner.OnDialogueEnded += HandleEnded;
            _view.AdvanceRequested += Advance;
            _view.ChoiceSelected += Choose;
        }

        /// <summary>
        /// Who is who. Set it before a dialogue starts to show that dialogue's speakers differently.
        /// </summary>
        public SpeakerRegistry Speakers
        {
            get => _speakers;
            set => _speakers = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Set while something covers the dialogue, such as a menu. Input is ignored; text keeps appearing.
        /// </summary>
        public bool InputBlocked { get; set; }

        /// <summary>
        /// Whether a line is still appearing.
        /// </summary>
        public bool IsTyping => _shownCharacters < _totalCharacters;

        /// <summary>
        /// Show the whole line if it is still appearing, then scroll to its end if it does not fit, then go on.
        /// Does not pick a choice.
        /// </summary>
        public void Advance()
        {
            if (!_runner.IsRunning || _view.IsOpening || InputBlocked)
                return;

            if (IsTyping)
                Reveal(_totalCharacters);
            else if (!_view.TryScrollToEnd())
                _runner.Continue();
        }

        public void Rewind()
        {
            if (InputBlocked || !_config.AllowRewind || !_runner.CanRewind)
                return;

            _showNextLineAtOnce = true; // it was read already
            _runner.Rewind();
            _showNextLineAtOnce = false;
        }

        public void Choose(int index)
        {
            DialogueNodeEntry node = _runner.CurrentNode;

            if (InputBlocked || node == null || !node.IsChoice || index < 0 || index >= node.Choices.Count)
                return;

            var answer = new DialogueLine(_runner.StepIndex, PlayerSpeaker, node.Choices[index].Text, true);

            _view.HideChoices();
            _view.ShowAnswer(answer);
            _runner.MakeChoice(index);
        }

        /// <summary>
        /// Call once per frame: reads the input and lets the line appear.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!_runner.IsRunning || _view.IsOpening)
                return;

            if (InputBlocked)
            {
                Type(deltaTime);
                return;
            }

            int choice = _input.ChoiceIndex;

            bool skipping = _config.AllowSkip && _input.Skip;

            if (!skipping)
                _skipTime = 0f;

            if (choice >= 0 && _runner.CurrentNode.IsChoice)
                Choose(choice);
            else if (skipping)
                Skip(deltaTime);
            else if (_input.Advance || _input.WheelAdvance && !_view.CanScrollText(true))
                Advance();
            else if (_input.Rewind && !_view.CanScrollText(false))
                Rewind();
            else
                Type(deltaTime);
        }

        public void Dispose()
        {
            _runner.OnDialogueStarted -= HandleStarted;
            _runner.OnDialogueText -= HandleText;
            _runner.OnChoicesPresented -= HandleChoices;
            _runner.OnRewound -= HandleRewound;
            _runner.OnDialogueEnded -= HandleEnded;
            _view.AdvanceRequested -= Advance;
            _view.ChoiceSelected -= Choose;
        }

        // Each line is shown whole for a moment. Choices wait for the player.
        private void Skip(float deltaTime)
        {
            if (_runner.CurrentNode.IsChoice)
                return;

            if (IsTyping)
                Reveal(_totalCharacters);

            _skipTime += deltaTime;

            if (_skipTime < _config.SkipSecondsPerLine)
                return;

            _skipTime = 0f;
            _showNextLineAtOnce = true;
            _runner.Continue();
            _showNextLineAtOnce = false;
        }

        // The speed is read each frame, so a change in the settings applies to the line on screen.
        private float TextSpeed => _preferences.TextSpeed ?? _config.DefaultTextSpeed;

        private bool IsInstant =>
            !_config.TypingEnabled || TextSpeed <= 0f || TextSpeed >= _config.InstantTextSpeed;

        private void Type(float deltaTime)
        {
            if (!IsTyping)
                return;

            if (IsInstant)
            {
                Reveal(_totalCharacters);
                return;
            }

            _revealed += TextSpeed * deltaTime;
            int count = Mathf.Min((int)_revealed, _totalCharacters);

            if (count == _shownCharacters)
                return;

            // One sound for every few characters, but never more than one per frame.
            int perSound = Mathf.Max(1, _config.CharactersPerSound);
            bool playSound = (count + perSound - 1) / perSound > (_shownCharacters + perSound - 1) / perSound;

            Reveal(count);

            if (playSound)
                _audio.PlayTypingSound(_config.TypingSound, _config.TypingSoundVolume);
        }

        private void Reveal(int count)
        {
            _shownCharacters = count;
            _view.SetVisibleCharacters(count);
        }

        private SpeakerDefinition PlayerSpeaker =>
            _speakers.Player ?? new SpeakerDefinition { Side = SpeakerSide.Right, IsPlayer = true };

        private void HandleStarted()
        {
            _lines.Clear();
            _view.SetRewindAvailable(_config.AllowRewind);
            _view.Show();
        }

        private void HandleText(string nodeId, string text)
        {
            var line = new DialogueLine(_runner.StepIndex, _speakers.Resolve(_runner.CurrentNode.Speaker), text);
            _lines.Add(line);

            _totalCharacters = _view.ShowLine(line);
            _shownCharacters = 0;
            _revealed = 0f;

            if (_showNextLineAtOnce || IsInstant)
                Reveal(_totalCharacters);
            else
                _view.SetVisibleCharacters(0);
        }

        private void HandleChoices(List<DialogueChoiceEntry> choices) =>
            _view.ShowChoices(PlayerSpeaker, choices.Select(choice => choice.Text).ToList());

        private void HandleRewound(DialogueNodeEntry node)
        {
            int step = _runner.StepIndex;
            _lines.RemoveAll(line => line.StepIndex >= step);

            _totalCharacters = 0;
            _shownCharacters = 0;

            _view.HideChoices();
            _view.RemoveFrom(step, _lines.Count > 0 ? _lines[_lines.Count - 1] : null);
        }

        private void HandleEnded()
        {
            _lines.Clear();
            _totalCharacters = 0;
            _shownCharacters = 0;

            _view.HideChoices();
            _view.Hide();
        }
    }
}
