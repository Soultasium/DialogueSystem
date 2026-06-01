using System;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Data.Save
{
    [Serializable]
    public class DSEventSaveData
    {
        [field: SerializeField] public string ID { get; set; }
        [field: SerializeField] public string EventName { get; set; }
        [field: SerializeField] public string TargetNodeID { get; set; }

        public DSEventSaveData()
        {
            ID = Guid.NewGuid().ToString();
            EventName = "New Event";
            TargetNodeID = "";
        }

        public DSEventSaveData(string eventName)
        {
            ID = Guid.NewGuid().ToString();
            EventName = eventName;
            TargetNodeID = "";
        }
    }
}