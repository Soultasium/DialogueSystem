using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class DialogueControllerTests
    {
        private DialogueGraphAsset _dialogue;
        private DialogueViewConfig _config;
        private DialogueRunner _runner;
        private DialogueController _controller;
        private FakeView _view;
        private FakeInput _input;
        private FakePreferences _preferences;
        private FakeAudio _audio;

        [SetUp]
        public void SetUp()
        {
            // "Hello" -> choice "Yes"/"No" -> "Fine"
            _dialogue = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            _dialogue.Nodes.Add(new DialogueNodeEntry
                { Id = "A", Type = NodeTypeIds.TEXT, Speaker = "Mira", Text = "Hello", Next = "C" });

            var choice = new DialogueNodeEntry { Id = "C", Type = NodeTypeIds.CHOICE };
            choice.Choices.Add(new DialogueChoiceEntry { Text = "Yes", Next = "B" });
            choice.Choices.Add(new DialogueChoiceEntry { Text = "No", Next = "B" });
            _dialogue.Nodes.Add(choice);

            _dialogue.Nodes.Add(new DialogueNodeEntry { Id = "B", Type = NodeTypeIds.TEXT, Text = "Fine" });

            _config = ScriptableObject.CreateInstance<DialogueViewConfig>();
            _config.DefaultTextSpeed = 10f;
            _config.InstantTextSpeed = 100f;
            _config.CharactersPerSound = 2;

            _view = new FakeView();
            _input = new FakeInput();
            _preferences = new FakePreferences();
            _audio = new FakeAudio();

            _runner = new DialogueRunner();
            _controller = new DialogueController(_runner, _view, _input, new SpeakerRegistry(), _config,
                _preferences, _audio);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _runner.Dispose();
            Object.DestroyImmediate(_dialogue);
            Object.DestroyImmediate(_config);
        }

        private void Play()
        {
            _runner.LoadDialogue(_dialogue);
            _runner.StartDialogue();
        }

        [Test]
        public void Line_AppearsAtTheConfiguredSpeed_WithSounds()
        {
            Play();
            Assert.AreEqual("Mira", _view.Line.Speaker.DisplayName);
            Assert.AreEqual(0, _view.Visible);

            _controller.Tick(0.25f);
            Assert.AreEqual(2, _view.Visible);
            Assert.AreEqual(1, _audio.Played);

            _controller.Tick(1f);
            Assert.AreEqual(5, _view.Visible);
            Assert.IsFalse(_controller.IsTyping);
        }

        [Test]
        public void Click_FirstShowsTheWholeLine_ThenGoesOn()
        {
            Play();

            _view.Click();
            Assert.AreEqual(5, _view.Visible);
            Assert.AreEqual("A", _runner.CurrentNode.Id);

            _view.Click();
            CollectionAssert.AreEqual(new[] { "Yes", "No" }, _view.Choices);
            Assert.IsTrue(_view.ChoiceSpeaker.IsPlayer, "A choice is the player's turn.");

            _view.Click();
            Assert.AreEqual("C", _runner.CurrentNode.Id, "Choices are not skipped by clicking.");
        }

        [TestCase(100f, true)]
        [TestCase(99f, false)]
        public void PlayerSpeed_OverridesTheConfig_AndTheTopIsInstant(float speed, bool instant)
        {
            _preferences.TextSpeed = speed;

            Play();

            Assert.AreEqual(instant, _view.Visible == 5);
        }

        [Test]
        public void TypingDisabled_ShowsLinesAtOnce_WhateverThePlayerSet()
        {
            _config.TypingEnabled = false;
            _preferences.TextSpeed = 1f;

            Play();

            Assert.AreEqual(5, _view.Visible);
        }

        [Test]
        public void Key_PicksAChoice_AndShowsTheAnswerOnTheRight()
        {
            Play();
            _view.Click();
            _view.Click();

            _input.ChoiceIndex = 1;
            _controller.Tick(0f);

            Assert.AreEqual("No", _view.Answer.Text);
            Assert.AreEqual(SpeakerSide.Right, _view.Answer.Speaker.Side);
            Assert.AreEqual("Fine", _view.Line.Text);
            Assert.IsNull(_view.Choices);
        }

        [Test]
        public void Rewind_ToAChoice_KeepsTheLineSaidBefore_ThenShowsThatLineAtOnce()
        {
            Play();
            _view.Click();
            _view.Click();
            _view.Select(0);
            _input.Rewind = true;

            _controller.Tick(0f);
            Assert.AreEqual(1, _view.RemovedFrom);
            Assert.AreEqual("Hello", _view.Remaining.Text);
            Assert.IsNotNull(_view.Choices);

            _controller.Tick(0f);
            Assert.AreEqual(0, _view.RemovedFrom);
            Assert.IsNull(_view.Remaining);
            Assert.AreEqual(5, _view.Visible);
            Assert.IsNull(_view.Choices);
        }

        [Test]
        public void Rewind_TurnedOffInTheConfig_DoesNothing()
        {
            _config.AllowRewind = false;
            Play();
            _view.Click();
            _view.Click();

            _input.Rewind = true;
            _controller.Tick(0f);

            Assert.AreEqual("C", _runner.CurrentNode.Id);
        }

        [Test]
        public void Wheel_DoesNothingWhileTheTextCanStillScroll()
        {
            Play();
            _view.Scrollable = true;
            _input.WheelAdvance = true;

            _controller.Tick(0f);
            Assert.AreEqual(0, _view.Visible);

            _view.Scrollable = false;
            _controller.Tick(0f);
            Assert.AreEqual(5, _view.Visible);
        }

        [Test]
        public void NothingTypesOrAdvances_WhileTheViewIsOpening()
        {
            _view.IsOpening = true;
            Play();

            _controller.Tick(1f);
            _view.Click();
            Assert.AreEqual(0, _view.Visible);
            Assert.AreEqual("A", _runner.CurrentNode.Id);

            _view.IsOpening = false;
            _controller.Tick(1f);
            Assert.AreEqual(5, _view.Visible);
        }

        [Test]
        public void Advance_ShowsHiddenTextBeforeGoingOn()
        {
            Play();
            _view.Click();
            _view.HasHiddenText = true;

            _view.Click();
            Assert.AreEqual("A", _runner.CurrentNode.Id);
            Assert.IsFalse(_view.HasHiddenText);

            _view.Click();
            Assert.AreEqual("C", _runner.CurrentNode.Id);
        }

        [Test]
        public void Key_AdvancesEvenWithThePointerOverScrollableText()
        {
            Play();
            _view.Scrollable = true;
            _input.Advance = true;

            _controller.Tick(0f);

            Assert.AreEqual(5, _view.Visible);
        }

        [Test]
        public void Skip_ShowsEachLineBriefly_AndStopsAtChoices()
        {
            _config.SkipSecondsPerLine = 0.1f;
            Play();
            _input.Skip = true;

            _controller.Tick(0.05f);
            Assert.AreEqual(5, _view.Visible);
            Assert.AreEqual("A", _runner.CurrentNode.Id);

            _controller.Tick(0.05f);
            Assert.AreEqual("C", _runner.CurrentNode.Id);

            _controller.Tick(1f);
            Assert.AreEqual("C", _runner.CurrentNode.Id, "A choice is the player's to make.");

            _view.Select(0);
            Assert.AreEqual("B", _runner.CurrentNode.Id);
            _controller.Tick(0.1f);
            Assert.IsFalse(_runner.IsRunning, "Skipping goes on after the choice.");
        }

        [Test]
        public void Skip_TurnedOffInTheConfig_DoesNothing()
        {
            _config.AllowSkip = false;
            Play();
            _input.Skip = true;

            _controller.Tick(0.2f);
            _controller.Tick(10f);

            Assert.AreEqual("A", _runner.CurrentNode.Id);
        }

        [Test]
        public void InputBlocked_IgnoresInput_ButTextKeepsAppearing()
        {
            Play();
            _controller.InputBlocked = true;
            _input.Advance = true;
            _view.Click();

            _controller.Tick(0.25f);
            Assert.AreEqual(2, _view.Visible);

            _preferences.TextSpeed = 100f;
            _controller.Tick(0.01f);
            Assert.AreEqual(5, _view.Visible, "A new speed applies to the line on screen.");

            _controller.Tick(0.01f);
            Assert.AreEqual("A", _runner.CurrentNode.Id);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Start_TellsTheViewWhetherRewindIsAvailable(bool allowed)
        {
            _config.AllowRewind = allowed;

            Play();

            Assert.AreEqual(allowed, _view.RewindAvailable);
        }

        [Test]
        public void End_HidesTheView()
        {
            Play();
            _view.Click();
            _view.Click();
            _view.Select(0);
            _view.Click();
            Assert.IsTrue(_view.Shown);

            _view.Click();
            Assert.IsFalse(_view.Shown);
        }

        #region Fakes

        internal class FakeView : IDialogueView
        {
            public event Action AdvanceRequested;
            public event Action<int> ChoiceSelected;

            public bool Shown;
            public bool IsOpening { get; set; }
            public bool Scrollable;
            public int Visible;
            public int RemovedFrom = -1;
            public DialogueLine Line;
            public DialogueLine Answer;
            public DialogueLine Remaining;
            public IReadOnlyList<string> Choices;

            public void Click() => AdvanceRequested?.Invoke();
            public void Select(int index) => ChoiceSelected?.Invoke(index);

            public void Show() => Shown = true;
            public void Hide() => Shown = false;

            public int ShowLine(DialogueLine line)
            {
                Line = line;
                return line.Text.Length;
            }

            public void SetVisibleCharacters(int count) => Visible = count;
            public SpeakerDefinition ChoiceSpeaker;

            public void ShowChoices(SpeakerDefinition speaker, IReadOnlyList<string> choices)
            {
                ChoiceSpeaker = speaker;
                Choices = choices;
            }

            public void HideChoices() => Choices = null;
            public void ShowAnswer(DialogueLine answer) => Answer = answer;

            public void RemoveFrom(int stepIndex, DialogueLine remaining)
            {
                RemovedFrom = stepIndex;
                Remaining = remaining;
            }

            public bool CanScrollText(bool down) => Scrollable;

            public bool? RewindAvailable;
            public void SetRewindAvailable(bool available) => RewindAvailable = available;

            public bool HasHiddenText;

            public bool TryScrollToEnd()
            {
                bool scrolled = HasHiddenText;
                HasHiddenText = false;
                return scrolled;
            }
        }

        internal class FakeInput : IDialogueInput
        {
            public bool Advance { get; set; }
            public bool Skip { get; set; }
            public bool WheelAdvance { get; set; }
            public bool Rewind { get; set; }
            public int ChoiceIndex { get; set; } = -1;
        }

        internal class FakePreferences : IDialoguePreferences
        {
            public float? TextSpeed { get; set; }
            public void Save() { }
        }

        internal class FakeAudio : IDialogueAudio
        {
            public int Played;
            public void PlayTypingSound(AudioClip clip, float volume) => Played++;
        }

        #endregion
    }
}
