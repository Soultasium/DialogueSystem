using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AnimaForge.Dialogues.Tests.Editor
{
    /// <summary>
    /// Node compiler handling. Connections, events and bridges are covered by <see cref="DSGraphExporterTests"/>.
    /// </summary>
    [TestFixture]
    public class DialogueGraphCompilerTests
    {
        private DSDialogueGraphData _graph;

        [SetUp]
        public void SetUp()
        {
            _graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            _graph.Initialize("CompilerTestGraph");

            var node = new NodeData("Custom_1", "Custom", Vector2.zero);
            node.SetText("payload");
            _graph.AddNode(node);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_graph);

        private DialogueNodeEntry Compile(params IDialogueNodeCompiler[] nodeCompilers)
        {
            DialogueGraphAsset asset = new DialogueGraphCompiler(nodeCompilers).Compile(_graph);
            DialogueNodeEntry entry = asset.GetNode("Custom_1");
            Object.DestroyImmediate(asset);
            return entry;
        }

        [Test]
        public void Compile_CustomNodeWithoutCompiler_KeepsNodeWithoutData()
        {
            DialogueNodeEntry entry = Compile();

            Assert.AreEqual("Custom", entry.Type);
            Assert.IsNull(entry.Text);
        }

        [Test]
        public void Compile_CustomNode_UsesTheCompilerOfItsType()
        {
            DialogueNodeEntry entry = Compile(new FakeCompiler("Other", "wrong"), new FakeCompiler("Custom", "right"));

            Assert.AreEqual("right:payload", entry.Text);
        }

        [Test]
        public void Compile_TwoCompilersForOneType_KeepsTheFirst()
        {
            LogAssert.Expect(LogType.Error, "Two node compilers handle the type 'Custom'. FakeCompiler is ignored.");

            DialogueNodeEntry entry = Compile(new FakeCompiler("Custom", "first"), new FakeCompiler("Custom", "second"));

            Assert.AreEqual("first:payload", entry.Text);
        }

        [Test]
        public void Compile_ThrowingCompiler_WarnsAndKeepsTheNode()
        {
            LogAssert.Expect(LogType.Warning, "Node 'Custom_1' (Custom) could not add its own data: broken");

            Assert.IsNotNull(Compile(new FakeCompiler("Custom", null)));
        }

        // Has no parameterless constructor, so the editor's exporter does not pick it up.
        private class FakeCompiler : IDialogueNodeCompiler
        {
            private readonly string _prefix;

            public FakeCompiler(string typeId, string prefix)
            {
                TypeId = typeId;
                _prefix = prefix;
            }

            public string TypeId { get; }

            public void Compile(NodeData node, DialogueNodeEntry entry)
            {
                if (_prefix == null)
                    throw new System.InvalidOperationException("broken");

                entry.Text = $"{_prefix}:{node.Text}";
            }
        }
    }
}
