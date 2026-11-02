namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// Stored in <c>Port.userData</c> of every dialogue port. The id is unique within its node and is
    /// what saved connections refer to, so it must stay stable.
    /// </summary>
    public sealed class DSPortInfo
    {
        public string Id { get; }
        public PortKind Kind { get; }

        public DSPortInfo(string id, PortKind kind)
        {
            Id = id;
            Kind = kind;
        }

        public override string ToString() => $"{Kind}:{Id}";
    }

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
