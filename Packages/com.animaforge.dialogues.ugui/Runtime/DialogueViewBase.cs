using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// What every uGUI dialogue view shares: showing and hiding, choices and clicks. Derive from it to make a
    /// new presentation style.
    /// <para>
    /// The component stays active; only <c>Root</c> is shown and hidden. Clicks on any graphic below this object
    /// advance the dialogue. The scene needs an EventSystem.
    /// </para>
    /// </summary>
    public abstract class DialogueViewBase : MonoBehaviour, IDialogueView, IPointerClickHandler
    {
        [Tooltip("Shown while a dialogue runs. A child of this object.")]
        [SerializeField] private GameObject _root;

        [SerializeField] private DialogueChoiceList _choiceList;

        [Tooltip("Optional opening and closing animation.")]
        [SerializeField] private DialogueTransition _transition;

        public event Action AdvanceRequested;
        public event Action<int> ChoiceSelected;

        protected DialogueChoiceList ChoiceList => _choiceList;

        protected virtual void Awake()
        {
            if (_root != null)
                _root.SetActive(false);
        }

        public bool IsOpening => _transition != null && _transition.IsOpening;

        public virtual void Show()
        {
            bool alreadyOpen = _root.activeSelf && (_transition == null || !_transition.IsClosing);
            _root.SetActive(true);

            if (_transition != null && !alreadyOpen)
                _transition.Open();
        }

        public virtual void Hide()
        {
            // The scene may be unloading, with the children already destroyed.
            if (_root == null || !_root.activeSelf)
                return;

            if (_transition != null && _transition.isActiveAndEnabled)
                _transition.Close(Deactivate);
            else
                Deactivate();
        }

        private void Deactivate()
        {
            if (_root != null)
                _root.SetActive(false);
        }

        public abstract int ShowLine(DialogueLine line);

        public abstract void SetVisibleCharacters(int count);

        public virtual void ShowChoices(SpeakerDefinition speaker, IReadOnlyList<string> choices) =>
            _choiceList.Show(choices, SelectChoice);

        public virtual void HideChoices()
        {
            if (_choiceList != null)
                _choiceList.Clear();
        }

        public virtual void ShowAnswer(DialogueLine answer)
        {
        }

        public abstract void RemoveFrom(int stepIndex, DialogueLine remaining);

        public virtual bool CanScrollText(bool down) => false;

        public virtual void SetRewindAvailable(bool available)
        {
        }

        public virtual bool TryScrollToEnd() => false;

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                RequestAdvance();
        }

        protected void RequestAdvance() => AdvanceRequested?.Invoke();

        protected void SelectChoice(int index) => ChoiceSelected?.Invoke(index);
    }
}
