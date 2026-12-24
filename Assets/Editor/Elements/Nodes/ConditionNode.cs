using AnimaForge.Dialogues.Editor.Elements.Ports;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// A condition that decides whether a choice can be displayed. Layout: ID, then one Condition output
    /// port that attaches to a choice's Condition port. This system does not evaluate conditions. It declares
    /// no Flow port, so it can never receive dialogue flow.
    /// </summary>
    [DialogueNode(TYPE_ID, "Dialogue Node/Condition Node")]
    public class ConditionNode : NodeBase
    {
        public const string TYPE_ID = NodeTypeIds.CONDITION;

        public override string TypeId => TYPE_ID;

        // The node has no content: title + one port row. A derived node with content overrides these.
        protected override Vector2 DefaultSize => new Vector2(220f, 70f);
        protected override float MinWidth => 160f;
        protected override float MinHeight => 64f;

        // Nothing below the port row, so the height is fixed. A derived condition that adds content returns true.
        protected override bool IsVerticallyResizable => false;

        protected override void BuildPorts()
        {
            // One condition can be reused by several choices.
            AddAttachmentPort(PortKind.Condition, Direction.Output, Orientation.Horizontal,
                PortIds.ATTACH, "Condition", Port.Capacity.Multi);
        }
    }
}
