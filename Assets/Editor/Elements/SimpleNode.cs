using Soulpace.Dialogues.Data;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Utilities.Extensions;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Elements
{
    public class SimpleNode : NodeBase
    {
        public override void Initialize(string nodeName, GraphView graphView, Vector2 position)
        {
            base.Initialize(nodeName, graphView, position);

            NodeType = NodeType.SingleChoice;

            ChoiceSaveData choiceSata = new ChoiceSaveData()
            {
                Text = "Next Dialogue"
            };

            Choices.Add(choiceSata);
        }

        public override void Draw()
        {
            base.Draw();

            // OUTPUT CONTAINER

            foreach (var choice in Choices)
            {
                Port choicePort = this.CreatePort(choice.Text);

                choicePort.userData = choice;
                
                outputContainer.Add(choicePort);
            }
            
            RefreshExpandedState();
        }
    }
}
