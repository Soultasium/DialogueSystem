using System;
using UnityEngine.Scripting.APIUpdating;

namespace AnimaForge.Dialogues.Runtime.Data
{
    /// <summary>
    /// A condition attached to the Condition port of a choice. Its <see cref="Id"/> is the ID of the
    /// ConditionNode in the graph. Whether a choice is displayed is decided by a later system, not by the graph.
    /// <para>
    /// Derive from this class to carry your own data. The class must be <c>[Serializable]</c>.
    /// </para>
    /// </summary>
    [Serializable]
    [MovedFrom(false, sourceAssembly: "Assembly-CSharp")]
    public class DialogueConditionBase
    {
        public string Id;
    }
}
