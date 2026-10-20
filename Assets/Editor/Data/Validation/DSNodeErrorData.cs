using System.Collections.Generic;

namespace Soulpace.Dialogues.Editor.Data.Validation
{
    using Elements;
    
    public class DSNodeErrorData
    {
        public DSErrorData ErrorData { get; set; } = new ();
        public List<NodeBase> Nodes { get; set; } = new ();
    }
}
