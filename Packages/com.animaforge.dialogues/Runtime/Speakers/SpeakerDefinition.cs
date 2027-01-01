using System;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    public enum SpeakerSide
    {
        Left,
        Right
    }

    /// <summary>
    /// How one speaker is shown. <see cref="Id"/> is the text written in a node's Speaker field.
    /// </summary>
    [Serializable]
    public class SpeakerDefinition
    {
        public string Id = string.Empty;

        [Tooltip("Name shown to the player. Empty: the id is shown.")]
        public string DisplayName = string.Empty;

        [Tooltip("Fully transparent: the database's default colour is used.")]
        public Color Color = Color.white;

        public SpeakerSide Side = SpeakerSide.Left;

        public bool IsPlayer;

        [Tooltip("Picture of the speaker. Optional.")]
        public Sprite Portrait;
    }
}
