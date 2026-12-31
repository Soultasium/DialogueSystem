using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Finds how to show a speaker named by a dialogue node. Ids are matched ignoring case and outer spaces.
    /// </summary>
    public class SpeakerRegistry
    {
        private readonly Dictionary<string, SpeakerDefinition> _speakers =
            new Dictionary<string, SpeakerDefinition>(StringComparer.OrdinalIgnoreCase);

        private readonly Color _defaultColor;

        /// <summary>
        /// The speaker marked as the player, or null. Choices are this speaker's turn.
        /// </summary>
        public SpeakerDefinition Player { get; }

        public SpeakerRegistry(SpeakerDatabase database = null)
        {
            _defaultColor = database != null ? database.DefaultColor : Color.white;

            if (database == null)
                return;

            foreach (SpeakerDefinition speaker in database.Speakers)
            {
                string id = speaker?.Id?.Trim();

                // The first entry of an id wins.
                if (string.IsNullOrEmpty(id) || _speakers.ContainsKey(id))
                    continue;

                SpeakerDefinition resolved = Create(id, speaker.DisplayName,
                    speaker.Color.a > 0f ? speaker.Color : _defaultColor, speaker.Side, speaker.IsPlayer);
                resolved.Portrait = speaker.Portrait;

                _speakers.Add(id, resolved);

                if (speaker.IsPlayer && Player == null)
                    Player = resolved;
            }
        }

        /// <summary>
        /// Never returns null: an unknown name gets the default colour on the left side, and an empty name gives
        /// a speaker with an empty <see cref="SpeakerDefinition.DisplayName"/>.
        /// </summary>
        public SpeakerDefinition Resolve(string speakerId)
        {
            string id = speakerId?.Trim() ?? string.Empty;

            return _speakers.TryGetValue(id, out SpeakerDefinition speaker)
                ? speaker
                : Create(id, id, _defaultColor, SpeakerSide.Left, false);
        }

        // A copy, so a view cannot change the database asset by accident.
        private static SpeakerDefinition Create(string id, string displayName, Color color, SpeakerSide side,
            bool isPlayer) =>
            new SpeakerDefinition
            {
                Id = id,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName,
                Color = color,
                Side = side,
                IsPlayer = isPlayer
            };
    }
}
