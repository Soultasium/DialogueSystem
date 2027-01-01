using System;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// Marks a <see cref="NodeBase"/> subclass as a node the dialogue editor offers in its search window.
    /// <see cref="NodeRegistry"/> finds every tagged class automatically, so no core code has to change.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class DialogueNodeAttribute : Attribute
    {
        /// <summary>
        /// Stable id of the node type. Saved with every node and used as the prefix of generated IDs.
        /// It also names the USS colour class <c>ds-node--&lt;typeId lower-case&gt;</c>.
        /// </summary>
        public string TypeId { get; }

        /// <summary>
        /// Path in the search window, for example <c>Dialogue Node/Text Node</c>. The last segment is the entry,
        /// the segments before it are groups.
        /// </summary>
        public string MenuPath { get; }

        /// <summary>
        /// Left out of the search window. Saved nodes of the type still load.
        /// </summary>
        public bool Hidden { get; set; }

        public DialogueNodeAttribute(string typeId, string menuPath)
        {
            TypeId = typeId;
            MenuPath = menuPath;
        }
    }
}
