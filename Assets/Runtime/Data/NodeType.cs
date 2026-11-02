namespace AnimaForge.Dialogues.Data
{
    /// <summary>
    /// The built-in node kinds. Custom nodes derived from NodeBase are identified by their string type id instead.
    /// </summary>
    public enum NodeType
    {
        Text,
        Event,
        Choice,
        Condition
    }
}
