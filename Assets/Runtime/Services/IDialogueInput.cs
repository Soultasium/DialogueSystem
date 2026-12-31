namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Input that does not come from clicking the view. Read once per <see cref="DialogueController.Tick"/>;
    /// each property tells what happened in this frame.
    /// </summary>
    public interface IDialogueInput
    {
        bool Advance { get; }
        bool Rewind { get; }

        /// <summary>Index of the choice picked by key, or -1.</summary>
        int ChoiceIndex { get; }
    }
}
