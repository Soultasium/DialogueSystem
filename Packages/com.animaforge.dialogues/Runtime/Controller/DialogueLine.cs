namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// One line as a view shows it.
    /// </summary>
    public class DialogueLine
    {
        public DialogueLine(int stepIndex, SpeakerDefinition speaker, string text, bool isAnswer = false)
        {
            StepIndex = stepIndex;
            Speaker = speaker;
            Text = text ?? string.Empty;
            IsAnswer = isAnswer;
        }

        /// <summary>
        /// Position on the way taken through the dialogue, see <see cref="DialogueRunner.StepIndex"/>.
        /// </summary>
        public int StepIndex { get; }

        /// <summary>
        /// Never null. Its display name is empty when the node names nobody.
        /// </summary>
        public SpeakerDefinition Speaker { get; }

        public string Text { get; }

        /// <summary>
        /// True for a picked choice.
        /// </summary>
        public bool IsAnswer { get; }
    }
}
