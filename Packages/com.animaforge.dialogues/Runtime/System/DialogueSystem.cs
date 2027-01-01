using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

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
        private readonly SpeakerRegistry _speakers;
        private readonly ModDialogueLibrary _mods;

        public DialogueSystem(IDialogueView view, IDialogueInput input, SpeakerRegistry speakers,
            DialogueViewConfig config, IDialoguePreferences preferences, IDialogueAudio audio,
            DialogueGraphCompiler compiler = null, ModDialogueLibrary mods = null)
        {
            _speakers = speakers;
            _mods = mods;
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

        /// <summary>
        /// Play a graph, or the mod that replaces it.
        /// </summary>
        public void Play(DSDialogueGraphData graph)
        {
            if (graph != null && TryGetMod(graph.GraphName, out ModDialogue mod))
            {
                ReportOverride(mod, graph.Nodes.Where(n => n.TypeId == NodeTypeIds.EVENT).Select(n => n.Id));
                Play(mod);
                return;
            }

            _runner.LoadDialogue(graph);
            Start(_speakers);
        }

        /// <summary>
        /// Play an exported dialogue, or the mod that replaces it.
        /// </summary>
        public void Play(DialogueGraphAsset dialogue)
        {
            if (dialogue != null && TryGetMod(dialogue.GraphName, out ModDialogue mod))
            {
                ReportOverride(mod, dialogue.Events.Select(e => e.Id));
                Play(mod);
                return;
            }

            _runner.LoadDialogue(dialogue);
            Start(_speakers);
        }

        /// <summary>
        /// Play a dialogue that a mod adds. Returns false when no mod has one of this name.
        /// </summary>
        public bool PlayMod(string name)
        {
            if (!TryGetMod(name, out ModDialogue mod))
            {
                Debug.LogWarning($"No mod has a dialogue named '{name}'.");
                return false;
            }

            Play(mod);
            return true;
        }

        public void Stop() => _runner.StopDialogue();

        public T GetVariable<T>(string name, T defaultValue = default) => _runner.GetVariable(name, defaultValue);

        public void SetVariable(string name, object value) => _runner.SetVariable(name, value);

        public void Tick(float deltaTime) => _controller.Tick(deltaTime);

        private void Play(ModDialogue mod)
        {
            _runner.LoadDialogue(mod.Graph);
            Start(_speakers.With(mod.Speakers));
        }

        // Set after loading, so a dialogue that was still running ended with its own speakers.
        private void Start(SpeakerRegistry speakers)
        {
            _controller.Speakers = speakers;
            _runner.StartDialogue();
        }

        private bool TryGetMod(string name, out ModDialogue mod)
        {
            mod = null;
            return _mods != null && _mods.TryGet(name, out mod);
        }

        // A game may wait for an event, so say which ones the replacement no longer raises.
        private static void ReportOverride(ModDialogue mod, IEnumerable<string> originalEvents)
        {
            Debug.Log($"[Dialogue mods] '{mod.Name}' is replaced by {mod.Source}.");

            List<string> missing = originalEvents
                .Except(mod.Graph.Nodes.Where(n => n.TypeId == NodeTypeIds.EVENT).Select(n => n.Id))
                .ToList();

            if (missing.Count > 0)
                Debug.LogWarning($"[Dialogue mods] {mod.Source} leaves out events of the original '{mod.Name}': " +
                                 string.Join(", ", missing));
        }

        public void Dispose()
        {
            _runner.Dispose(); // first, so the view still hears the dialogue end
            _controller.Dispose();
        }
    }
}
