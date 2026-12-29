using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Runtime.Samples
{
    /// <summary>
    /// Runtime half of the editor's <c>ExampleCustomNode</c>: puts the node's note into the compiled dialogue.
    /// </summary>
    public class ExampleNodeCompiler : IDialogueNodeCompiler
    {
        public const string NODE_TYPE_ID = "Example";

        public string TypeId => NODE_TYPE_ID;

        public void Compile(NodeData node, DialogueNodeEntry entry)
        {
            entry.Text = node.Text;
        }
    }
}
