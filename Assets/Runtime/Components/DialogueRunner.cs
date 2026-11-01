using System;
using System.Collections;
using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Simple dialogue runner that plays through dialogue graphs
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private TextAsset _dialogueJson;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private bool _autoStart = false;

        [Header("Debug")]
        [SerializeField] private bool _debugMode = false;

        private DialogueGraphRuntime _graph;
        private DialogueNodeRuntime _currentNode;
        private DialogueEventExecutor _eventExecutor;
        private DialogueEventContext _eventContext;

        // Events
        public event Action<DialogueNodeRuntime> OnNodeEntered;
        public event Action<DialogueNodeRuntime> OnNodeExited;
        public event Action<string, string> OnDialogueText; // (nodeName, text)
        public event Action<List<DialogueChoiceRuntime>> OnChoicesPresented;
        public event Action OnDialogueStarted;
        public event Action OnDialogueEnded;

        public DialogueGraphRuntime Graph => _graph;
        public DialogueNodeRuntime CurrentNode => _currentNode;
        public bool IsRunning { get; private set; }

        private void Awake()
        {
            InitializeEventExecutor();
        }

        private void Start()
        {
            if (_dialogueJson != null)
            {
                LoadDialogue(_dialogueJson.text);
            }

            if (_autoStart && _graph != null)
            {
                StartDialogue();
            }
        }

        private void InitializeEventExecutor()
        {
            _eventContext = new DialogueEventContext
            {
                Runner = this,
                DialogueTarget = gameObject,
                AudioSource = _audioSource ?? GetComponent<AudioSource>()
            };

            _eventExecutor = new DialogueEventExecutor(_eventContext);
        }

        /// <summary>
        /// Load a dialogue from JSON string
        /// </summary>
        public void LoadDialogue(string json)
        {
            try
            {
                _graph = JsonUtility.FromJson<DialogueGraphRuntime>(json);
                _graph.Initialize();

                if (_debugMode)
                {
                    Debug.Log($"Loaded dialogue: {_graph.GraphName} with {_graph.Nodes.Count} nodes");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load dialogue: {ex.Message}");
            }
        }

        /// <summary>
        /// Load a dialogue from a TextAsset
        /// </summary>
        public void LoadDialogue(TextAsset jsonAsset)
        {
            if (jsonAsset != null)
            {
                LoadDialogue(jsonAsset.text);
            }
        }

        /// <summary>
        /// Start the dialogue from the beginning
        /// </summary>
        public void StartDialogue()
        {
            if (_graph == null)
            {
                Debug.LogError("No dialogue loaded");
                return;
            }

            _currentNode = _graph.GetStartingNode();
            
            if (_currentNode == null)
            {
                Debug.LogError("No starting node found");
                return;
            }

            IsRunning = true;
            OnDialogueStarted?.Invoke();
            
            EnterNode(_currentNode);
        }

        /// <summary>
        /// Start the dialogue from a specific node
        /// </summary>
        public void StartDialogueFromNode(string nodeId)
        {
            if (_graph == null)
            {
                Debug.LogError("No dialogue loaded");
                return;
            }

            var node = _graph.GetNode(nodeId);
            if (node == null)
            {
                Debug.LogError($"Node not found: {nodeId}");
                return;
            }

            _currentNode = node;
            IsRunning = true;
            OnDialogueStarted?.Invoke();
            
            EnterNode(_currentNode);
        }

        /// <summary>
        /// Make a choice (for multiple choice nodes)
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

            var choice = _currentNode.Choices[choiceIndex];
            
            if (_debugMode)
            {
                Debug.Log($"Choice selected: {choice.Text}");
            }

            ExitNode(_currentNode);
            GoToNode(choice.NextNodeId);
        }

        /// <summary>
        /// Continue to the next node (for single choice nodes)
        /// </summary>
        public void Continue()
        {
            if (!IsRunning || _currentNode == null)
                return;

            ExitNode(_currentNode);
            
            string nextNodeId = _currentNode.GetNextNodeId();
            GoToNode(nextNodeId);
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

        private void EnterNode(DialogueNodeRuntime node)
        {
            _currentNode = node;
            
            if (_debugMode)
            {
                Debug.Log($"Entering node: {node.Name}");
            }

            OnNodeEntered?.Invoke(node);

            // Execute OnStart events
            if (node.OnStartEvents.Count > 0)
            {
                var events = ConvertEvents(node.OnStartEvents);
                StartCoroutine(ExecuteEventsAndPresentNode(events, node));
            }
            else
            {
                PresentNode(node);
            }
        }

        private IEnumerator ExecuteEventsAndPresentNode(List<DialogueEvent> events, DialogueNodeRuntime node)
        {
            yield return _eventExecutor.ExecuteEventsCoroutine(events);
            PresentNode(node);
        }

        private void PresentNode(DialogueNodeRuntime node)
        {
            OnDialogueText?.Invoke(node.Name, node.Text);

            if (node.IsMultipleChoice && node.Choices.Count > 0)
            {
                OnChoicesPresented?.Invoke(node.Choices);
            }
        }

        private void ExitNode(DialogueNodeRuntime node)
        {
            if (_debugMode)
            {
                Debug.Log($"Exiting node: {node.Name}");
            }

            // Execute OnEnd events
            if (node.OnEndEvents.Count > 0)
            {
                var events = ConvertEvents(node.OnEndEvents);
                _eventExecutor.ExecuteEvents(events);
            }

            OnNodeExited?.Invoke(node);
        }

        private void GoToNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                // End of dialogue
                IsRunning = false;
                OnDialogueEnded?.Invoke();
                return;
            }

            var node = _graph.GetNode(nodeId);
            if (node == null)
            {
                Debug.LogError($"Node not found: {nodeId}");
                IsRunning = false;
                OnDialogueEnded?.Invoke();
                return;
            }

            EnterNode(node);
        }

        private List<DialogueEvent> ConvertEvents(List<DialogueEventRuntime> runtimeEvents)
        {
            var events = new List<DialogueEvent>();
            foreach (var evt in runtimeEvents)
            {
                events.Add(evt.ToDialogueEvent());
            }
            return events;
        }

        /// <summary>
        /// Get a variable value from the event context
        /// </summary>
        public T GetVariable<T>(string name, T defaultValue = default)
        {
            if (_eventContext.Variables.TryGetValue(name, out var value))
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
        /// Set a variable in the event context
        /// </summary>
        public void SetVariable(string name, object value)
        {
            _eventContext.Variables[name] = value;
        }

        /// <summary>
        /// Register a custom event handler
        /// </summary>
        public void RegisterEventHandler(IDialogueEventHandler handler)
        {
            _eventExecutor.RegisterHandler(handler);
        }
    }
}
