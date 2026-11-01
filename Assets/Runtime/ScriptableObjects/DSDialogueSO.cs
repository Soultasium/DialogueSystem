using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.ScriptableObjects
{
    using Data;
    
    public class DSDialogueSO : ScriptableObject
    {
        [field: SerializeField] public string DialogueName { get; set; }
        [field: SerializeField, TextArea()] public string Text { get; set; }
        [field: SerializeField] public List<DSDialogueChoiceData> Choices { get; set; }
        [field: SerializeField] public NodeType NodeType { get; set; }
        [field: SerializeField] public bool IsStartingDialogue { get; set; }

        
        public void Initialize(string dialogueName, string text, List<DSDialogueChoiceData> choices, 
            NodeType nodeType, bool isStartingDialogue)
        {
            DialogueName = dialogueName;
            Text = text;
            Choices = choices;
            NodeType = nodeType;
            IsStartingDialogue = isStartingDialogue;
        }
    }
}
