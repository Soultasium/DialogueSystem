using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Runtime.Data;
using AnimaForge.Dialogues.Runtime.Samples;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Samples
{
    /// <summary>
    /// Sample of a user-made dialogue node. It also serves as a manual test for the node extension system.
    /// <para>
    /// How to add your own node:
    /// 1. Create a class that derives from <see cref="NodeBase"/> (any folder inside an Editor assembly).
    /// 2. Tag it with <c>[DialogueNode("MyType", "Menu/Path")]</c>. The type id is saved with every node and is
    ///    the prefix of generated IDs (<c>MyType_a3f9c2</c>). The menu path is the place in the search window.
    /// 3. Override <see cref="BuildPorts"/> and declare ports with the helpers: <c>AddFlowEnter()</c>,
    ///    <c>AddFlowExit()</c>, or <c>AddAttachmentPort(...)</c>. A node that declares Flow Enter/Exit ports
    ///    connects to Text and Choice nodes automatically. A node without a Flow port, like Event and
    ///    Condition nodes, can never receive flow.
    /// 4. Optional: override <see cref="BuildBody"/> for content, <see cref="NodeBase.ToData"/> and
    ///    <see cref="NodeBase.ApplyData"/> to save it, <see cref="NodeBase.CanConnect"/> to refuse some partners
    ///    (see below), and <c>DefaultSize</c>, <c>MinWidth</c> and <c>MinHeight</c> to change the size.
    /// 5. Optional colour: add a USS rule <c>.ds-node--mytype #title { background-color: ...; }</c> in a style
    ///    sheet loaded by the editor. Without it the node uses the neutral default colour.
    /// 6. If the game needs the node's data, implement <c>IDialogueNodeCompiler</c> in a runtime assembly, as
    ///    <see cref="ExampleNodeCompiler"/> does, and pass it to the <c>DialogueGraphCompiler</c>.
    /// Port ids must be unique inside one node. Recompile, and the node appears in the search window.
    /// </para>
    /// </summary>
    [DialogueNode(TYPE_ID, "Custom/Example Node")]
    public class ExampleCustomNode : NodeBase
    {
        public const string TYPE_ID = ExampleNodeCompiler.NODE_TYPE_ID;

        private TextField _noteField;

        /// <summary>
        /// Free text of the node, saved with the graph.
        /// </summary>
        public string Note { get; set; } = string.Empty;

        // Title + Enter | Exit row + one text field.
        protected override Vector2 DefaultSize => new Vector2(260f, 120f);
        protected override float MinWidth => 200f;
        protected override float MinHeight => 100f;

        protected override void BuildPorts()
        {
            // Flow ports: this is all that is needed to plug in between Text and Choice nodes.
            AddFlowEnter();
            AddFlowExit();
        }

        protected override void BuildBody()
        {
            _noteField = new TextField("Note") { value = Note };
            _noteField.RegisterValueChangedCallback(evt =>
            {
                Note = evt.newValue;
                NotifyModified();
            });

            extensionContainer.Add(_noteField);
        }

        /// <summary>
        /// Example of a connection rule. This sample accepts everything the base rules allow. To restrict it,
        /// return false for the partners you do not want, for example only accept flow coming from a TextNode:
        /// <code>
        /// if (mine.Id == PortIds.ENTER) return other.node is TextNode;
        /// return true;
        /// </code>
        /// Both ends are asked, so the other node can refuse too.
        /// </summary>
        public override bool CanConnect(DSPortInfo mine, Port other) => true;

        public override NodeData ToData()
        {
            NodeData data = base.ToData();
            data.SetText(Note);
            return data;
        }

        public override void ApplyData(NodeData data)
        {
            base.ApplyData(data);
            Note = data.Text;
        }
    }
}
