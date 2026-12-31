using System;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// The one object game code talks to. Give it its parts, call <see cref="Tick"/> every frame and
    /// <see cref="Dispose"/> at the end.
    /// </summary>
    public class DialogueSystem : IDisposable
    {
        private readonly DialogueRunner _runner;
        private readonly DialogueController _controller;

        public DialogueSystem(IDialogueView view, IDialogueInput input, SpeakerRegistry speakers,
            DialogueViewConfig config, IDialoguePreferences preferences, IDialogueAudio audio,
            DialogueGraphCompiler compiler = null)
        {
            _runner = new DialogueRunner(compiler);
            _controller = new DialogueController(_runner, view, input, speakers, config, preferences, audio);
        }

        public event Action Started
        {
            add => _runner.OnDialogueStarted += value;
            remove => _runner.OnDialogueStarted -= value;
        }

        public event Action Ended
        {
            add => _runner.OnDialogueEnded += value;
            remove => _runner.OnDialogueEnded -= value;
        }

        /// <summary>An event node was reached.</summary>
        public event Action<DialogueEventBase> EventRaised
        {
            add => _runner.OnDialogueEvent += value;
            remove => _runner.OnDialogueEvent -= value;
        }

        /// <summary>Rewinding took back an event that is marked "Undo on rewind".</summary>
        public event Action<DialogueEventBase> EventReverted
        {
            add => _runner.OnDialogueEventReverted += value;
            remove => _runner.OnDialogueEventReverted -= value;
        }

        public bool IsPlaying => _runner.IsRunning;

        /// <summary>
        /// Set while a menu of the game covers the dialogue, see <see cref="DialogueController.InputBlocked"/>.
        /// </summary>
        public bool InputBlocked
        {
            get => _controller.InputBlocked;
            set => _controller.InputBlocked = value;
        }

        public void Play(DSDialogueGraphData graph)
        {
            _runner.LoadDialogue(graph);
            _runner.StartDialogue();
        }

        public void Play(DialogueGraphAsset dialogue)
        {
            _runner.LoadDialogue(dialogue);
            _runner.StartDialogue();
        }

        public void Stop() => _runner.StopDialogue();

        public T GetVariable<T>(string name, T defaultValue = default) => _runner.GetVariable(name, defaultValue);

        public void SetVariable(string name, object value) => _runner.SetVariable(name, value);

        public void Tick(float deltaTime) => _controller.Tick(deltaTime);

        public void Dispose()
        {
            _runner.Dispose(); // first, so the view still hears the dialogue end
            _controller.Dispose();
        }
    }
}
