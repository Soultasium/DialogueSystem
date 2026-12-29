using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.Samples;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class DSGraphExporterTests
    {
        private const string TEST_FOLDER = "Assets/__DialogueExportTests";

        private DSDialogueGraphData _graph;
        private DSEditorConfig _config;

        [SetUp]
        public void SetUp()
        {
            _graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            _graph.Initialize("ExportTestGraph");

            _config = ScriptableObject.CreateInstance<DSEditorConfig>();
            var serialized = new SerializedObject(_config);
            serialized.FindProperty("_runtimeDialoguesPath").stringValue = TEST_FOLDER + "/Dialogues";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_graph);
            Object.DestroyImmediate(_config);

            if (AssetDatabase.IsValidFolder(TEST_FOLDER))
                AssetDatabase.DeleteAsset(TEST_FOLDER);
        }

        #region Helpers

        private NodeData AddNode(string id, string typeId, float x = 0f, string text = null)
        {
            var node = new NodeData(id, typeId, new Vector2(x, 0f));
            if (text != null)
                node.SetText(text);

            _graph.AddNode(node);
            return node;
        }

        private ChoiceData AddChoice(NodeData node, string choiceId, string text)
        {
            var choice = new ChoiceData(text);
            choice.SetId(choiceId);
            node.AddChoice(choice);
            return choice;
        }

        private void Connect(string sourceNode, string sourcePort, string targetNode, string targetPort, PortKind kind)
        {
            _graph.AddConnection(new DSConnectionData(sourceNode, sourcePort, targetNode, targetPort, kind));
        }

        private static DialogueNodeEntry Entry(DialogueGraphAsset asset, string id) =>
            asset.Nodes.Single(n => n.Id == id);

        #endregion

        [Test]
        public void Build_TextNodes_ExportsTextAndNext()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f, "Hello");
            AddNode("Text_b", TextNode.TYPE_ID, 100f, "Bye");
            Connect("Text_a", PortIds.EXIT, "Text_b", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.AreEqual("ExportTestGraph", asset.GraphName);
            Assert.AreEqual(2, asset.Nodes.Count);
            Assert.AreEqual("Text", Entry(asset, "Text_a").Type);
            Assert.AreEqual("Hello", Entry(asset, "Text_a").Text);
            Assert.AreEqual("Text_b", Entry(asset, "Text_a").Next);
            Assert.IsEmpty(Entry(asset, "Text_b").Next);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_FlowThroughBridge_LinksRealNodesDirectly_AndHidesTheBridge()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f, "Hello");
            AddNode("Bridge_1", BridgeNode.TYPE_ID, 100f);
            AddNode("Text_b", TextNode.TYPE_ID, 200f, "Bye");
            Connect("Text_a", PortIds.EXIT, "Bridge_1", "w:in", PortKind.Flow);
            Connect("Bridge_1", "e:out", "Text_b", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.AreEqual("Text_b", Entry(asset, "Text_a").Next);
            CollectionAssert.AreEquivalent(new[] { "Text_a", "Text_b" }, asset.Nodes.Select(n => n.Id));
            Assert.AreEqual("Text_a", asset.Start);
            StringAssert.DoesNotContain("Bridge", asset.Overview);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_ChainOfBridges_ResolvesToTheRealTarget()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f);
            AddNode("Bridge_1", BridgeNode.TYPE_ID, 100f);
            AddNode("Bridge_2", BridgeNode.TYPE_ID, 150f);
            AddNode("Text_b", TextNode.TYPE_ID, 300f);
            Connect("Text_a", PortIds.EXIT, "Bridge_1", "w:in", PortKind.Flow);
            Connect("Bridge_1", "e:out", "Bridge_2", "w:in", PortKind.Flow);
            Connect("Bridge_2", "e:out", "Text_b", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.AreEqual("Text_b", Entry(asset, "Text_a").Next);
            Assert.AreEqual(2, asset.Nodes.Count);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_EventThroughBridge_IsAttachedToTheOwner()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f);
            AddNode("Bridge_1", BridgeNode.TYPE_ID, 100f);
            AddNode("Event_door", EventNode.TYPE_ID, 200f);
            Connect("Text_a", PortIds.ON_START, "Bridge_1", "n:in", PortKind.Event);
            Connect("Bridge_1", "s:out", "Event_door", PortIds.ATTACH, PortKind.Event);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            CollectionAssert.AreEqual(new[] { "Event_door" }, Entry(asset, "Text_a").OnStart);
            Assert.AreEqual(1, asset.Nodes.Count);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_BridgeWithoutOutgoingLink_ExportsNoLink()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f);
            AddNode("Bridge_1", BridgeNode.TYPE_ID, 100f);
            Connect("Text_a", PortIds.EXIT, "Bridge_1", "w:in", PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.IsEmpty(Entry(asset, "Text_a").Next);
            Assert.AreEqual(1, asset.Nodes.Count);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_Start_IsNodeWithoutIncomingFlow()
        {
            // The target is placed first by position, so only the incoming-link rule can pick the right start.
            AddNode("Text_target", TextNode.TYPE_ID, 0f);
            AddNode("Text_first", TextNode.TYPE_ID, 500f);
            Connect("Text_first", PortIds.EXIT, "Text_target", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.AreEqual("Text_first", asset.Start);
            Assert.AreEqual("Text_first", asset.GetStartNode().Id);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_FlowLoop_StartsWithFirstNodeByPosition()
        {
            AddNode("Text_right", TextNode.TYPE_ID, 300f);
            AddNode("Text_left", TextNode.TYPE_ID, 0f);
            Connect("Text_left", PortIds.EXIT, "Text_right", PortIds.ENTER, PortKind.Flow);
            Connect("Text_right", PortIds.EXIT, "Text_left", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.AreEqual("Text_left", asset.Start);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_Events_ExportedOnOwnerAndOnceInAssetList()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f);
            AddNode("Event_door", EventNode.TYPE_ID, 0f);
            AddNode("Event_music", EventNode.TYPE_ID, 0f);
            AddNode("Event_end", EventNode.TYPE_ID, 0f);

            // Two events on OnStart (the port accepts several), one on OnEnd. The same event may serve two owners.
            Connect("Text_a", PortIds.ON_START, "Event_door", PortIds.ATTACH, PortKind.Event);
            Connect("Text_a", PortIds.ON_START, "Event_music", PortIds.ATTACH, PortKind.Event);
            Connect("Text_a", PortIds.ON_END, "Event_end", PortIds.ATTACH, PortKind.Event);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            DialogueNodeEntry entry = Entry(asset, "Text_a");
            CollectionAssert.AreEqual(new[] { "Event_door", "Event_music" }, entry.OnStart);
            CollectionAssert.AreEqual(new[] { "Event_end" }, entry.OnEnd);

            Assert.AreEqual(1, asset.Nodes.Count, "Event nodes are not dialogue nodes.");
            CollectionAssert.AreEquivalent(new[] { "Event_door", "Event_music", "Event_end" }, asset.Events.Select(e => e.Id));
            Assert.IsNotNull(asset.GetEvent("Event_door"));

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_Choice_ExportsChoicesConditionsAndFallback()
        {
            NodeData choiceNode = AddNode("Choice_1", ChoiceNode.TYPE_ID, 0f);
            AddChoice(choiceNode, "c1", "Buy sword");
            AddChoice(choiceNode, "c2", "Leave");

            AddNode("Text_buy", TextNode.TYPE_ID, 200f);
            AddNode("Text_end", TextNode.TYPE_ID, 300f);
            AddNode("Cond_gold", ConditionNode.TYPE_ID, 0f);

            Connect("Choice_1", PortIds.ChoiceExit("c1"), "Text_buy", PortIds.ENTER, PortKind.Flow);
            Connect("Choice_1", PortIds.ChoiceExit("c2"), "Text_end", PortIds.ENTER, PortKind.Flow);
            Connect("Choice_1", PortIds.FALLBACK, "Text_end", PortIds.ENTER, PortKind.Flow);
            Connect("Cond_gold", PortIds.ATTACH, "Choice_1", PortIds.ChoiceCondition("c1"), PortKind.Condition);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            DialogueNodeEntry entry = Entry(asset, "Choice_1");
            Assert.AreEqual(2, entry.Choices.Count);
            Assert.AreEqual("Buy sword", entry.Choices[0].Text);
            Assert.AreEqual("Cond_gold", entry.Choices[0].Condition);
            Assert.AreEqual("Text_buy", entry.Choices[0].Next);
            Assert.AreEqual("Leave", entry.Choices[1].Text);
            Assert.IsEmpty(entry.Choices[1].Condition);
            Assert.AreEqual("Text_end", entry.Choices[1].Next);
            Assert.AreEqual("Text_end", entry.Fallback);

            Assert.AreEqual(3, asset.Nodes.Count, "Condition nodes are not dialogue nodes.");
            CollectionAssert.AreEqual(new[] { "Cond_gold" }, asset.Conditions.Select(c => c.Id));
            Assert.AreEqual("Choice_1", asset.Start);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_ChoiceWithoutNext_ExportsEmptyTarget()
        {
            NodeData choiceNode = AddNode("Choice_1", ChoiceNode.TYPE_ID);
            AddChoice(choiceNode, "c1", "Only choice");

            DialogueGraphAsset asset = null;
            Assert.DoesNotThrow(() => asset = DSGraphExporter.Build(_graph));

            Assert.IsEmpty(Entry(asset, "Choice_1").Choices[0].Next);
            Assert.IsEmpty(Entry(asset, "Choice_1").Fallback);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_CustomNode_ExportsLinksAndOwnData()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f);
            AddNode("Example_1", ExampleCustomNode.TYPE_ID, 100f, "My note");
            AddNode("Text_b", TextNode.TYPE_ID, 200f);

            Connect("Text_a", PortIds.EXIT, "Example_1", PortIds.ENTER, PortKind.Flow);
            Connect("Example_1", PortIds.EXIT, "Text_b", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            DialogueNodeEntry custom = Entry(asset, "Example_1");
            Assert.AreEqual("Example", custom.Type);
            Assert.AreEqual("My note", custom.Text, "The node compiler adds the node's own data.");
            Assert.AreEqual(1, custom.Links.Count);
            Assert.AreEqual(PortIds.EXIT, custom.Links[0].Port);
            Assert.AreEqual("Text_b", custom.Links[0].Target);
            Assert.AreEqual("Text_b", custom.GetNextId());
            Assert.AreEqual("Example_1", Entry(asset, "Text_a").Next);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_Groups_ExportTitleAndNodeIds()
        {
            AddNode("Text_a", TextNode.TYPE_ID).SetGroupId("g1");
            AddNode("Event_x", EventNode.TYPE_ID).SetGroupId("g1");

            var group = new DSGroupData("Intro", Vector2.zero);
            group.SetId("g1");
            group.AddNodeId("Text_a");
            group.AddNodeId("Event_x");
            _graph.AddGroup(group);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            Assert.AreEqual("Intro", Entry(asset, "Text_a").Group);
            Assert.AreEqual(1, asset.Groups.Count);
            Assert.AreEqual("Intro", asset.Groups[0].Title);
            CollectionAssert.AreEqual(new[] { "Text_a" }, asset.Groups[0].NodeIds);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_EmptyGraph_ExportsWithoutErrors()
        {
            DialogueGraphAsset asset = null;
            Assert.DoesNotThrow(() => asset = DSGraphExporter.Build(_graph));

            Assert.IsEmpty(asset.Nodes);
            Assert.IsEmpty(asset.Start);
            Assert.IsNull(asset.GetStartNode());
            Assert.IsEmpty(asset.Overview);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Build_Overview_MentionsEveryNodeId()
        {
            NodeData choiceNode = AddNode("Choice_1", ChoiceNode.TYPE_ID, 100f);
            AddChoice(choiceNode, "c1", "Yes");
            AddNode("Text_a", TextNode.TYPE_ID, 0f, "Welcome, traveller");
            AddNode("Example_1", ExampleCustomNode.TYPE_ID, 200f, "note");
            AddNode("Event_door", EventNode.TYPE_ID);

            Connect("Text_a", PortIds.EXIT, "Choice_1", PortIds.ENTER, PortKind.Flow);
            Connect("Text_a", PortIds.ON_START, "Event_door", PortIds.ATTACH, PortKind.Event);
            Connect("Choice_1", PortIds.ChoiceExit("c1"), "Example_1", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset asset = DSGraphExporter.Build(_graph);

            foreach (string id in new[] { "Choice_1", "Text_a", "Example_1", "Event_door" })
                StringAssert.Contains(id, asset.Overview);

            StringAssert.Contains("\"Welcome, traveller\" -> Choice_1", asset.Overview);
            StringAssert.Contains("OnStart: Event_door", asset.Overview);
            StringAssert.Contains("1. \"Yes\" -> Example_1", asset.Overview);

            Object.DestroyImmediate(asset);
        }

        [Test]
        public void Export_WritesOneAssetAndUpdatesItInPlace()
        {
            AddNode("Text_a", TextNode.TYPE_ID, 0f, "First");
            AddNode("Text_b", TextNode.TYPE_ID, 100f, "Second");
            Connect("Text_a", PortIds.EXIT, "Text_b", PortIds.ENTER, PortKind.Flow);

            DialogueGraphAsset first = DSGraphExporter.Export(_graph, _config);

            Assert.IsNotNull(first);
            string path = AssetDatabase.GetAssetPath(first);
            Assert.AreEqual(TEST_FOLDER + "/Dialogues/ExportTestGraph.asset", path);
            Assert.AreEqual(2, first.Nodes.Count);

            string guid = AssetDatabase.AssetPathToGUID(path);

            _graph.RemoveNode("Text_b");
            _graph.GetNode("Text_a").SetText("Changed");

            DialogueGraphAsset second = DSGraphExporter.Export(_graph, _config);

            Assert.AreEqual(path, AssetDatabase.GetAssetPath(second));
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path), "Re-export keeps the asset GUID.");
            Assert.AreSame(first, second, "Re-export updates the same object.");
            Assert.AreEqual(1, second.Nodes.Count, "Removed nodes disappear from the asset.");
            Assert.AreEqual("Changed", second.Nodes[0].Text);
            Assert.IsEmpty(second.Nodes[0].Next);
        }

        [Test]
        public void Export_KeepsDerivedEventTypes()
        {
            // SerializeReference keeps derived events when the asset is copied in place.
            var asset = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            asset.Events.Add(new TestEvent { Id = "Event_custom", Volume = 0.5f });

            var copy = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            EditorUtility.CopySerialized(asset, copy);

            Assert.IsInstanceOf<TestEvent>(copy.Events[0]);
            Assert.AreEqual(0.5f, ((TestEvent)copy.Events[0]).Volume);

            Object.DestroyImmediate(asset);
            Object.DestroyImmediate(copy);
        }

        [System.Serializable]
        private class TestEvent : DialogueEventBase
        {
            public float Volume;
        }
    }
}
