using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Developer settings of a dialogue presentation. Views that behave differently use their own asset.
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueViewConfig", menuName = "Dialogue System/View Config", order = 50)]
    public class DialogueViewConfig : ScriptableObject
    {
        [Header("Text appearing")]
        [Tooltip("Off: every line appears at once, whatever the player's setting.")]
        public bool TypingEnabled = true;

        [Tooltip("Characters per second until the player changes it in the settings.")]
        [Min(1f)] public float DefaultTextSpeed = 40f;

        [Tooltip("This speed or higher shows the whole line at once. It is the top of the player's slider.")]
        [Min(1f)] public float InstantTextSpeed = 120f;

        [Header("Typing sound")]
        public AudioClip TypingSound;

        [Range(0f, 1f)] public float TypingSoundVolume = 1f;

        [Min(1)] public int CharactersPerSound = 2;

        [Header("Skip")]
        [Tooltip("Lets the player hold the skip key to rush through lines. It stops at choices.")]
        public bool AllowSkip = true;

        [Tooltip("How long each line stays while skipping, in seconds. 0.1 is ten lines a second.")]
        [Min(0.02f)] public float SkipSecondsPerLine = 0.1f;

        [Header("Rewind")]
        [Tooltip("Lets the player scroll back through the dialogue. Not a player setting.")]
        public bool AllowRewind = true;
    }
}
