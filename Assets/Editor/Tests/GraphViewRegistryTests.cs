using System.Linq;
using AnimaForge.Dialogues.Editor.Elements;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;
using DSGraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class GraphViewRegistryTests
    {
        private DSGraphView _graphView;

        [SetUp]
        public void SetUp()
        {
            _graphView = new DSGraphView(null);
        }

        private NodeBase AddNode(string typeId = TextNode.TYPE_ID, string desiredId = null)
        {
            NodeBase node = _graphView.CreateNode(typeId, Vector2.zero, shouldDraw: true, desiredId: desiredId);
            _graphView.AddElement(node);
            return node;
        }

        private void DeleteSelection()
        {
            _graphView.deleteSelection("Delete", DSGraphView.AskUser.DontAskUser);
        }

        [Test]
        public void CreateNode_GeneratesRegisteredIdContainingType()
        {
            NodeBase text = AddNode();
            NodeBase other = AddNode();

            StringAssert.StartsWith("Text_", text.ID);
            StringAssert.StartsWith("Text_", other.ID);
            Assert.AreNotEqual(text.ID, other.ID);
            Assert.IsTrue(_graphView.TryGetNode(text.ID, out NodeBase found));
            Assert.AreSame(text, found);
            Assert.AreEqual(2, _graphView.RegisteredNodeCount);
        }

        [Test]
        public void CreateNode_WithTakenDesiredId_AddsNumericSuffix()
        {
            NodeBase first = AddNode(desiredId: "Greeting");
            NodeBase second = AddNode(desiredId: "Greeting");
            NodeBase third = AddNode(desiredId: "Greeting");

            Assert.AreEqual("Greeting", first.ID);
            Assert.AreEqual("Greeting_1", second.ID);
            Assert.AreEqual("Greeting_2", third.ID);
        }

        [Test]
        public void RenameNode_UpdatesRegistryAndUniquifies()
        {
            NodeBase first = AddNode();
            NodeBase second = AddNode();
            string oldSecondId = second.ID;

            Assert.AreEqual("Greeting", _graphView.RenameNode(first, "Greeting"));
            Assert.AreEqual("Greeting_1", _graphView.RenameNode(second, "Greeting"));

            Assert.IsFalse(_graphView.IsIdRegistered(oldSecondId));
            Assert.IsTrue(_graphView.IsIdRegistered("Greeting"));
            Assert.IsTrue(_graphView.IsIdRegistered("Greeting_1"));
        }

        [Test]
        public void RenameNode_ToOwnId_KeepsId()
        {
            NodeBase node = AddNode(desiredId: "Greeting");

            Assert.AreEqual("Greeting", _graphView.RenameNode(node, "Greeting"));
            Assert.AreEqual(1, _graphView.RegisteredNodeCount);
        }

        [Test]
        public void RenameNode_EmptyInput_RevertsToPreviousId()
        {
            NodeBase node = AddNode(desiredId: "Greeting");

            Assert.AreEqual("Greeting", _graphView.RenameNode(node, ""));
            Assert.AreEqual("Greeting", _graphView.RenameNode(node, "   "));
            Assert.AreEqual("Greeting", node.ID);
        }

        [Test]
        public void DeleteSelection_Node_UnregistersIdAndRemovesEdges()
        {
            NodeBase source = AddNode();
            NodeBase target = AddNode();
            Edge edge = ConnectFirstOutputToInput(source, target);
            _graphView.AddElement(edge);

            string sourceId = source.ID;

            _graphView.ClearSelection();
            _graphView.AddToSelection(source);
            DeleteSelection();

            Assert.IsFalse(_graphView.IsIdRegistered(sourceId));
            Assert.AreEqual(1, _graphView.RegisteredNodeCount);
            Assert.AreEqual(0, _graphView.edges.ToList().Count);
            Assert.IsFalse(target.GetAllPorts().Any(port => port.connected));
        }

        [Test]
        public void DeleteSelection_GroupWithNodes_RemovesGroupNodesAndEdges()
        {
            NodeBase grouped1 = AddNode();
            NodeBase grouped2 = AddNode();
            NodeBase outside = AddNode();

            _graphView.AddElement(ConnectFirstOutputToInput(outside, grouped1));

            _graphView.ClearSelection();
            _graphView.AddToSelection(grouped1);
            _graphView.AddToSelection(grouped2);
            DSGroup group = _graphView.CreateGroup("Group", Vector2.zero);

            Assert.AreSame(group, grouped1.Group);
            Assert.AreSame(group, grouped2.Group);

            _graphView.ClearSelection();
            _graphView.AddToSelection(group);
            DeleteSelection();

            var remainingNodes = _graphView.nodes.ToList().OfType<NodeBase>().ToList();

            Assert.AreEqual(1, remainingNodes.Count);
            Assert.AreSame(outside, remainingNodes[0]);
            Assert.AreEqual(0, _graphView.graphElements.ToList().OfType<DSGroup>().Count());
            Assert.AreEqual(0, _graphView.edges.ToList().Count);
            Assert.IsFalse(outside.GetAllPorts().Any(port => port.connected));
            Assert.AreEqual(1, _graphView.RegisteredNodeCount);
            Assert.IsTrue(_graphView.IsIdRegistered(outside.ID));
        }

        [Test]
        public void NodeMovedOutOfGroup_KeepsId()
        {
            NodeBase node = AddNode(desiredId: "Keep");

            _graphView.ClearSelection();
            _graphView.AddToSelection(node);
            DSGroup group = _graphView.CreateGroup("Group", Vector2.zero);

            group.RemoveElement(node);

            Assert.IsNull(node.Group);
            Assert.AreEqual("Keep", node.ID);
            Assert.IsTrue(_graphView.IsIdRegistered("Keep"));
        }

        [Test]
        public void ClearGraph_EmptiesRegistry()
        {
            AddNode();
            AddNode();

            _graphView.ClearGraph();

            Assert.AreEqual(0, _graphView.RegisteredNodeCount);
        }

        private static Edge ConnectFirstOutputToInput(NodeBase source, NodeBase target)
        {
            Port output = source.GetPort(PortIds.EXIT);
            Port input = target.GetPort(PortIds.ENTER);

            return output.ConnectTo(input);
        }
    }
}
