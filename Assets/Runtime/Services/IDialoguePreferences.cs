namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// What the player chose in the game's settings.
    /// </summary>
    public interface IDialoguePreferences
    {
        /// <summary>Characters per second, or null while the player has not changed it.</summary>
        float? TextSpeed { get; set; }

        /// <summary>Keep the settings for the next time the game runs.</summary>
        void Save();
    }
}
