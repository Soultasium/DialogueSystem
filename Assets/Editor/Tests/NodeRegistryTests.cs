using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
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
        public void Registry_FindsBuiltInAndUserNodes()
        {
            string[] typeIds = NodeRegistry.Entries.Select(entry => entry.TypeId).ToArray();

            CollectionAssert.IsSubsetOf(
                new[]
                {
                    TextNode.TYPE_ID, ChoiceNode.TYPE_ID, EventNode.TYPE_ID, ConditionNode.TYPE_ID,
                    TestNoteNode.TYPE_ID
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
            Assert.IsInstanceOf<TestNoteNode>(NodeRegistry.Create(TestNoteNode.TYPE_ID));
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
            Assert.AreEqual(TestNoteNode.TYPE_ID, new TestNoteNode().TypeId);
        }

        [Test]
        public void CreateNode_ForCustomType_RegistersAGeneratedId()
        {
            TestNoteNode node = Create<TestNoteNode>(TestNoteNode.TYPE_ID);

            StringAssert.StartsWith(TestNoteNode.TYPE_ID + "_", node.ID);
            Assert.IsTrue(_view.IsIdRegistered(node.ID));
        }

        #endregion

        #region Connections

        [Test]
        public void CustomNode_ConnectsToTextAndChoiceFlowPorts()
        {
            TestNoteNode custom = Create<TestNoteNode>(TestNoteNode.TYPE_ID);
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
            TestNoteNode custom = Create<TestNoteNode>(TestNoteNode.TYPE_ID);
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
            TestNoteNode node = Create<TestNoteNode>(TestNoteNode.TYPE_ID);
            node.Note = "remember me";

            var data = node.ToData();

            Assert.AreEqual(TestNoteNode.TYPE_ID, data.TypeId);
            Assert.AreEqual("remember me", data.Text);

            TestNoteNode restored = Create<TestNoteNode>(TestNoteNode.TYPE_ID);
            restored.ApplyData(data);

            Assert.AreEqual("remember me", restored.Note);
        }

        #endregion

        #region Search window

        [Test]
        public void SearchTree_ListsNodesUnderTheirMenuGroup_ButNotHiddenOnes()
        {
            var window = ScriptableObject.CreateInstance<DSSearchWindow>();
            try
            {
                window.Initialize(_view);
                var tree = window.CreateSearchTree(default);

                foreach (NodeRegistry.Entry entry in NodeRegistry.Entries.Where(e => !e.Hidden))
                {
                    Assert.IsTrue(
                        tree.Any(item => item.userData is string typeId && typeId == entry.TypeId),
                        $"Search tree has no entry for '{entry.TypeId}'.");
                }

                SearchTreeEntry text = tree.First(item => item.userData as string == TextNode.TYPE_ID);
                Assert.AreEqual(2, text.level);
                Assert.IsFalse(tree.Any(item => item.userData as string == TestNoteNode.TYPE_ID));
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
