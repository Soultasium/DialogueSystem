using System.Collections.Generic;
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
    public class PortCompatibilityTests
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

        [Test]
        public void Flow_ExitToEnter_BetweenTextNodes_IsCompatible_InBothDirections()
        {
            TextNode a = AddNode<TextNode>();
            TextNode b = AddNode<TextNode>();

            Assert.IsTrue(PortCompatibility.AreCompatible(a.GetPort(PortIds.EXIT), b.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(b.GetPort(PortIds.ENTER), a.GetPort(PortIds.EXIT)));
        }

        [Test]
        public void Event_SlotToEventPort_IsCompatible()
        {
            TextNode text = AddNode<TextNode>();
            EventOnlyNode evt = AddNode<EventOnlyNode>();

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_START), evt.GetPort(PortIds.ATTACH)));
            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_END), evt.GetPort(PortIds.ATTACH)));
        }

        [Test]
        public void Condition_OutputToConditionInput_IsCompatible()
        {
            ConditionInputNode owner = AddNode<ConditionInputNode>();
            ConditionOnlyNode condition = AddNode<ConditionOnlyNode>();

            Assert.IsTrue(PortCompatibility.AreCompatible(condition.GetPort(PortIds.ATTACH), owner.GetPort(PortIds.ATTACH)));
        }

        [Test]
        public void MixedKinds_AreNotCompatible()
        {
            TextNode a = AddNode<TextNode>();
            TextNode b = AddNode<TextNode>();

            Assert.IsFalse(PortCompatibility.AreCompatible(a.GetPort(PortIds.EXIT), b.GetPort(PortIds.ON_START)));
            Assert.IsFalse(PortCompatibility.AreCompatible(a.GetPort(PortIds.ON_START), b.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void SameDirection_AndSameNode_AreNotCompatible()
        {
            TextNode a = AddNode<TextNode>();
            TextNode b = AddNode<TextNode>();

            Assert.IsFalse(PortCompatibility.AreCompatible(a.GetPort(PortIds.ENTER), b.GetPort(PortIds.ENTER)));
            Assert.IsFalse(PortCompatibility.AreCompatible(a.GetPort(PortIds.EXIT), b.GetPort(PortIds.EXIT)));
            Assert.IsFalse(PortCompatibility.AreCompatible(a.GetPort(PortIds.EXIT), a.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void TextExit_DoesNotConnectToNodesWithoutFlowPorts()
        {
            TextNode text = AddNode<TextNode>();
            ConditionOnlyNode condition = AddNode<ConditionOnlyNode>();
            EventOnlyNode evt = AddNode<EventOnlyNode>();

            Port exit = text.GetPort(PortIds.EXIT);

            Assert.IsFalse(PortCompatibility.AreCompatible(exit, condition.GetPort(PortIds.ATTACH)));
            Assert.IsFalse(PortCompatibility.AreCompatible(exit, evt.GetPort(PortIds.ATTACH)));
        }

        [Test]
        public void CustomNodeWithFlowPorts_ConnectsToTextNode()
        {
            TextNode text = AddNode<TextNode>();
            FlowNode custom = AddNode<FlowNode>();

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.EXIT), custom.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(custom.GetPort(PortIds.EXIT), text.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void CanConnectOverride_RefusesRejectedPartner()
        {
            TextNode text = AddNode<TextNode>();
            FlowNode otherCustom = AddNode<FlowNode>();
            PickyFlowNode picky = AddNode<PickyFlowNode>();

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.EXIT), picky.GetPort(PortIds.ENTER)));
            Assert.IsFalse(PortCompatibility.AreCompatible(otherCustom.GetPort(PortIds.EXIT), picky.GetPort(PortIds.ENTER)));
            Assert.IsFalse(PortCompatibility.AreCompatible(picky.GetPort(PortIds.ENTER), otherCustom.GetPort(PortIds.EXIT)));
        }

        [Test]
        public void GetCompatiblePorts_ReturnsOnlyPortsTheStartPortMayConnectTo()
        {
            TextNode a = AddNode<TextNode>();
            TextNode b = AddNode<TextNode>();
            FlowNode custom = AddNode<FlowNode>();
            ConditionOnlyNode condition = AddNode<ConditionOnlyNode>();

            var compatible = _graphView.GetCompatiblePorts(a.GetPort(PortIds.EXIT), null);

            CollectionAssert.Contains(compatible, b.GetPort(PortIds.ENTER));
            CollectionAssert.Contains(compatible, custom.GetPort(PortIds.ENTER));
            CollectionAssert.DoesNotContain(compatible, condition.GetPort(PortIds.ATTACH));
            CollectionAssert.DoesNotContain(compatible, a.GetPort(PortIds.ENTER));
            CollectionAssert.DoesNotContain(compatible, b.GetPort(PortIds.ON_START));
        }

        [Test]
        public void DuplicatePortId_IsRefused()
        {
            DuplicatePortNode node = new DuplicatePortNode();
            node.Initialize(_graphView, Vector2.zero);
            _graphView.RegisterNode(node, node.TypeId);

            node.Draw();

            Assert.AreEqual(1, node.Ports.Count);
            CollectionAssert.AreEqual(new[] { "same" }, node.ReportedDuplicates);
        }

        #region Test nodes

        private class FlowNode : NodeBase
        {
            public override string TypeId => "Flow";

            protected override void BuildPorts()
            {
                AddFlowEnter();
                AddFlowExit();
            }
        }

        private class PickyFlowNode : FlowNode
        {
            public override string TypeId => "Picky";

            // Only accepts flow from a TextNode.
            public override bool CanConnect(DSPortInfo mine, Port other) => other.node is TextNode;
        }

        private class EventOnlyNode : NodeBase
        {
            public override string TypeId => "EventOnly";

            protected override void BuildPorts() => AddAttachmentPort(PortKind.Event, Direction.Input);
        }

        private class ConditionOnlyNode : NodeBase
        {
            public override string TypeId => "ConditionOnly";

            protected override void BuildPorts() =>
                AddAttachmentPort(PortKind.Condition, Direction.Output, Orientation.Horizontal);
        }

        private class ConditionInputNode : NodeBase
        {
            public override string TypeId => "ConditionInput";

            protected override void BuildPorts() =>
                AddAttachmentPort(PortKind.Condition, Direction.Input, Orientation.Horizontal);
        }

        private class DuplicatePortNode : NodeBase
        {
            public override string TypeId => "Duplicate";

            public readonly List<string> ReportedDuplicates = new List<string>();

            // Capture instead of logging, so the expected error does not appear in the Console.
            protected override void ReportDuplicatePort(string id) => ReportedDuplicates.Add(id);

            protected override void BuildPorts()
            {
                AddFlowEnter("same");
                AddFlowExit("same");
            }
        }

        #endregion
    }
}
