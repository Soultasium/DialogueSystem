using System.Collections.Generic;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;
using DSGraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class EventNodeTests
    {
        private DSGraphView _graphView;

        [SetUp]
        public void SetUp()
        {
            _graphView = new DSGraphView(null);
        }

        private T AddNode<T>() where T : NodeBase, new()
        {
            T node = new T();
            node.Initialize(_graphView, Vector2.zero);
            _graphView.RegisterNode(node, node.TypeId);
            node.Draw();
            _graphView.AddElement(node);
            return node;
        }

        // Mirrors what the graph view does when the user drops a new link: the graphViewChanged callback runs
        // before the edge is added.
        private Edge Connect(Port output, Port input)
        {
            Assert.IsTrue(PortCompatibility.AreCompatible(output, input), "The connection was refused.");

            Edge edge = output.ConnectTo(input);
            _graphView.graphViewChanged(new GraphViewChange { edgesToCreate = new List<Edge> { edge } });
            _graphView.AddElement(edge);
            _graphView.RefreshBridges();
            return edge;
        }

        [Test]
        public void EventNode_HasLeftAndRightEventPorts()
        {
            EventNode evt = AddNode<EventNode>();

            Port left = evt.GetPort(EventNode.LEFT_PORT_ID);
            Port right = evt.GetPort(EventNode.RIGHT_PORT_ID);

            Assert.IsNotNull(left);
            Assert.IsNotNull(right);
            Assert.AreEqual(Direction.Input, left.direction);
            Assert.AreEqual(Direction.Input, right.direction);
            Assert.AreEqual(PortKind.Event, ((DSPortInfo)left.userData).Kind);
            Assert.AreEqual(PortKind.Event, ((DSPortInfo)right.userData).Kind);
        }

        [Test]
        public void EventNode_EitherSide_AcceptsAnEventSlot()
        {
            TextNode text = AddNode<TextNode>();
            EventNode evt = AddNode<EventNode>();

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_START), evt.GetPort(EventNode.LEFT_PORT_ID)));
            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_START), evt.GetPort(EventNode.RIGHT_PORT_ID)));
        }

        [Test]
        public void EventNode_BothSides_StayEnabledAndAcceptLinks()
        {
            TextNode text = AddNode<TextNode>();
            EventNode evt = AddNode<EventNode>();
            Port left = evt.GetPort(EventNode.LEFT_PORT_ID);
            Port right = evt.GetPort(EventNode.RIGHT_PORT_ID);

            Connect(text.GetPort(PortIds.ON_START), left);

            Assert.IsTrue(left.enabledSelf);
            Assert.IsTrue(right.enabledSelf);
            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_END), right));
        }

        [Test]
        public void EventNode_ConnectingTheOppositeSide_RemovesTheOtherSidesLinks()
        {
            TextNode text = AddNode<TextNode>();
            EventNode evt = AddNode<EventNode>();
            Port left = evt.GetPort(EventNode.LEFT_PORT_ID);
            Port right = evt.GetPort(EventNode.RIGHT_PORT_ID);

            Edge onLeft1 = Connect(text.GetPort(PortIds.ON_START), left);
            Edge onLeft2 = Connect(text.GetPort(PortIds.ON_END), left);
            Assert.AreEqual(2, left.connections.Count());

            Edge onRight = Connect(text.GetPort(PortIds.ON_START), right);

            Assert.IsFalse(left.connected, "Links on the opposite side should have been removed.");
            Assert.IsNull(onLeft1.parent);
            Assert.IsNull(onLeft2.parent);
            Assert.IsTrue(right.connected);
            Assert.IsNotNull(onRight.parent);
        }

        [Test]
        public void EventNode_ConnectingTheSameSide_KeepsExistingLinks()
        {
            TextNode text = AddNode<TextNode>();
            EventNode evt = AddNode<EventNode>();
            Port left = evt.GetPort(EventNode.LEFT_PORT_ID);

            Edge first = Connect(text.GetPort(PortIds.ON_START), left);
            Connect(text.GetPort(PortIds.ON_END), left);

            Assert.AreEqual(2, left.connections.Count());
            Assert.IsNotNull(first.parent);
        }

        [Test]
        public void EventNode_SameSide_StillAcceptsSeveralLinks()
        {
            TextNode text = AddNode<TextNode>();
            EventNode evt = AddNode<EventNode>();
            Port right = evt.GetPort(EventNode.RIGHT_PORT_ID);

            Connect(text.GetPort(PortIds.ON_START), right);

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_END), right));
        }

        [Test]
        public void EventNode_Ports_HaveNoLabel()
        {
            EventNode evt = AddNode<EventNode>();

            Assert.IsTrue(string.IsNullOrEmpty(evt.GetPort(EventNode.LEFT_PORT_ID).portName));
            Assert.IsTrue(string.IsNullOrEmpty(evt.GetPort(EventNode.RIGHT_PORT_ID).portName));
        }
    }
}
