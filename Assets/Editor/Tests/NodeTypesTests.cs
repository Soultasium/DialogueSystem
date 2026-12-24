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
    public class NodeTypesTests
    {
        private DSGraphView _view;

        [SetUp]
        public void SetUp()
        {
            _view = new DSGraphView(null);
        }

        private T Create<T>(string typeId, string id = null) where T : NodeBase
        {
            NodeBase node = _view.CreateNode(typeId, Vector2.zero, desiredId: id);
            Assert.IsNotNull(node, $"CreateNode('{typeId}') returned null.");
            _view.AddElement(node);
            return (T)node;
        }

        private Edge Connect(Port output, Port input)
        {
            Assert.IsNotNull(output, "output port missing");
            Assert.IsNotNull(input, "input port missing");
            Edge edge = output.ConnectTo(input);
            _view.AddElement(edge);
            return edge;
        }

        #region Creation

        [TestCase(TextNode.TYPE_ID, typeof(TextNode))]
        [TestCase(ChoiceNode.TYPE_ID, typeof(ChoiceNode))]
        [TestCase(EventNode.TYPE_ID, typeof(EventNode))]
        [TestCase(ConditionNode.TYPE_ID, typeof(ConditionNode))]
        public void CreateNode_ReturnsRightClass_WithRegisteredTypedId(string typeId, System.Type expected)
        {
            NodeBase node = _view.CreateNode(typeId, Vector2.zero);

            Assert.IsInstanceOf(expected, node);
            StringAssert.StartsWith(typeId + "_", node.ID);
            Assert.IsTrue(_view.IsIdRegistered(node.ID));
            Assert.AreEqual(typeId, node.TypeId);
        }

        [Test]
        public void EventAndConditionNodes_DeclareOnlyTheirOwnPort()
        {
            var evt = Create<EventNode>(EventNode.TYPE_ID);
            var condition = Create<ConditionNode>(ConditionNode.TYPE_ID);

            // The Event node has an Event input on each side (only one side is usable at a time), and nothing else.
            Assert.AreEqual(2, evt.Ports.Count);
            foreach (string portId in new[] { EventNode.RIGHT_PORT_ID, EventNode.LEFT_PORT_ID })
            {
                Assert.AreEqual(PortKind.Event, ((DSPortInfo)evt.GetPort(portId).userData).Kind);
                Assert.AreEqual(Direction.Input, evt.GetPort(portId).direction);
            }

            Assert.AreEqual(1, condition.Ports.Count);
            Assert.AreEqual(PortKind.Condition, ((DSPortInfo)condition.GetPort(PortIds.ATTACH).userData).Kind);
            Assert.AreEqual(Direction.Output, condition.GetPort(PortIds.ATTACH).direction);
        }

        [Test]
        public void ChoiceNode_StartsWithOneChoice_AndFallbackExit()
        {
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);

            Assert.AreEqual(1, choice.Choices.Count);

            string id = choice.Choices[0].Id;
            Assert.IsNotNull(choice.GetPort(PortIds.ENTER));
            Assert.IsNotNull(choice.GetPort(PortIds.FALLBACK));
            Assert.IsNotNull(choice.GetPort(PortIds.ON_START));
            Assert.IsNotNull(choice.GetPort(PortIds.ON_END));
            Assert.IsNotNull(choice.GetPort(PortIds.ChoiceExit(id)));
            Assert.IsNotNull(choice.GetPort(PortIds.ChoiceCondition(id)));
        }

        [Test]
        public void ChoiceNode_DoesNotSaveItsHeight_UntilTheUserResizesIt()
        {
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);

            NodeData data = choice.ToData();

            Assert.Greater(data.CustomSize.x, 0f);
            Assert.AreEqual(0f, data.CustomSize.y, "A content-fitted height must not be saved.");
        }

        [Test]
        public void ChoiceNode_KeepsASavedWidth_ButIgnoresASavedHeight()
        {
            var data = new NodeData("Choice_saved", ChoiceNode.TYPE_ID, Vector2.zero);
            data.SetCustomSize(new Vector2(400f, 333f));

            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);
            choice.ApplyData(data);

            NodeData saved = choice.ToData();
            Assert.AreEqual(400f, saved.CustomSize.x);
            Assert.AreEqual(0f, saved.CustomSize.y, "The height always follows the choices.");
        }

        [Test]
        public void EventAndConditionNodes_IgnoreASavedHeight_AndHaveNoVerticalHandles()
        {
            foreach (string typeId in new[] { EventNode.TYPE_ID, ConditionNode.TYPE_ID })
            {
                var data = new NodeData("N", typeId, Vector2.zero);
                data.SetCustomSize(new Vector2(300f, 250f));

                NodeBase node = Create<NodeBase>(typeId);
                float defaultHeight = node.style.height.value.value;
                node.ApplyData(data);

                Assert.AreEqual(300f, node.style.width.value.value, typeId);
                Assert.AreEqual(defaultHeight, node.style.height.value.value, typeId);
                Assert.IsNull(node.Q(className: "ds-node__resize-handle--bottom"), typeId);
                Assert.IsNotNull(node.Q(className: "ds-node__resize-handle--right"), typeId);
            }
        }

        [Test]
        public void EventAndConditionNodes_StartSmallerThanTextNodes()
        {
            var text = Create<TextNode>(TextNode.TYPE_ID);
            var evt = Create<EventNode>(EventNode.TYPE_ID);
            var condition = Create<ConditionNode>(ConditionNode.TYPE_ID);

            Assert.Less(evt.style.height.value.value, text.style.height.value.value);
            Assert.Less(condition.style.height.value.value, text.style.height.value.value);
        }

        #endregion

        #region Connection rules

        [Test]
        public void Events_AttachToOnStartAndOnEnd_AndSeveralEventsShareOnePort()
        {
            var text = Create<TextNode>(TextNode.TYPE_ID);
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);
            var first = Create<EventNode>(EventNode.TYPE_ID);
            var second = Create<EventNode>(EventNode.TYPE_ID);

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_START), first.GetPort(PortIds.ATTACH)));
            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_END), first.GetPort(PortIds.ATTACH)));
            Assert.IsTrue(PortCompatibility.AreCompatible(choice.GetPort(PortIds.ON_START), first.GetPort(PortIds.ATTACH)));

            Connect(text.GetPort(PortIds.ON_START), first.GetPort(PortIds.ATTACH));
            Connect(text.GetPort(PortIds.ON_START), second.GetPort(PortIds.ATTACH));

            Assert.AreEqual(2, text.GetPort(PortIds.ON_START).connections.Count());
        }

        [Test]
        public void ConditionNode_AttachesToChoiceConditionPort()
        {
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);
            var condition = Create<ConditionNode>(ConditionNode.TYPE_ID);

            Port conditionPort = choice.GetPort(PortIds.ChoiceCondition(choice.Choices[0].Id));

            Assert.IsTrue(PortCompatibility.AreCompatible(condition.GetPort(PortIds.ATTACH), conditionPort));
        }

        [Test]
        public void TextExit_IsRefusedByConditionAndEventNodes()
        {
            var text = Create<TextNode>(TextNode.TYPE_ID);
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);
            var condition = Create<ConditionNode>(ConditionNode.TYPE_ID);
            var evt = Create<EventNode>(EventNode.TYPE_ID);

            Port choiceExit = choice.GetPort(PortIds.ChoiceExit(choice.Choices[0].Id));

            foreach (Port flowOutput in new[] { text.GetPort(PortIds.EXIT), choice.GetPort(PortIds.FALLBACK), choiceExit })
            {
                Assert.IsFalse(PortCompatibility.AreCompatible(flowOutput, condition.GetPort(PortIds.ATTACH)));
                Assert.IsFalse(PortCompatibility.AreCompatible(flowOutput, evt.GetPort(PortIds.ATTACH)));
            }

            // Condition and Event nodes cannot be wired to each other or to flow inputs either.
            Assert.IsFalse(PortCompatibility.AreCompatible(condition.GetPort(PortIds.ATTACH), text.GetPort(PortIds.ENTER)));
            Assert.IsFalse(PortCompatibility.AreCompatible(condition.GetPort(PortIds.ATTACH), evt.GetPort(PortIds.ATTACH)));
        }

        [Test]
        public void ConditionPort_IsRefusedByEventSlots()
        {
            var text = Create<TextNode>(TextNode.TYPE_ID);
            var condition = Create<ConditionNode>(ConditionNode.TYPE_ID);

            Assert.IsFalse(PortCompatibility.AreCompatible(text.GetPort(PortIds.ON_START), condition.GetPort(PortIds.ATTACH)));
        }

        [Test]
        public void ChoiceFlowPorts_ConnectWithTextNodes()
        {
            var text = Create<TextNode>(TextNode.TYPE_ID);
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);

            Port choiceExit = choice.GetPort(PortIds.ChoiceExit(choice.Choices[0].Id));

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.EXIT), choice.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(choiceExit, text.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(choice.GetPort(PortIds.FALLBACK), text.GetPort(PortIds.ENTER)));
        }

        #endregion

        #region Choices

        [Test]
        public void AddChoice_CreatesPortsWithUniqueIds()
        {
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);

            ChoiceData added = choice.AddChoice();

            Assert.AreEqual(2, choice.Choices.Count);
            Assert.AreNotEqual(choice.Choices[0].Id, added.Id);
            Assert.IsNotNull(choice.GetPort(PortIds.ChoiceExit(added.Id)));
            Assert.IsNotNull(choice.GetPort(PortIds.ChoiceCondition(added.Id)));
        }

        [Test]
        public void RemoveLastChoice_IsRefused()
        {
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);
            ChoiceData only = choice.Choices[0];

            Assert.IsFalse(choice.RemoveChoice(only));

            Assert.AreEqual(1, choice.Choices.Count);
            Assert.IsNotNull(choice.GetPort(PortIds.ChoiceExit(only.Id)));
        }

        [Test]
        public void RemoveChoice_RemovesItsPortsAndEdges()
        {
            var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);
            var text = Create<TextNode>(TextNode.TYPE_ID);
            var condition = Create<ConditionNode>(ConditionNode.TYPE_ID);

            ChoiceData keep = choice.Choices[0];
            ChoiceData remove = choice.AddChoice();

            Connect(choice.GetPort(PortIds.ChoiceExit(keep.Id)), text.GetPort(PortIds.ENTER));
            Connect(choice.GetPort(PortIds.ChoiceExit(remove.Id)), text.GetPort(PortIds.ENTER));
            Connect(condition.GetPort(PortIds.ATTACH), choice.GetPort(PortIds.ChoiceCondition(remove.Id)));

            Assert.AreEqual(3, _view.edges.ToList().Count);

            Assert.IsTrue(choice.RemoveChoice(remove));

            Assert.AreEqual(1, choice.Choices.Count);
            Assert.IsNull(choice.GetPort(PortIds.ChoiceExit(remove.Id)));
            Assert.IsNull(choice.GetPort(PortIds.ChoiceCondition(remove.Id)));

            // Only the kept choice's edge is left, and the targets no longer reference removed edges.
            Assert.AreEqual(1, _view.edges.ToList().Count);
            Assert.AreEqual(1, text.GetPort(PortIds.ENTER).connections.Count());
            Assert.AreEqual(0, condition.GetPort(PortIds.ATTACH).connections.Count());
        }

        #endregion

        #region Save / load

        [Test]
        public void SaveLoad_RestoresAllNodeTypesChoicesAndAttachments()
        {
            var data = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            data.Initialize("NodeTypes");

            try
            {
                var choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID, "Menu");
                var text = Create<TextNode>(TextNode.TYPE_ID, "Intro");
                var evt = Create<EventNode>(EventNode.TYPE_ID, "DoorOpens");
                var condition = Create<ConditionNode>(ConditionNode.TYPE_ID, "HasKey");

                ChoiceData first = choice.Choices[0];
                first.SetText("Open the door");
                ChoiceData second = choice.AddChoice();
                second.SetText("Leave");

                Connect(text.GetPort(PortIds.EXIT), choice.GetPort(PortIds.ENTER));
                Connect(choice.GetPort(PortIds.ChoiceExit(second.Id)), text.GetPort(PortIds.ENTER));
                Connect(choice.GetPort(PortIds.ON_END), evt.GetPort(PortIds.ATTACH));
                Connect(condition.GetPort(PortIds.ATTACH), choice.GetPort(PortIds.ChoiceCondition(first.Id)));

                var bridge = new GraphViewBridge(_view);
                bridge.Initialize(data, null);
                bridge.SaveViewToGraph();

                Assert.AreEqual(4, data.Nodes.Count);
                Assert.AreEqual(4, data.Connections.Count);
                CollectionAssert.AreEquivalent(
                    new[] { PortKind.Flow, PortKind.Flow, PortKind.Event, PortKind.Condition },
                    data.Connections.Select(c => c.Kind));

                var loadedView = new DSGraphView(null);
                var loadBridge = new GraphViewBridge(loadedView);
                loadBridge.Initialize(data, null);
                loadBridge.LoadGraphToView();

                Assert.AreEqual(4, loadedView.RegisteredNodeCount);
                Assert.IsTrue(loadedView.TryGetNode("Menu", out NodeBase loadedMenu));
                Assert.IsTrue(loadedView.TryGetNode("DoorOpens", out NodeBase loadedEvent));
                Assert.IsTrue(loadedView.TryGetNode("HasKey", out NodeBase loadedCondition));

                Assert.IsInstanceOf<ChoiceNode>(loadedMenu);
                Assert.IsInstanceOf<EventNode>(loadedEvent);
                Assert.IsInstanceOf<ConditionNode>(loadedCondition);

                var loadedChoice = (ChoiceNode)loadedMenu;
                Assert.AreEqual(2, loadedChoice.Choices.Count);
                Assert.AreEqual("Open the door", loadedChoice.Choices[0].Text);
                Assert.AreEqual("Leave", loadedChoice.Choices[1].Text);
                Assert.AreEqual(first.Id, loadedChoice.Choices[0].Id);

                Assert.AreEqual(4, loadedView.edges.ToList().Count);
                Assert.AreEqual(1, loadedChoice.GetPort(PortIds.ON_END).connections.Count());
                Assert.AreEqual(1, loadedChoice.GetPort(PortIds.ChoiceCondition(first.Id)).connections.Count());
                Assert.AreEqual(1, loadedChoice.GetPort(PortIds.ChoiceExit(second.Id)).connections.Count());
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        #endregion
    }
}
