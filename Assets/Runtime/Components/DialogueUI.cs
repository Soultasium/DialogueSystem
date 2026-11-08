using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.Runtime.UI
{
    /// <summary>
    /// Simple dialogue UI that displays text and choices.
    /// Can be customized or replaced with your own implementation.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DialogueRunner _dialogueRunner;
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _dialogueText;
        [SerializeField] private Transform _choicesContainer;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _choiceButtonPrefab;

        [Header("Settings")]
        [SerializeField] private bool _autoHideOnEnd = true;
        [SerializeField] private float _typewriterSpeed = 0.05f;
        [SerializeField] private bool _useTypewriter = false;

        private List<Button> _choiceButtons = new List<Button>();
        private bool _isTyping = false;
        private string _fullText;
        private Coroutine _typewriterCoroutine;

        private void Awake()
        {
            if (_dialogueRunner == null)
            {
                _dialogueRunner = GetComponent<DialogueRunner>();
            }

            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }

            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }
        }

        private void OnEnable()
        {
            if (_dialogueRunner != null)
            {
                _dialogueRunner.OnDialogueStarted += OnDialogueStarted;
                _dialogueRunner.OnDialogueEnded += OnDialogueEnded;
                _dialogueRunner.OnDialogueText += OnDialogueText;
                _dialogueRunner.OnChoicesPresented += OnChoicesPresented;
            }
        }

        private void OnDisable()
        {
            if (_dialogueRunner != null)
            {
                _dialogueRunner.OnDialogueStarted -= OnDialogueStarted;
                _dialogueRunner.OnDialogueEnded -= OnDialogueEnded;
                _dialogueRunner.OnDialogueText -= OnDialogueText;
                _dialogueRunner.OnChoicesPresented -= OnChoicesPresented;
            }
        }

        private void OnDialogueStarted()
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }
        }

        private void OnDialogueEnded()
        {
            if (_autoHideOnEnd && _dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }

            ClearChoices();
        }

        private void OnDialogueText(string nodeId, string text)
        {
            if (_nameText != null)
            {
                _nameText.text = nodeId;
            }

            if (_dialogueText != null)
            {
                if (_useTypewriter)
                {
                    StartTypewriter(text);
                }
                else
                {
                    _dialogueText.text = text;
                }
            }

            // Text nodes continue with a button; choice nodes present their choices instead
            var currentNode = _dialogueRunner.CurrentNode;
            if (_continueButton != null && currentNode != null)
            {
                _continueButton.gameObject.SetActive(!currentNode.IsChoice);
            }
        }

        private void OnChoicesPresented(List<DialogueChoiceEntry> choices)
        {
            ClearChoices();

            if (_continueButton != null)
            {
                _continueButton.gameObject.SetActive(false);
            }

            if (_choicesContainer == null || _choiceButtonPrefab == null)
            {
                Debug.LogWarning("DialogueUI: Choices container or prefab not set");
                return;
            }

            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                int choiceIndex = i; // Capture for closure

                var button = Instantiate(_choiceButtonPrefab, _choicesContainer);
                button.gameObject.SetActive(true);

                var buttonText = button.GetComponentInChildren<Text>();
                if (buttonText != null)
                {
                    buttonText.text = choice.Text;
                }

                button.onClick.AddListener(() => OnChoiceClicked(choiceIndex));
                _choiceButtons.Add(button);
            }
        }

        private void OnContinueClicked()
        {
            if (_isTyping)
            {
                // Skip typewriter effect
                FinishTypewriter();
            }
            else
            {
                _dialogueRunner?.Continue();
            }
        }

        private void OnChoiceClicked(int choiceIndex)
        {
            ClearChoices();
            _dialogueRunner?.MakeChoice(choiceIndex);
        }

        private void ClearChoices()
        {
            foreach (var button in _choiceButtons)
            {
                if (button != null)
                {
                    Destroy(button.gameObject);
                }
            }
            _choiceButtons.Clear();
        }

        #region Typewriter Effect

        private void StartTypewriter(string text)
        {
            _fullText = text;
            
            if (_typewriterCoroutine != null)
            {
                StopCoroutine(_typewriterCoroutine);
            }

            _typewriterCoroutine = StartCoroutine(TypewriterCoroutine());
        }

        private System.Collections.IEnumerator TypewriterCoroutine()
        {
            _isTyping = true;
            _dialogueText.text = "";

            foreach (char c in _fullText)
            {
                _dialogueText.text += c;
                yield return new WaitForSeconds(_typewriterSpeed);
            }

            _isTyping = false;
            _typewriterCoroutine = null;
        }

        private void FinishTypewriter()
        {
            if (_typewriterCoroutine != null)
            {
                StopCoroutine(_typewriterCoroutine);
                _typewriterCoroutine = null;
            }

            _dialogueText.text = _fullText;
            _isTyping = false;
        }

        #endregion

        /// <summary>
        /// Show the dialogue panel
        /// </summary>
        public void Show()
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }
        }

        /// <summary>
        /// Hide the dialogue panel
        /// </summary>
        public void Hide()
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }
    }
}
