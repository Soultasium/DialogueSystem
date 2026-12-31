namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Input that does not come from clicking the view. Read once per <see cref="DialogueController.Tick"/>;
    /// each property tells what happened in this frame.
    /// </summary>
    public interface IDialogueInput
    {
        /// <summary>A key or button asked to go on.</summary>
        bool Advance { get; }

        /// <summary>True for as long as skipping is held.</summary>
        bool Skip { get; }

        /// <summary>The wheel was turned forward. Overflowing text under the pointer takes it first.</summary>
        bool WheelAdvance { get; }

        /// <summary>The wheel was turned back. Overflowing text under the pointer takes it first.</summary>
        bool Rewind { get; }

        /// <summary>Index of the choice picked by key, or -1.</summary>
        int ChoiceIndex { get; }
    }
}
