using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Changes to one speaker, for one dialogue. What is left null keeps the value the speaker has.
    /// </summary>
    public class SpeakerOverride
    {
        public string Id;
        public string DisplayName;
        public Color? Color;
        public SpeakerSide? Side;
        public bool IsPlayer;
    }
}
