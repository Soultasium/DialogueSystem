using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Simple dialogue runner that plays through an exported <see cref="DialogueGraphAsset"/>.
    /// <para>
    /// Text nodes show their text and continue to <c>Next</c>. Choice nodes present their choices; conditions are not
    /// evaluated here (that is up to a later system), so every choice is offered. Events attached to OnStart and
    /// OnEnd are announced through <see cref="OnDialogueEvent"/>.
    /// </para>
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private DialogueGraphAsset _dialogue;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private bool _autoStart = false;

        [Header("Debug")]
        [SerializeField] private bool _debugMode = false;

        private DialogueNodeEntry _currentNode;
        private DialogueGraphAsset _compiled;
        private readonly Dictionary<string, object> _variables = new Dictionary<string, object>();

        // Events
        public event Action<DialogueNodeEntry> OnNodeEntered;
        public event Action<DialogueNodeEntry> OnNodeExited;
        public event Action<string, string> OnDialogueText; // (nodeId, text)
        public event Action<List<DialogueChoiceEntry>> OnChoicesPresented;
        public event Action<DialogueEventBase> OnDialogueEvent;
        public event Action OnDialogueStarted;
        public event Action OnDialogueEnded;

        public DialogueGraphAsset Graph => _dialogue;
        public DialogueNodeEntry CurrentNode => _currentNode;
        public AudioSource AudioSource => _audioSource;
        public bool IsRunning { get; private set; }

        private void Awake()
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            if (_autoStart && _dialogue != null)
            {
                StartDialogue();
            }
        }

        /// <summary>
        /// Load a dialogue asset. Stops the dialogue that is running, if any.
        /// </summary>
        public void LoadDialogue(DialogueGraphAsset dialogue)
        {
            if (IsRunning)
                StopDialogue();

            _dialogue = dialogue;

            if (_debugMode && _dialogue != null)
            {
                Debug.Log($"Loaded dialogue: {_dialogue.GraphName} with {_dialogue.Nodes.Count} nodes");
            }
        }

        /// <summary>
        /// Compile a graph and load it. Stops the dialogue that is running, if any.
        /// </summary>
        public void LoadDialogue(DSDialogueGraphData graph, DialogueGraphCompiler compiler)
        {
            DialogueGraphAsset compiled = compiler.Compile(graph);
            LoadDialogue(compiled);

            DestroyCompiled();
            _compiled = compiled;
        }

        private void OnDestroy() => DestroyCompiled();

        private void DestroyCompiled()
        {
            if (_compiled != null)
                Destroy(_compiled);
        }

        /// <summary>
        /// Start the dialogue from the beginning
        /// </summary>
        public void StartDialogue()
        {
            if (_dialogue == null)
            {
                Debug.LogError("No dialogue loaded");
                return;
            }

            DialogueNodeEntry start = _dialogue.GetStartNode();

            if (start == null)
            {
                Debug.LogError("No starting node found");
                return;
            }

            IsRunning = true;
            OnDialogueStarted?.Invoke();

            EnterNode(start);
        }

        /// <summary>
        /// Start the dialogue from a specific node
        /// </summary>
        public void StartDialogueFromNode(string nodeId)
        {
            if (_dialogue == null)
            {
                Debug.LogError("No dialogue loaded");
                return;
            }

            DialogueNodeEntry node = _dialogue.GetNode(nodeId);
            if (node == null)
            {
                Debug.LogError($"Node not found: {nodeId}");
                return;
            }

            IsRunning = true;
            OnDialogueStarted?.Invoke();

            EnterNode(node);
        }

        /// <summary>
        /// Pick a choice of the current Choice node
        /// </summary>
        public void MakeChoice(int choiceIndex)
        {
            if (!IsRunning || _currentNode == null)
                return;

            if (choiceIndex < 0 || choiceIndex >= _currentNode.Choices.Count)
            {
                Debug.LogError($"Invalid choice index: {choiceIndex}");
                return;
            }

            DialogueChoiceEntry choice = _currentNode.Choices[choiceIndex];

            if (_debugMode)
            {
                Debug.Log($"Choice selected: {choice.Text}");
            }

            DialogueNodeEntry node = _currentNode;
            ExitNode(node);
            GoToNode(choice.Next);
        }

        /// <summary>
        /// Continue to the next node (for text nodes)
        /// </summary>
        public void Continue()
        {
            if (!IsRunning || _currentNode == null)
                return;

            DialogueNodeEntry node = _currentNode;
            ExitNode(node);
            GoToNode(node.GetNextId());
        }

        /// <summary>
        /// Stop the dialogue
        /// </summary>
        public void StopDialogue()
        {
            if (!IsRunning)
                return;

            if (_currentNode != null)
            {
                ExitNode(_currentNode);
            }

            IsRunning = false;
            _currentNode = null;
            OnDialogueEnded?.Invoke();
        }

        private void EnterNode(DialogueNodeEntry node)
        {
            _currentNode = node;

            if (_debugMode)
            {
                Debug.Log($"Entering node: {node.Id}");
            }

            OnNodeEntered?.Invoke(node);
            RaiseEvents(node.OnStart);
            PresentNode(node);
        }

        private void PresentNode(DialogueNodeEntry node)
        {
            if (node.IsChoice)
            {
                if (node.Choices.Count > 0)
                {
                    OnChoicesPresented?.Invoke(node.Choices);
                }
                else
                {
                    // Nothing to pick from: use the fallback.
                    DialogueNodeEntry current = node;
                    ExitNode(current);
                    GoToNode(current.Fallback);
                }

                return;
            }

            OnDialogueText?.Invoke(node.Id, node.Text);
        }

        private void ExitNode(DialogueNodeEntry node)
        {
            if (_debugMode)
            {
                Debug.Log($"Exiting node: {node.Id}");
            }

            RaiseEvents(node.OnEnd);
            OnNodeExited?.Invoke(node);
        }

        private void GoToNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                // End of dialogue
                IsRunning = false;
                _currentNode = null;
                OnDialogueEnded?.Invoke();
                return;
            }

            DialogueNodeEntry node = _dialogue.GetNode(nodeId);
            if (node == null)
            {
                Debug.LogError($"Node not found: {nodeId}");
                IsRunning = false;
                _currentNode = null;
                OnDialogueEnded?.Invoke();
                return;
            }

            EnterNode(node);
        }

        private void RaiseEvents(List<string> eventIds)
        {
            if (eventIds == null || eventIds.Count == 0)
                return;

            foreach (string eventId in eventIds)
            {
                DialogueEventBase dialogueEvent = _dialogue.GetEvent(eventId);

                if (dialogueEvent == null)
                {
                    Debug.LogWarning($"Event not found in dialogue '{_dialogue.GraphName}': {eventId}");
                    continue;
                }

                if (_debugMode)
                {
                    Debug.Log($"Dialogue event: {eventId}");
                }

                OnDialogueEvent?.Invoke(dialogueEvent);
            }
        }

        /// <summary>
        /// Get a variable value
        /// </summary>
        public T GetVariable<T>(string name, T defaultValue = default)
        {
            if (_variables.TryGetValue(name, out var value))
            {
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
            return defaultValue;
        }

        /// <summary>
        /// Set a variable
        /// </summary>
        public void SetVariable(string name, object value)
        {
            _variables[name] = value;
        }
    }
}
