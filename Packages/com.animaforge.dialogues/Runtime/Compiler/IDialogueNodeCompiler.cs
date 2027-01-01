using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Adds the data of one custom node type to the compiled dialogue. Pass implementations to the
    /// <see cref="DialogueGraphCompiler"/> constructor.
    /// <para>
    /// Only needed for nodes that carry data: Id, Type, Group, events and flow links are compiled for every node.
    /// The editor's Export button finds implementations with a parameterless constructor by itself.
    /// </para>
    /// </summary>
    public interface IDialogueNodeCompiler
    {
        /// <summary>
        /// Type id of the node this compiler handles, as saved in <see cref="NodeData.TypeId"/>.
        /// </summary>
        string TypeId { get; }

        void Compile(NodeData node, DialogueNodeEntry entry);
    }
}
