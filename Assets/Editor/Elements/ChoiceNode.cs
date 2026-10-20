using Soulpace.Dialogues.Data;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Elements
{
    public class ChoiceNode : NodeBase
    {
        public override void Initialize(string nodeName, GraphView graphView, Vector2 position)
        {
            base.Initialize(nodeName, graphView, position);

            NodeType = NodeType.ChoiceNode; 
            Text = "Choice Node";
            
            style.width = 200f;
            style.height = 150f;
        }

        public override void Draw()
        {
            base.Draw();
        }
    }
}