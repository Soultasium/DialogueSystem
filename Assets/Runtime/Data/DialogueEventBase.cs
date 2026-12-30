using System;
using UnityEngine.Scripting.APIUpdating;

namespace AnimaForge.Dialogues.Runtime.Data
{
    /// <summary>
    /// An event attached to the OnStart or OnEnd port of a dialogue node. Its <see cref="Id"/> is the ID of the
    /// EventNode in the graph, so a game system can recognise it and run its own behaviour.
    /// <para>
    /// Derive from this class to carry your own data. The class must be <c>[Serializable]</c>.
    /// The exported <see cref="DialogueGraphAsset"/> stores events polymorphically, so derived fields survive.
    /// </para>
    /// </summary>
    [Serializable]
    [MovedFrom(false, sourceAssembly: "Assembly-CSharp")]
    public class DialogueEventBase
    {
        public string Id;

        /// <summary>
        /// True for events that rewinding can take back, such as a background change: they are reverted, and fire
        /// again when the dialogue reaches them again. Otherwise the event stays done: it is neither reverted nor
        /// repeated, so something like a reward is given only once.
        /// </summary>
        public bool UndoOnRewind;
    }
}
