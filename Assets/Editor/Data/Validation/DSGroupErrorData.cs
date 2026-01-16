using System.Collections.Generic;

namespace Soulpace.Dialogues.Editor.Data.Validation
{
    using Elements;
    
    public class DSGroupErrorData
    {
        public DSErrorData ErrorData { get; set; } = new ();
        public List<DSGroup> Groups { get; set; } = new ();
    }
}
