using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// An event that fires from another node's OnStart or OnEnd port. Layout: ID, then one Event input
    /// port on the left edge and one on the right edge, both without a label. Both sides can be linked, but a
    /// node uses one side at a time: attaching a link to one side removes the links on the opposite side.
    /// The event is identified by the node's ID.
    /// It declares no Flow port, so it can never receive dialogue flow.
    /// </summary>
    [DialogueNode(TYPE_ID, "Dialogue Node/Event Node")]
    public class EventNode : NodeBase
    {
        public const string TYPE_ID = NodeTypeIds.EVENT;

        /// <summary>Port on the right edge. Keeps the id of the original single port, so saved graphs still load.</summary>
        public const string RIGHT_PORT_ID = PortIds.ATTACH;

        /// <summary>Port on the left edge.</summary>
        public const string LEFT_PORT_ID = "attachLeft";

        private Port _leftPort;
        private Port _rightPort;
        private Toggle _undoToggle;

        /// <summary>
        /// Whether rewinding reverts the event, see <see cref="DialogueEventBase.UndoOnRewind"/>.
        /// </summary>
        public bool RepreatOnRewind { get; set; }

        public override string TypeId => TYPE_ID;

        // Title + one port row + the "Undo on rewind" toggle.
        protected override Vector2 DefaultSize => new Vector2(220f, 96f);
        protected override float MinWidth => 160f;
        protected override float MinHeight => 90f;

        // The content has a fixed size, so the height is fixed. A derived event with more content returns true.
        protected override bool IsVerticallyResizable => false;

        protected override void BuildPorts()
        {
            // Several nodes may fire the same event, so each port accepts many links.
            _leftPort = AddAttachmentPort(PortKind.Event, Direction.Input, Orientation.Horizontal,
                LEFT_PORT_ID, string.Empty, Port.Capacity.Multi);
            _leftPort?.AddToClassList("ds-node__port-left");

            // Also an input port (it receives the event), but placed in the output container, which puts it on
            // the right edge of the node.
            _rightPort = AddPort(RIGHT_PORT_ID, PortKind.Event, Direction.Input, Port.Capacity.Multi,
                Orientation.Horizontal, string.Empty);
            if (_rightPort != null)
            {
                _rightPort.AddToClassList("ds-node__port-right");
                outputContainer.Add(_rightPort);
            }
        }

        protected override void BuildBody()
        {
            _undoToggle = new Toggle("repeat on rewind") { value = RepreatOnRewind };
            _undoToggle.AddToClassList("ds-node__undo-toggle");
            _undoToggle.tooltip = string.Join(System.Environment.NewLine,
                "Handles interaction of events with rewinding dialogues:",
                "True: When player rewinds dialogue, and play it again,",
                "event will fire again. Useful to e.g. switch the background again.",
                "What happens when the player scrolls back past this event.");
            _undoToggle.labelElement.tooltip = _undoToggle.tooltip;
            _undoToggle.RegisterValueChangedCallback(evt =>
            {
                RepreatOnRewind = evt.newValue;
                NotifyModified();
            });

            extensionContainer.Add(_undoToggle);
        }

        public override NodeData ToData()
        {
            NodeData data = base.ToData();
            data.SetUndoOnRewind(RepreatOnRewind);
            return data;
        }

        public override void ApplyData(NodeData data)
        {
            base.ApplyData(data);
            RepreatOnRewind = data.IsUndoneOnRewind;
            _undoToggle?.SetValueWithoutNotify(RepreatOnRewind);
        }

        public override IEnumerable<Edge> GetConflictingEdges(Edge newEdge)
        {
            Port attached = newEdge.input?.node == this ? newEdge.input : null;
            if (attached == null)
                return Enumerable.Empty<Edge>();

            Port opposite = attached == _leftPort ? _rightPort : _leftPort;

            // Links on the other side are replaced by the new one.
            return opposite == null ? Enumerable.Empty<Edge>() : opposite.connections.ToList();
        }
    }
}
