using AnimaForge.Dialogues.Runtime.Data;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AnimaForge.Dialogues.Runtime.Samples
{
    /// <summary>
    /// Plays a graph into the Console: Space continues, keys 1-9 pick a choice.
    /// Temporary, until <c>DialogueBootstrap</c> and the views replace it.
    /// </summary>
    [RequireComponent(typeof(DialogueRunner))]
    public class DialogueConsoleSample : MonoBehaviour
    {
        [SerializeField] private DSDialogueGraphData _graph;
        [SerializeField] private SpeakerDatabase _speakerDatabase;

        private DialogueRunner _runner;
        private SpeakerRegistry _speakers;

        private void Awake()
        {
            _runner = GetComponent<DialogueRunner>();
            _speakers = new SpeakerRegistry(_speakerDatabase);
            _runner.OnDialogueText += LogText;
            _runner.OnChoicesPresented += LogChoices;
            _runner.OnDialogueEvent += LogEvent;
            _runner.OnDialogueEnded += LogEnd;
        }

        private void Start()
        {
            if (_graph == null)
            {
                Debug.LogError("Assign a dialogue graph to play.", this);
                return;
            }

            var compiler = new DialogueGraphCompiler(new IDialogueNodeCompiler[] { new ExampleNodeCompiler() });
            _runner.LoadDialogue(_graph, compiler);
            _runner.StartDialogue();
        }

        private void OnDestroy()
        {
            _runner.OnDialogueText -= LogText;
            _runner.OnChoicesPresented -= LogChoices;
            _runner.OnDialogueEvent -= LogEvent;
            _runner.OnDialogueEnded -= LogEnd;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || !_runner.IsRunning)
                return;

            if (_runner.CurrentNode.IsChoice)
            {
                for (int i = 0; i < Mathf.Min(_runner.CurrentNode.Choices.Count, 9); i++)
                {
                    if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    {
                        _runner.MakeChoice(i);
                        return;
                    }
                }
            }
            else if (keyboard.spaceKey.wasPressedThisFrame)
            {
                _runner.Continue();
            }
        }

        private void LogText(string nodeId, string text)
        {
            string speaker = _speakers.Resolve(_runner.CurrentNode.Speaker).DisplayName;
            Debug.Log($"[Dialogue] {nodeId} {speaker}: {text}");
        }

        private static void LogChoices(List<DialogueChoiceEntry> choices)
        {
            for (int i = 0; i < choices.Count; i++)
                Debug.Log($"[Dialogue]   {i + 1}. {choices[i].Text}");
        }

        private static void LogEvent(DialogueEventBase dialogueEvent) => Debug.Log($"[Dialogue] event: {dialogueEvent.Id}");

        private static void LogEnd() => Debug.Log("[Dialogue] end");
    }
}
