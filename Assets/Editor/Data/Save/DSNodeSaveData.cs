using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    [Serializable]
    public class DSNodeSaveData
    {
        [field: SerializeField] public string ID { get; set; }
        [field: SerializeField] public string Name { get; set; }
        [field: SerializeField] public string Text { get; set; }
        [field: SerializeField] public List<ChoiceSaveData> Choices { get; set; }
        [field: SerializeField] public List<EventSaveData> Events { get; set; }
        [field: SerializeField] public string GroupID { get; set; }
        [field: SerializeField] public NodeType NodeType { get; set; }
        [field: SerializeField] public Vector2 Position { get; set; }
        [field: SerializeField] public bool IsTextExpanded { get; set; } = true;
        [field: SerializeField] public Vector2 CustomSize { get; set; } = Vector2.zero;

        public DSNodeSaveData()
        {
            Choices = new List<ChoiceSaveData>();
            Events = new List<EventSaveData>();
            IsTextExpanded = true;
            CustomSize = Vector2.zero;
        }
    }
}