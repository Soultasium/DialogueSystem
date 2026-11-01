using AnimaForge.Dialogues.Data;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Utilities.Extensions;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Elements
{
    public class DefaultChoiceNode : NodeBase
    {
        public override void Initialize(GraphView graphView, Vector2 position)
        {
            base.Initialize(graphView, position);

            NodeType = NodeType.Default;

            ChoiceSaveData choiceData = new ChoiceSaveData()
            {
                Text = "New Choice"
            };

            Choices.Add(choiceData);
        }

        public override void Draw()
        {
            base.Draw();

            // MAIN CONTAINER
            
            Button addChoiceButton = DSElementUtilities.CreateButton("Add Choice", () =>
            {
                ChoiceSaveData choiceData = new ChoiceSaveData()
                {
                    Text = "New Choice"
                };

                Choices.Add(choiceData);
                
                Port choicePort = CreateChoicePort(choiceData);

                outputContainer.Add(choicePort);
            });
            
            addChoiceButton.AddToClassList("ds-node__button");
            
            mainContainer.Insert(1, addChoiceButton);

            // OUTPUT CONTAINER
            
            foreach (var choice in Choices)
            {
                Port choicePort = CreateChoicePort(choice);

                outputContainer.Add(choicePort);
            }

            RefreshExpandedState();
        }

        #region Elements Creation

        private Port CreateChoicePort(object userData)
        {
            Port choicePort = this.CreatePort();

            choicePort.userData = userData;
            
            ChoiceSaveData choiceData = (ChoiceSaveData)userData;
            
            Button deleteChoiceButton = DSElementUtilities.CreateButton("X", () =>
            {
                if (Choices.Count == 1)
                    return;

                if (choicePort.connected)
                {
                    GraphView.DeleteElements(choicePort.connections);
                }

                Choices.Remove(choiceData);
                GraphView.RemoveElement(choicePort);
            });
            
            deleteChoiceButton.AddToClassList("ds-node__button");

            TextField choiceTextField = DSElementUtilities.CreateTextField(choiceData.Text, onValueChange: callback =>
            {
                choiceData.Text = callback.newValue;
            });

            choiceTextField.AddClasses(
                "ds-node__textfield",
                "ds-node__choice-textfield",
                "ds-node__textfield__hidden");
                
            choicePort.Add(choiceTextField);
            choicePort.Add(deleteChoiceButton);
            
            return choicePort;
        }

        #endregion
    }
}
