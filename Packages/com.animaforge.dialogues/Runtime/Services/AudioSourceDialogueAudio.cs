using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Plays dialogue sounds on the given source. Without a source it stays silent.
    /// </summary>
    public class AudioSourceDialogueAudio : IDialogueAudio
    {
        private readonly AudioSource _source;

        public AudioSourceDialogueAudio(AudioSource source)
        {
            _source = source;
        }

        public void PlayTypingSound(AudioClip clip, float volume)
        {
            if (_source != null && clip != null)
                _source.PlayOneShot(clip, volume);
        }
    }
}
