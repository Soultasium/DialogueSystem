using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    /// <summary>
    /// A user-made node, to test that the editor and the compiler accept one. Hidden from the search window.
    /// </summary>
    [DialogueNode(TYPE_ID, "Tests/Note", Hidden = true)]
    public class TestNoteNode : NodeBase
    {
        public const string TYPE_ID = "TestNote";

        public string Note { get; set; } = string.Empty;

        protected override Vector2 DefaultSize => new Vector2(260f, 120f);

        protected override void BuildPorts()
        {
            AddFlowEnter();
            AddFlowExit();
        }

        public override NodeData ToData()
        {
            NodeData data = base.ToData();
            data.SetText(Note);
            return data;
        }

        public override void ApplyData(NodeData data)
        {
            base.ApplyData(data);
            Note = data.Text;
        }
    }

    public class TestNoteCompiler : IDialogueNodeCompiler
    {
        public string TypeId => TestNoteNode.TYPE_ID;

        public void Compile(NodeData node, DialogueNodeEntry entry) => entry.Text = node.Text;
    }
}
