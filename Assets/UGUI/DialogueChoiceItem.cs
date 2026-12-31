using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// One clickable choice.
    /// </summary>
    public class DialogueChoiceItem : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;

        [Tooltip("{0} is the number of the choice, {1} its text.")]
        [SerializeField] private string _format = "{0}. {1}";

        public string Label => _label.text;

        public virtual void Bind(int index, string text, Action<int> onSelected)
        {
            _label.text = string.Format(_format, index + 1, text);

            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onSelected(index));
        }

        public void Click() => _button.onClick.Invoke();
    }
}
