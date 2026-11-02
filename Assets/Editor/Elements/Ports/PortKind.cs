namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// What a port carries. Ports only connect to ports of the same kind.
    /// </summary>
    public enum PortKind
    {
        /// <summary>Dialogue flow: Enter / Exit / Fallback and choice exits.</summary>
        Flow,

        /// <summary>Event attachment: node OnStart / OnEnd slots and the EventNode port.</summary>
        Event,

        /// <summary>Condition attachment: choice condition slots and the ConditionNode port.</summary>
        Condition
    }
}
