using AnimaForge.Dialogues.Editor.Elements.Ports;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// An event that fires from another node's OnStart or OnEnd port. Layout: ID, then one Event input
    /// port on the right edge. The event is identified by the node's ID. It declares no Flow port, so it
    /// can never receive dialogue flow.
    /// </summary>
    public class EventNode : NodeBase
    {
        public const string TYPE_ID = "Event";

        public override string TypeId => TYPE_ID;

        // The node has no content: title + one port row.
        protected override Vector2 DefaultSize => new Vector2(220f, 70f);
        protected override float MinWidth => 160f;
        protected override float MinHeight => 64f;

        protected override void BuildPorts()
        {
            // Several nodes may fire the same event, so the port accepts many links. It is an input port that
            // is placed in the output container, which puts it on the right edge of the node.
            Port port = AddPort(PortIds.ATTACH, PortKind.Event, Direction.Input, Port.Capacity.Multi,
                Orientation.Horizontal, "Event");
            if (port == null)
                return;

            port.AddToClassList("ds-node__port-right");
            outputContainer.Add(port);
        }
    }
}
