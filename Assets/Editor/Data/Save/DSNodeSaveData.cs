using System;
using System.Collections.Generic;
using Soulpace.Dialogues.Data;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Data.Save
{
    [Serializable]
    public class DSNodeSaveData
    {
        [field: SerializeField] public string ID { get; set; }
        [field: SerializeField] public string Name { get; set; }
        [field: SerializeField] public string Text { get; set; }
        [field: SerializeField] public List<DSChoiceSaveData> Choices { get; set; }
        [field: SerializeField] public List<DSEventSaveData> Events { get; set; }
        [field: SerializeField] public string GroupID { get; set; }
        [field: SerializeField] public DSDialogueType DialogueType { get; set; }
        [field: SerializeField] public Vector2 Position { get; set; }
        [field: SerializeField] public bool IsTextExpanded { get; set; } = true;
        [field: SerializeField] public Vector2 CustomSize { get; set; } = Vector2.zero;

        public DSNodeSaveData()
        {
            Choices = new List<DSChoiceSaveData>();
            Events = new List<DSEventSaveData>();
            IsTextExpanded = true;
            CustomSize = Vector2.zero;
        }
    }
}