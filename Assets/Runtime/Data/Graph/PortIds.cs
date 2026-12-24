namespace AnimaForge.Dialogues.Runtime.Data
{
    /// <summary>
    /// Port id conventions shared by the built-in nodes. Custom nodes may use any id that is unique per node.
    /// </summary>
    public static class PortIds
    {
        public const string ENTER = "enter";
        public const string EXIT = "exit";
        public const string FALLBACK = "fallback";
        public const string ON_START = "onStart";
        public const string ON_END = "onEnd";
        public const string ATTACH = "attach";

        public static string ChoiceExit(string choiceId) => $"choice:{choiceId}:exit";
        public static string ChoiceCondition(string choiceId) => $"choice:{choiceId}:condition";
    }
}
