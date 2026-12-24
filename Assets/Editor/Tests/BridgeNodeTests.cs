using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using AnimaForge.Dialogues.Runtime.Data;
using DSGraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class BridgeNodeTests
    {
        private DSGraphView _graphView;

        [SetUp]
        public void SetUp()
        {
            _graphView = new DSGraphView(null);
        }

        #region Helpers

        private T AddNode<T>() where T : NodeBase, new()
        {
            T node = new T();
            node.Initialize(_graphView, Vector2.zero);
            _graphView.RegisterNode(node, node.TypeId);
            node.Draw();
            _graphView.AddElement(node);
            return node;
        }

        private static Port In(BridgeNode bridge, string corner) => bridge.GetPort(BridgeNode.PortId(corner, true));
        private static Port Out(BridgeNode bridge, string corner) => bridge.GetPort(BridgeNode.PortId(corner, false));

        /// <summary>
        /// Connects like the user would: the pair must be accepted first, then the bridges refresh.
        /// </summary>
        private Edge Connect(Port output, Port input)
        {
            Assert.IsTrue(PortCompatibility.AreCompatible(output, input), $"{output.userData} -> {input.userData} was refused.");

            Edge edge = output.ConnectTo(input);
            _graphView.AddElement(edge);
            _graphView.RefreshBridges();
            return edge;
        }

        private void Disconnect(Edge edge)
        {
            edge.input.Disconnect(edge);
            edge.output.Disconnect(edge);
            _graphView.RemoveElement(edge);
            _graphView.RefreshBridges();
        }

        private static bool Refuses(Port a, Port b) =>
            !PortCompatibility.AreCompatible(a, b) && !PortCompatibility.AreCompatible(b, a);

        #endregion

        [Test]
        public void Bridge_IsCreatedFromRegistry_WithoutTitleAndResizeHandles()
        {
            BridgeNode bridge = (BridgeNode)_graphView.CreateNode(BridgeNode.TYPE_ID, Vector2.zero);

            Assert.IsNotNull(bridge);
            StringAssert.StartsWith("Bridge_", bridge.ID);
            Assert.AreEqual(8, bridge.Halves.Count);
            Assert.IsFalse(bridge.ClassListContains("ds-node--resizable"));
            Assert.IsNull(bridge.Q(className: "ds-node__filename-textfield"));
            Assert.IsNull(bridge.Q(className: "ds-node__resize-handle"));
        }

        [Test]
        public void Flow_TextExitThroughBridgeToTextEnter_IsAccepted()
        {
            TextNode a = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();
            TextNode b = AddNode<TextNode>();

            Connect(a.GetPort(PortIds.EXIT), In(bridge, "w"));
            Connect(Out(bridge, "e"), b.GetPort(PortIds.ENTER));

            Assert.AreEqual(2, bridge.ConnectionCount);
            Assert.AreEqual(PortKind.Flow, bridge.ActiveKind);
        }

        [Test]
        public void Flow_ThroughBridge_ToEventOrConditionNode_IsRefused()
        {
            TextNode a = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();
            EventNode evt = AddNode<EventNode>();
            ConditionNode condition = AddNode<ConditionNode>();

            Connect(a.GetPort(PortIds.EXIT), In(bridge, "w"));

            Assert.IsTrue(Refuses(Out(bridge, "e"), evt.GetPort(PortIds.ATTACH)));
            Assert.IsTrue(Refuses(Out(bridge, "e"), condition.GetPort(PortIds.ATTACH)));
        }

        [Test]
        public void Bridge_TakesKindOfItsFirstConnection_FromEitherSide()
        {
            TextNode text = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();
            EventNode evt = AddNode<EventNode>();

            Assert.IsNull(bridge.ActiveKind);

            // Downstream first: the bridge becomes an Event bridge, so flow can no longer come in.
            Connect(Out(bridge, "e"), evt.GetPort(PortIds.ATTACH));

            Assert.AreEqual(PortKind.Event, bridge.ActiveKind);
            Assert.IsTrue(Refuses(text.GetPort(PortIds.EXIT), In(bridge, "w")));
            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_START), In(bridge, "w")));
        }

        [Test]
        public void Event_OnStartThroughBridgeToEventNode_Works()
        {
            TextNode text = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();
            EventNode evt = AddNode<EventNode>();

            Connect(text.GetPort(PortIds.ON_START), In(bridge, "n"));
            Connect(Out(bridge, "s"), evt.GetPort(PortIds.ATTACH));

            Assert.AreEqual(PortKind.Event, bridge.ActiveKind);
            Assert.IsTrue(bridge.Halves.All(h => h.ClassListContains("ds-port--event")));
        }

        [Test]
        public void Condition_ConditionNodeThroughBridgeToChoiceCondition_Works()
        {
            ConditionNode condition = AddNode<ConditionNode>();
            BridgeNode bridge = AddNode<BridgeNode>();
            ChoiceNode choice = AddNode<ChoiceNode>();

            Port conditionPort = choice.GetPort(PortIds.ChoiceCondition(choice.Choices[0].Id));

            Connect(condition.GetPort(PortIds.ATTACH), In(bridge, "w"));
            Connect(Out(bridge, "e"), conditionPort);

            Assert.AreEqual(PortKind.Condition, bridge.ActiveKind);
        }

        [Test]
        public void TwoConnections_DisableTheOtherCorners_AndRemovingOneEnablesThemAgain()
        {
            TextNode a = AddNode<TextNode>();
            TextNode b = AddNode<TextNode>();
            TextNode c = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();

            Connect(a.GetPort(PortIds.EXIT), In(bridge, "w"));
            Edge outgoing = Connect(Out(bridge, "e"), b.GetPort(PortIds.ENTER));

            foreach (string corner in new[] { "n", "s" })
            {
                Assert.IsTrue(In(bridge, corner).ClassListContains(BridgeNode.DISABLED_CLASS), $"{corner}:in");
                Assert.IsTrue(Out(bridge, corner).ClassListContains(BridgeNode.DISABLED_CLASS), $"{corner}:out");
                Assert.IsFalse(Out(bridge, corner).enabledSelf);
            }

            // A third connection is impossible.
            Assert.IsTrue(Refuses(c.GetPort(PortIds.EXIT), In(bridge, "n")));
            Assert.IsTrue(Refuses(Out(bridge, "s"), c.GetPort(PortIds.ENTER)));

            Disconnect(outgoing);

            Assert.AreEqual(1, bridge.ConnectionCount);
            Assert.IsFalse(Out(bridge, "s").ClassListContains(BridgeNode.DISABLED_CLASS));
            Assert.IsTrue(Out(bridge, "s").enabledSelf);
            Assert.IsTrue(PortCompatibility.AreCompatible(Out(bridge, "s"), c.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void Direction_AfterIncomingConnection_OnlyOutgoingHalvesAreOffered()
        {
            TextNode a = AddNode<TextNode>();
            TextNode c = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();

            Connect(a.GetPort(PortIds.EXIT), In(bridge, "w"));

            Assert.IsTrue(In(bridge, "n").ClassListContains(BridgeNode.HIDDEN_CLASS));
            Assert.IsFalse(Out(bridge, "n").ClassListContains(BridgeNode.HIDDEN_CLASS));
            Assert.IsTrue(Refuses(c.GetPort(PortIds.EXIT), In(bridge, "n")));
            Assert.IsTrue(PortCompatibility.AreCompatible(Out(bridge, "n"), c.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void Direction_AfterOutgoingConnection_OnlyIncomingHalvesAreOffered()
        {
            TextNode b = AddNode<TextNode>();
            TextNode c = AddNode<TextNode>();
            BridgeNode bridge = AddNode<BridgeNode>();

            Connect(Out(bridge, "e"), b.GetPort(PortIds.ENTER));

            Assert.IsTrue(Out(bridge, "n").ClassListContains(BridgeNode.HIDDEN_CLASS));
            Assert.IsTrue(Refuses(Out(bridge, "n"), c.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(c.GetPort(PortIds.EXIT), In(bridge, "n")));
        }

        [Test]
        public void CanConnect_SeesTheRealPartnerBehindTheBridge()
        {
            FlowNode custom = AddNode<FlowNode>();
            TextNode text = AddNode<TextNode>();
            BridgeNode viaCustom = AddNode<BridgeNode>();
            BridgeNode viaText = AddNode<BridgeNode>();
            PickyFlowNode picky = AddNode<PickyFlowNode>();

            // Picky only accepts flow from a TextNode, and it must not be fooled by the bridge in between.
            Connect(custom.GetPort(PortIds.EXIT), In(viaCustom, "w"));
            Assert.IsTrue(Refuses(Out(viaCustom, "e"), picky.GetPort(PortIds.ENTER)));

            Connect(text.GetPort(PortIds.EXIT), In(viaText, "w"));
            Assert.IsTrue(PortCompatibility.AreCompatible(Out(viaText, "e"), picky.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void Chain_OfBridges_ResolvesToRealEndpoints_AndStillChecksEndToEnd()
        {
            TextNode a = AddNode<TextNode>();
            BridgeNode first = AddNode<BridgeNode>();
            BridgeNode second = AddNode<BridgeNode>();
            TextNode c = AddNode<TextNode>();
            EventNode evt = AddNode<EventNode>();

            Connect(a.GetPort(PortIds.EXIT), In(first, "w"));
            Connect(Out(first, "e"), In(second, "w"));

            Assert.IsTrue(Refuses(Out(second, "e"), evt.GetPort(PortIds.ATTACH)));

            Connect(Out(second, "e"), c.GetPort(PortIds.ENTER));

            CollectionAssert.AreEqual(new[] { c.GetPort(PortIds.ENTER) }, BridgeResolver.FindDownstream(first));
            CollectionAssert.AreEqual(new[] { a.GetPort(PortIds.EXIT) }, BridgeResolver.FindUpstream(second));
            Assert.AreEqual(PortKind.Flow, second.ActiveKind);
        }

        [Test]
        public void Loop_OfBridges_DoesNotHang()
        {
            BridgeNode first = AddNode<BridgeNode>();
            BridgeNode second = AddNode<BridgeNode>();

            // Raw edges bypass the compatibility check, so the loop really exists.
            _graphView.AddElement(Out(first, "e").ConnectTo(In(second, "w")));
            _graphView.AddElement(Out(second, "e").ConnectTo(In(first, "w")));

            Assert.IsEmpty(BridgeResolver.FindUpstream(first));
            Assert.IsEmpty(BridgeResolver.FindDownstream(first));
            Assert.IsNull(first.ActiveKind);
            Assert.DoesNotThrow(() => _graphView.RefreshBridges());
        }

        [Test]
        public void SaveLoad_KeepsBridgeAndItsConnectionsByPortId()
        {
            DSDialogueGraphData data = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            data.Initialize("BridgeRoundTrip");

            try
            {
                var view = new DSGraphView(null);
                var bridgeIo = new GraphViewBridge(view);
                bridgeIo.Initialize(data, null);

                var a = (TextNode)view.CreateNode(TextNode.TYPE_ID, Vector2.zero, desiredId: "Alpha");
                var b = (TextNode)view.CreateNode(TextNode.TYPE_ID, Vector2.right * 600, desiredId: "Beta");
                var bridge = (BridgeNode)view.CreateNode(BridgeNode.TYPE_ID, Vector2.right * 300, desiredId: "Bridge_1");
                view.AddElement(a);
                view.AddElement(b);
                view.AddElement(bridge);

                view.AddElement(a.GetPort(PortIds.EXIT).ConnectTo(In(bridge, "w")));
                view.AddElement(Out(bridge, "e").ConnectTo(b.GetPort(PortIds.ENTER)));
                view.RefreshBridges();

                bridgeIo.SaveViewToGraph();

                Assert.IsTrue(data.Nodes.Any(n => n.TypeId == BridgeNode.TYPE_ID && n.Id == "Bridge_1"));
                Assert.AreEqual(2, data.Connections.Count);
                Assert.IsTrue(data.Connections.All(c => c.Kind == PortKind.Flow));
                Assert.IsTrue(data.Connections.Any(c => c.TargetNodeId == "Bridge_1" && c.TargetPortId == "w:in"));
                Assert.IsTrue(data.Connections.Any(c => c.SourceNodeId == "Bridge_1" && c.SourcePortId == "e:out"));

                var loaded = new DSGraphView(null);
                var loadedIo = new GraphViewBridge(loaded);
                loadedIo.Initialize(data, null);
                loadedIo.LoadGraphToView();

                Assert.IsTrue(loaded.TryGetNode("Bridge_1", out NodeBase restored));
                var restoredBridge = (BridgeNode)restored;

                Assert.AreEqual(2, loaded.edges.ToList().Count);
                Assert.AreEqual(2, restoredBridge.ConnectionCount);
                Assert.AreEqual(PortKind.Flow, restoredBridge.ActiveKind);
                Assert.IsTrue(In(restoredBridge, "n").ClassListContains(BridgeNode.DISABLED_CLASS));
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        #region Test nodes

        private class FlowNode : NodeBase
        {
            public override string TypeId => "BridgeTestFlow";

            protected override void BuildPorts()
            {
                AddFlowEnter();
                AddFlowExit();
            }
        }

        private class PickyFlowNode : FlowNode
        {
            public override string TypeId => "BridgeTestPicky";

            // Only accepts flow from a TextNode.
            public override bool CanConnect(DSPortInfo mine, Port other) => other.node is TextNode;
        }

        #endregion
    }
}
