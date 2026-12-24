using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Utilities.Extensions;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using UnityEngine.UIElements;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// A line of dialogue. Layout, top to bottom: ID, Enter | Exit, Text, OnStart | OnEnd.
    /// </summary>
    [DialogueNode(TYPE_ID, "Dialogue Node/Text Node")]
    public class TextNode : NodeBase
    {
        public const string TYPE_ID = NodeTypeIds.TEXT;

        private VisualElement _textSection;
        private TextField _textField;

        public override string TypeId => TYPE_ID;

        public string Text { get; set; } = "Dialogue text";

        // Title + Enter | Exit row + text section minimum (60) + OnStart | OnEnd row (60) + borders.
        protected override float MinHeight => 200f;

        protected override void BuildPorts()
        {
            AddFlowEnter();
            AddFlowExit();
        }

        protected override void BuildBody()
        {
            _textSection = new VisualElement();
            _textSection.AddToClassList("ds-node__text-section");

            _textField = DSElementUtilities.CreateTextArea(Text, onValueChange: callback => Text = callback.newValue);
            _textField.AddClasses("ds-node__textfield", "ds-node__quote-textfield");

            _textSection.Add(_textField);
            extensionContainer.Add(_textSection);

            AddEventSlotsRow();
        }

        public override NodeData ToData()
        {
            NodeData data = base.ToData();
            data.SetText(Text);
            return data;
        }

        public override void ApplyData(NodeData data)
        {
            base.ApplyData(data);
            Text = data.Text;
        }
    }
}
