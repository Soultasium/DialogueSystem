using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// The speakers a game knows in advance. Nodes may also name speakers that are not listed here;
    /// those are shown with <see cref="DefaultColor"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SpeakerDatabase", menuName = "Dialogue System/Speaker Database", order = 40)]
    public class SpeakerDatabase : ScriptableObject
    {
        public Color DefaultColor = Color.white;
        public List<SpeakerDefinition> Speakers = new List<SpeakerDefinition>();

#if UNITY_EDITOR
        /// <summary>
        /// Editor only: the speakers on offer may have changed, so open graphs redraw their Speaker fields.
        /// </summary>
        public static event Action Edited;

        public static void NotifyEdited() => Edited?.Invoke();

        private void OnValidate() => NotifyEdited();
#endif

        /// <summary>
        /// The entry of <see cref="Speakers"/> a node's speaker name refers to, or null.
        /// Matches like <see cref="SpeakerRegistry"/>.
        /// </summary>
        public SpeakerDefinition Find(string speakerId)
        {
            string id = speakerId?.Trim();

            return string.IsNullOrEmpty(id)
                ? null
                : Speakers.Find(s => string.Equals(s?.Id?.Trim(), id, StringComparison.OrdinalIgnoreCase));
        }
    }
}
