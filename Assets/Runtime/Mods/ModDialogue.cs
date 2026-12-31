using System.Collections.Generic;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// A dialogue read from a mod file.
    /// </summary>
    public class ModDialogue
    {
        /// <summary>The same name as a graph of the game replaces that graph.</summary>
        public string Name { get; }

        /// <summary>Where it came from, for messages.</summary>
        public string Source { get; }

        public DSDialogueGraphData Graph { get; }

        /// <summary>Speakers as this dialogue shows them.</summary>
        public IReadOnlyList<SpeakerOverride> Speakers { get; }

        public ModDialogue(string name, string source, DSDialogueGraphData graph,
            IReadOnlyList<SpeakerOverride> speakers)
        {
            Name = name;
            Source = source;
            Graph = graph;
            Speakers = speakers;
        }
    }
}
