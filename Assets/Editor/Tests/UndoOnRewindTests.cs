using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class UndoOnRewindTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void UndoOnRewind_SurvivesNodeRoundTripCloneAndCompile(bool undo)
        {
            var data = new NodeData("Event_bg", NodeTypeIds.EVENT, Vector2.zero);
            data.SetUndoOnRewind(undo);

            NodeBase node = NodeRegistry.Create(NodeTypeIds.EVENT);
            node.Initialize(null, Vector2.zero);
            node.Draw();
            node.ApplyData(data);

            Assert.AreEqual(undo, node.Q<Toggle>(className: "ds-node__undo-toggle").value);

            NodeData saved = node.ToData().Clone();
            saved.SetId("Event_bg"); // the graph view assigns ids, and there is none here

            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize("UndoGraph");
            graph.AddNode(saved);

            DialogueGraphAsset compiled = new DialogueGraphCompiler().Compile(graph);

            Assert.AreEqual(undo, compiled.GetEvent("Event_bg").UndoOnRewind);

            Object.DestroyImmediate(compiled);
            Object.DestroyImmediate(graph);
        }
    }
}
