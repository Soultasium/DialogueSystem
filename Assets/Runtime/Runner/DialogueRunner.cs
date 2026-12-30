using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Plays one dialogue and remembers the way taken, so it can be rewound. Knows nothing about views or input.
    /// <para>
    /// Text nodes wait for <see cref="Continue"/>, choice nodes for <see cref="MakeChoice"/>. Conditions are not
    /// evaluated here, so every choice is offered. Events attached to OnStart and OnEnd are announced through
    /// <see cref="OnDialogueEvent"/>. Rewinding announces those marked "Undo on rewind" through
    /// <see cref="OnDialogueEventReverted"/>; the others stay done and are not announced again.
    /// </para>
    /// </summary>
    public class DialogueRunner : IDisposable
    {
        // One visit of a node, with what is needed to take it back.
        private sealed class Step
        {
            public DialogueNodeEntry Node;
            public bool WaitsForInput;
            public readonly List<DialogueEventBase> StartEvents = new List<DialogueEventBase>();
            public readonly List<DialogueEventBase> EndEvents = new List<DialogueEventBase>();

            // Variables as they were when the node was left, before its OnEnd events.
            public Dictionary<string, object> Variables;
        }

        private readonly DialogueGraphCompiler _compiler;
        private readonly List<Step> _history = new List<Step>();
        private readonly Dictionary<string, object> _variables = new Dictionary<string, object>();

        // Events without UndoOnRewind that were rewound over, per node and slot: they happened, so they are skipped once.
        private readonly Dictionary<(string node, bool isStart, string id), int> _stillDone =
            new Dictionary<(string, bool, string), int>();

        // Variables written while a permanent event was handled. Rewinding leaves them alone.
        private readonly HashSet<string> _permanentVariables = new HashSet<string>();

        private bool _isRaisingPermanentEvent;
        private DialogueGraphAsset _dialogue;
        private DialogueGraphAsset _compiled;
        private bool _isRewinding;

        public event Action<DialogueNodeEntry> OnNodeEntered;
        public event Action<DialogueNodeEntry> OnNodeExited;
        public event Action<string, string> OnDialogueText; // (nodeId, text)
        public event Action<List<DialogueChoiceEntry>> OnChoicesPresented;
        public event Action<DialogueEventBase> OnDialogueEvent;

        /// <summary>
        /// Rewinding took this event back: undo whatever <see cref="OnDialogueEvent"/> did for it.
        /// Events are reverted in the reverse of the order they fired in.
        /// </summary>
        public event Action<DialogueEventBase> OnDialogueEventReverted;

        /// <summary>
        /// The dialogue went back to this node. It is raised before the node's text or choices are presented
        /// again; its events do not fire a second time.
        /// </summary>
        public event Action<DialogueNodeEntry> OnRewound;

        public event Action OnDialogueStarted;
        public event Action OnDialogueEnded;

        /// <param name="compiler">Used to load graph data. Pass your own to support custom nodes.</param>
        public DialogueRunner(DialogueGraphCompiler compiler = null)
        {
            _compiler = compiler ?? new DialogueGraphCompiler();
        }

        public DialogueGraphAsset Graph => _dialogue;
        public DialogueNodeEntry CurrentNode => Current?.Node;
        public bool IsRunning => _history.Count > 0;

        /// <summary>
        /// Position of the current node on the way taken: 0 for the first one, -1 when nothing runs.
        /// Rewinding lowers it, so a view can drop everything it added after that position.
        /// </summary>
        public int StepIndex => _history.Count - 1;

        public bool CanRewind => PreviousStopIndex() >= 0;

        private Step Current => _history.Count > 0 ? _history[_history.Count - 1] : null;

        /// <summary>
        /// Load a compiled dialogue. Stops the dialogue that is running, if any.
        /// </summary>
        public void LoadDialogue(DialogueGraphAsset dialogue)
        {
            StopDialogue();
            _dialogue = dialogue;

            if (_compiled != dialogue)
                DestroyCompiled();
        }

        /// <summary>
        /// Compile a graph and load it. Stops the dialogue that is running, if any.
        /// </summary>
        public void LoadDialogue(DSDialogueGraphData graph)
        {
            DialogueGraphAsset compiled = _compiler.Compile(graph);
            LoadDialogue(compiled);
            _compiled = compiled;
        }

        /// <summary>
        /// Start the dialogue from the beginning.
        /// </summary>
        public void StartDialogue()
        {
            if (_dialogue == null)
            {
                Debug.LogError("No dialogue loaded");
                return;
            }

            Start(_dialogue.GetStartNode(), "No starting node found");
        }

        public void StartDialogueFromNode(string nodeId)
        {
            if (_dialogue == null)
            {
                Debug.LogError("No dialogue loaded");
                return;
            }

            Start(_dialogue.GetNode(nodeId), $"Node not found: {nodeId}");
        }

        /// <summary>
        /// Continue past the current text node.
        /// </summary>
        public void Continue()
        {
            if (_isRewinding || !IsRunning || CurrentNode.IsChoice)
                return;

            Leave(Current, CurrentNode.GetNextId());
        }

        /// <summary>
        /// Pick a choice of the current choice node.
        /// </summary>
        public void MakeChoice(int choiceIndex)
        {
            if (_isRewinding || !IsRunning || !CurrentNode.IsChoice)
                return;

            if (choiceIndex < 0 || choiceIndex >= CurrentNode.Choices.Count)
            {
                Debug.LogError($"Invalid choice index: {choiceIndex}");
                return;
            }

            Leave(Current, CurrentNode.Choices[choiceIndex].Next);
        }

        /// <summary>
        /// Go back to the previous line or choice list, reverting the events and variable changes made since.
        /// Returns false on the first one. A dialogue that ended cannot be rewound.
        /// </summary>
        public bool Rewind()
        {
            int target = PreviousStopIndex();

            if (_isRewinding || target < 0)
                return false;

            _isRewinding = true;

            try
            {
                // The current node was entered but not left.
                Revert(Current, true);
                _history.RemoveAt(_history.Count - 1);

                // Nodes passed through on the way were entered and left.
                while (_history.Count - 1 > target)
                {
                    Revert(Current, false);
                    Revert(Current, true);
                    _history.RemoveAt(_history.Count - 1);
                }

                // The target was left, and is now waiting again.
                Revert(Current, false);
                Current.EndEvents.Clear();

                // Last, so handlers of reverted events cannot leave a different state behind.
                RestoreVariables(Current.Variables);
            }
            finally
            {
                _isRewinding = false;
            }

            Step step = Current;
            OnRewound?.Invoke(step.Node);

            if (Current == step)
                Present(step);

            return true;
        }

        public void StopDialogue()
        {
            Step step = Current;

            if (step == null)
                return;

            ExitNode(step);

            // An OnEnd handler may have stopped the dialogue already.
            if (Current == step)
                End();
        }

        public T GetVariable<T>(string name, T defaultValue = default)
        {
            if (!_variables.TryGetValue(name, out object value))
                return defaultValue;

            if (value is T typedValue)
                return typedValue;

            try
            {
                return (T)Convert.ChangeType(value, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }

        /// <summary>
        /// Set a variable. Rewinding restores earlier values; objects held by a variable are not copied.
        /// </summary>
        public void SetVariable(string name, object value)
        {
            _variables[name] = value;

            if (_isRaisingPermanentEvent)
                _permanentVariables.Add(name);
        }

        /// <summary>
        /// Stops the dialogue and frees what the runner compiled.
        /// </summary>
        public void Dispose()
        {
            StopDialogue();
            DestroyCompiled();
            _dialogue = null;
        }

        private void Start(DialogueNodeEntry node, string errorIfMissing)
        {
            if (node == null)
            {
                Debug.LogError(errorIfMissing);
                return;
            }

            Forget();
            OnDialogueStarted?.Invoke();
            Enter(node);
        }

        // Handlers may stop or restart the dialogue while a node is entered or left, so both check that the
        // step is still the current one before going on.
        private void Enter(DialogueNodeEntry node)
        {
            var step = new Step
            {
                Node = node,
                WaitsForInput = !node.IsChoice || node.Choices.Count > 0
            };
            _history.Add(step);

            OnNodeEntered?.Invoke(node);
            Raise(step, true);

            if (Current != step)
                return;

            if (step.WaitsForInput)
                Present(step);
            else
                Leave(step, node.Fallback); // Nothing to pick from.
        }

        private void Present(Step step)
        {
            if (step.Node.IsChoice)
                OnChoicesPresented?.Invoke(step.Node.Choices);
            else
                OnDialogueText?.Invoke(step.Node.Id, step.Node.Text);
        }

        private void Leave(Step step, string nextNodeId)
        {
            ExitNode(step);

            if (Current != step)
                return;

            DialogueNodeEntry next = _dialogue.GetNode(nextNodeId);

            if (next != null)
            {
                Enter(next);
                return;
            }

            if (!string.IsNullOrEmpty(nextNodeId))
                Debug.LogError($"Node not found: {nextNodeId}");

            End();
        }

        private void ExitNode(Step step)
        {
            step.Variables = new Dictionary<string, object>(_variables);
            Raise(step, false);
            OnNodeExited?.Invoke(step.Node);
        }

        private void End()
        {
            Forget();
            OnDialogueEnded?.Invoke();
        }

        private void Forget()
        {
            _history.Clear();
            _stillDone.Clear();
            _permanentVariables.Clear();
        }

        private void Raise(Step step, bool isStart)
        {
            List<string> eventIds = isStart ? step.Node.OnStart : step.Node.OnEnd;
            List<DialogueEventBase> raised = isStart ? step.StartEvents : step.EndEvents;

            if (eventIds == null)
                return;

            foreach (string eventId in eventIds)
            {
                DialogueEventBase dialogueEvent = _dialogue.GetEvent(eventId);

                if (dialogueEvent == null)
                {
                    Debug.LogWarning($"Event not found in dialogue '{_dialogue.GraphName}': {eventId}");
                    continue;
                }

                raised.Add(dialogueEvent);

                var key = (step.Node.Id, isStart, eventId);

                if (!dialogueEvent.UndoOnRewind && _stillDone.TryGetValue(key, out int count) && count > 0)
                {
                    _stillDone[key] = count - 1;
                    continue;
                }

                bool wasPermanent = _isRaisingPermanentEvent;
                _isRaisingPermanentEvent = !dialogueEvent.UndoOnRewind;

                try
                {
                    OnDialogueEvent?.Invoke(dialogueEvent);
                }
                finally
                {
                    _isRaisingPermanentEvent = wasPermanent;
                }
            }
        }

        private void Revert(Step step, bool isStart)
        {
            List<DialogueEventBase> raised = isStart ? step.StartEvents : step.EndEvents;

            for (int i = raised.Count - 1; i >= 0; i--)
            {
                if (raised[i].UndoOnRewind)
                {
                    OnDialogueEventReverted?.Invoke(raised[i]);
                    continue;
                }

                var key = (step.Node.Id, isStart, raised[i].Id);
                _stillDone.TryGetValue(key, out int count);
                _stillDone[key] = count + 1;
            }
        }

        private void RestoreVariables(Dictionary<string, object> snapshot)
        {
            var kept = new Dictionary<string, object>();

            foreach (string name in _permanentVariables)
            {
                if (_variables.TryGetValue(name, out object value))
                    kept[name] = value;
            }

            _variables.Clear();

            foreach (KeyValuePair<string, object> variable in snapshot)
                _variables[variable.Key] = variable.Value;

            foreach (KeyValuePair<string, object> variable in kept)
                _variables[variable.Key] = variable.Value;
        }

        // The last step before the current one where the player was asked for something.
        private int PreviousStopIndex()
        {
            for (int i = _history.Count - 2; i >= 0; i--)
            {
                if (_history[i].WaitsForInput)
                    return i;
            }

            return -1;
        }

        private void DestroyCompiled()
        {
            if (_compiled == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(_compiled);
            else
                Object.DestroyImmediate(_compiled);

            _compiled = null;
        }
    }
}
