using AnimaForge.Dialogues.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Elements
{
    public class EventNode : NodeBase
    {
        public override void Initialize(GraphView graphView, Vector2 position)
        {
            base.Initialize(graphView, position);

            NodeType = NodeType.Default;
        }
    }
}