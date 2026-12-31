using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI.Samples
{
    /// <summary>
    /// Test button that starts a dialogue and writes to the Console when it ends.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class DialogueTestButton : MonoBehaviour
    {
        [SerializeField] private DialogueBootstrap _bootstrap;
        [SerializeField] private DSDialogueGraphData _graph;

        private DialogueSystem _dialogues;

        // In Start: the bootstrap creates the system in its Awake.
        private void Start()
        {
            _dialogues = _bootstrap.Dialogues;

            if (_dialogues == null)
                return;

            _dialogues.Ended += OnDialogueEnded;
            GetComponent<Button>().onClick.AddListener(StartDialogue);
        }

        private void OnDestroy()
        {
            if (_dialogues != null)
                _dialogues.Ended -= OnDialogueEnded;
        }

        private void StartDialogue()
        {
            // A clicked button stays selected, and Space or Enter would press it again once it is back.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            gameObject.SetActive(false);
            _dialogues.Play(_graph);
        }

        private void OnDialogueEnded()
        {
            Debug.Log($"[Dialogue] '{_graph.GraphName}' ended.");

            // Also raised while the scene unloads, when the button may be gone.
            if (this != null)
                gameObject.SetActive(true);
        }
    }
}
