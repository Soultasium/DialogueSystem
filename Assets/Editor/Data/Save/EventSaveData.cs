using System;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    [Serializable]
    public class EventSaveData
    {
        [field: SerializeField] public string ID { get; set; }
        [field: SerializeField] public string EventName { get; set; }
        [field: SerializeField] public string TargetNodeID { get; set; }

        public EventSaveData()
        {
            ID = Guid.NewGuid().ToString();
            EventName = "New Event";
            TargetNodeID = "";
        }

        public EventSaveData(string eventName)
        {
            ID = Guid.NewGuid().ToString();
            EventName = eventName;
            TargetNodeID = "";
        }
    }
}