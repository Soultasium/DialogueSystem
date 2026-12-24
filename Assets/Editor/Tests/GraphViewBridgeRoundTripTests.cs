using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using NUnit.Framework;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;
using DSGraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class GraphViewBridgeRoundTripTests
    {
        private DSDialogueGraphData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            _data.Initialize("RoundTrip");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_data);
        }

        private static TextNode AddText(DSGraphView view, string id, string text, Vector2 position)
        {
            var node = (TextNode)view.CreateNode(TextNode.TYPE_ID, position, desiredId: id);
            node.Text = text;
            view.AddElement(node);
            return node;
        }

        private DSGraphView Reload()
        {
            var view = new DSGraphView(null);
            var bridge = new GraphViewBridge(view);
            bridge.Initialize(_data, null);
            bridge.LoadGraphToView();
            return view;
        }

        private static NodeBase FindNode(DSGraphView view, string id)
        {
            Assert.IsTrue(view.TryGetNode(id, out NodeBase node), $"Node '{id}' was not restored.");
            return node;
        }

        [Test]
        public void SaveLoad_RestoresNodesIdsAndText()
        {
            var view = new DSGraphView(null);
            var bridge = new GraphViewBridge(view);
            bridge.Initialize(_data, null);

            AddText(view, "Alpha", "Hello", new Vector2(10, 20));
            AddText(view, "Beta", "World", new Vector2(300, 40));

            bridge.SaveViewToGraph();

            Assert.AreEqual(DSDialogueGraphData.CURRENT_VERSION, _data.Version);
            Assert.AreEqual(2, _data.Nodes.Count);
            Assert.IsTrue(_data.Nodes.All(n => n.TypeId == TextNode.TYPE_ID));

            DSGraphView loaded = Reload();

            Assert.AreEqual(2, loaded.RegisteredNodeCount);
            var alpha = (TextNode)FindNode(loaded, "Alpha");
            var beta = (TextNode)FindNode(loaded, "Beta");

            Assert.AreEqual("Hello", alpha.Text);
            Assert.AreEqual("World", beta.Text);
        }

        [Test]
        public void SaveLoad_RestoresFlowConnectionByPortId()
        {
            var view = new DSGraphView(null);
            var bridge = new GraphViewBridge(view);
            bridge.Initialize(_data, null);

            TextNode alpha = AddText(view, "Alpha", "A", Vector2.zero);
            TextNode beta = AddText(view, "Beta", "B", Vector2.right * 400);

            view.AddElement(alpha.GetPort(PortIds.EXIT).ConnectTo(beta.GetPort(PortIds.ENTER)));

            bridge.SaveViewToGraph();

            Assert.AreEqual(1, _data.Connections.Count);
            DSConnectionData saved = _data.Connections[0];
            Assert.AreEqual("Alpha", saved.SourceNodeId);
            Assert.AreEqual(PortIds.EXIT, saved.SourcePortId);
            Assert.AreEqual("Beta", saved.TargetNodeId);
            Assert.AreEqual(PortIds.ENTER, saved.TargetPortId);
            Assert.AreEqual(PortKind.Flow, saved.Kind);

            DSGraphView loaded = Reload();

            var edges = loaded.edges.ToList();
            Assert.AreEqual(1, edges.Count);
            Assert.AreEqual("Alpha", ((NodeBase)edges[0].output.node).ID);
            Assert.AreEqual(PortIds.EXIT, ((DSPortInfo)edges[0].output.userData).Id);
            Assert.AreEqual("Beta", ((NodeBase)edges[0].input.node).ID);
            Assert.AreEqual(PortIds.ENTER, ((DSPortInfo)edges[0].input.userData).Id);
        }

        [Test]
        public void SaveLoad_RestoresGroupMembership()
        {
            var view = new DSGraphView(null);
            var bridge = new GraphViewBridge(view);
            bridge.Initialize(_data, null);

            TextNode inside = AddText(view, "Inside", "in", Vector2.zero);
            AddText(view, "Outside", "out", Vector2.right * 500);

            view.ClearSelection();
            view.AddToSelection(inside);
            view.CreateGroup("Group", Vector2.zero);

            bridge.SaveViewToGraph();

            DSGraphView loaded = Reload();

            Assert.IsNotNull(FindNode(loaded, "Inside").Group);
            Assert.AreEqual("Group", FindNode(loaded, "Inside").Group.title);
            Assert.IsNull(FindNode(loaded, "Outside").Group);
        }

        [Test]
        public void SaveLoad_RestoresCustomSize()
        {
            var nodeData = new NodeData("Sized", TextNode.TYPE_ID, Vector2.zero);
            nodeData.SetCustomSize(new Vector2(520, 310));
            _data.AddNode(nodeData);

            DSGraphView loaded = Reload();
            var node = FindNode(loaded, "Sized");

            Assert.AreEqual(520f, node.style.width.value.value);
            Assert.AreEqual(310f, node.style.height.value.value);

            // Saving again keeps the size.
            var bridge = new GraphViewBridge(loaded);
            bridge.Initialize(_data, null);
            bridge.SaveViewToGraph();

            Assert.AreEqual(new Vector2(520, 310), _data.Nodes[0].CustomSize);
        }

        [Test]
        public void Load_NodeWithoutTypeId_BecomesTextNode()
        {
            _data.AddNode(new NodeData { });
            _data.Nodes[0].SetId("Legacy");

            DSGraphView loaded = Reload();

            Assert.IsInstanceOf<TextNode>(FindNode(loaded, "Legacy"));
        }

        [Test]
        public void Load_ConnectionWithoutPortIds_IsSkipped()
        {
            var a = new NodeData("A", TextNode.TYPE_ID, Vector2.zero);
            var b = new NodeData("B", TextNode.TYPE_ID, Vector2.right * 400);
            _data.AddNode(a);
            _data.AddNode(b);

            var oldStyleConnection = new DSConnectionData();
            oldStyleConnection.SetSourceNodeId("A");
            oldStyleConnection.SetTargetNodeId("B");
            _data.AddConnection(oldStyleConnection);

            DSGraphView loaded = Reload();

            Assert.AreEqual(2, loaded.RegisteredNodeCount);
            Assert.AreEqual(0, loaded.edges.ToList().Count);
        }
    }
}
