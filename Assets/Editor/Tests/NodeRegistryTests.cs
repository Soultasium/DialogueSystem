using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.Samples;
using AnimaForge.Dialogues.Editor.Windows;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;
using DSGraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class NodeRegistryTests
    {
        private DSGraphView _view;

        [SetUp]
        public void SetUp()
        {
            NodeRegistry.Refresh();
            _view = new DSGraphView(null);
        }

        private T Create<T>(string typeId) where T : NodeBase
        {
            NodeBase node = _view.CreateNode(typeId, Vector2.zero);
            Assert.IsNotNull(node, $"CreateNode('{typeId}') returned null.");
            _view.AddElement(node);
            return (T)node;
        }

        #region Discovery

        [Test]
        public void Registry_FindsBuiltInNodesAndTheSample()
        {
            string[] typeIds = NodeRegistry.Entries.Select(entry => entry.TypeId).ToArray();

            CollectionAssert.IsSubsetOf(
                new[]
                {
                    TextNode.TYPE_ID, ChoiceNode.TYPE_ID, EventNode.TYPE_ID, ConditionNode.TYPE_ID,
                    ExampleCustomNode.TYPE_ID
                },
                typeIds);
        }

        [Test]
        public void Registry_TypeIdsAreUnique()
        {
            string[] typeIds = NodeRegistry.Entries.Select(entry => entry.TypeId).ToArray();

            Assert.AreEqual(typeIds.Length, typeIds.Distinct().Count());
        }

        [Test]
        public void Registry_CreatesTheRightClassPerTypeId()
        {
            Assert.IsInstanceOf<TextNode>(NodeRegistry.Create(TextNode.TYPE_ID));
            Assert.IsInstanceOf<ChoiceNode>(NodeRegistry.Create(ChoiceNode.TYPE_ID));
            Assert.IsInstanceOf<EventNode>(NodeRegistry.Create(EventNode.TYPE_ID));
            Assert.IsInstanceOf<ConditionNode>(NodeRegistry.Create(ConditionNode.TYPE_ID));
            Assert.IsInstanceOf<ExampleCustomNode>(NodeRegistry.Create(ExampleCustomNode.TYPE_ID));
        }

        [Test]
        public void Registry_UnknownTypeId_ReturnsNull()
        {
            Assert.IsNull(NodeRegistry.Create("DoesNotExist"));
            Assert.IsNull(NodeRegistry.Create(null));
        }

        [Test]
        public void TypeId_DefaultsToTheAttributeValue()
        {
            Assert.AreEqual(ExampleCustomNode.TYPE_ID, new ExampleCustomNode().TypeId);
        }

        [Test]
        public void CreateNode_ForCustomType_RegistersAGeneratedId()
        {
            ExampleCustomNode node = Create<ExampleCustomNode>(ExampleCustomNode.TYPE_ID);

            StringAssert.StartsWith(ExampleCustomNode.TYPE_ID + "_", node.ID);
            Assert.IsTrue(_view.IsIdRegistered(node.ID));
        }

        #endregion

        #region Connections

        [Test]
        public void CustomNode_ConnectsToTextAndChoiceFlowPorts()
        {
            ExampleCustomNode custom = Create<ExampleCustomNode>(ExampleCustomNode.TYPE_ID);
            TextNode text = Create<TextNode>(TextNode.TYPE_ID);
            ChoiceNode choice = Create<ChoiceNode>(ChoiceNode.TYPE_ID);

            Assert.IsTrue(PortCompatibility.AreCompatible(text.GetPort(PortIds.EXIT), custom.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(custom.GetPort(PortIds.EXIT), text.GetPort(PortIds.ENTER)));
            // A Choice node has no plain "exit": it has one exit per choice, plus the fallback.
            Port choiceExit = choice.GetPort(PortIds.ChoiceExit(choice.Choices[0].Id));
            Assert.IsNotNull(choiceExit);

            Assert.IsTrue(PortCompatibility.AreCompatible(choiceExit, custom.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(choice.GetPort(PortIds.FALLBACK), custom.GetPort(PortIds.ENTER)));
            Assert.IsTrue(PortCompatibility.AreCompatible(custom.GetPort(PortIds.EXIT), choice.GetPort(PortIds.ENTER)));
        }

        [Test]
        public void CustomNode_DoesNotConnectToEventOrConditionNodes()
        {
            ExampleCustomNode custom = Create<ExampleCustomNode>(ExampleCustomNode.TYPE_ID);
            EventNode evt = Create<EventNode>(EventNode.TYPE_ID);
            ConditionNode condition = Create<ConditionNode>(ConditionNode.TYPE_ID);

            foreach (Port port in custom.Ports)
            {
                Assert.IsFalse(PortCompatibility.AreCompatible(port, evt.GetPort(PortIds.ATTACH)),
                    $"Custom port '{((DSPortInfo)port.userData).Id}' must not connect to an EventNode.");
                Assert.IsFalse(PortCompatibility.AreCompatible(port, condition.GetPort(PortIds.ATTACH)),
                    $"Custom port '{((DSPortInfo)port.userData).Id}' must not connect to a ConditionNode.");
            }
        }

        #endregion

        #region Save / load

        [Test]
        public void CustomNode_SavesItsTypeIdAndNote()
        {
            ExampleCustomNode node = Create<ExampleCustomNode>(ExampleCustomNode.TYPE_ID);
            node.Note = "remember me";

            var data = node.ToData();

            Assert.AreEqual(ExampleCustomNode.TYPE_ID, data.TypeId);
            Assert.AreEqual("remember me", data.Text);

            ExampleCustomNode restored = Create<ExampleCustomNode>(ExampleCustomNode.TYPE_ID);
            restored.ApplyData(data);

            Assert.AreEqual("remember me", restored.Note);
        }

        #endregion

        #region Search window

        [Test]
        public void SearchTree_ListsEveryRegisteredNodeUnderItsMenuGroup()
        {
            var window = ScriptableObject.CreateInstance<DSSearchWindow>();
            try
            {
                window.Initialize(_view);
                var tree = window.CreateSearchTree(default);

                foreach (NodeRegistry.Entry entry in NodeRegistry.Entries)
                {
                    Assert.IsTrue(
                        tree.Any(item => item.userData is string typeId && typeId == entry.TypeId),
                        $"Search tree has no entry for '{entry.TypeId}'.");
                }

                SearchTreeEntry example = tree.First(item => item.userData as string == ExampleCustomNode.TYPE_ID);
                Assert.AreEqual(2, example.level);
                Assert.AreEqual("Example Node", example.name);
                Assert.AreEqual(1, tree.Count(item => item is SearchTreeGroupEntry && item.name == "Custom"));
                Assert.AreEqual(1, tree.Count(item => item is SearchTreeGroupEntry && item.name == "Dialogue Node"));
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }

        #endregion
    }
}
