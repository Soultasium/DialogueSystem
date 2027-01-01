using System;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Elements
{
    public class DSGroup : Group
    {
        public string ID { get; set; }

        public DSGroup(string groupTitle, Vector2 position)
        {
            ID = Guid.NewGuid().ToString();
            
            title = groupTitle;
            
            SetPosition(new Rect(position, Vector2.zero));
        }
    }
}
