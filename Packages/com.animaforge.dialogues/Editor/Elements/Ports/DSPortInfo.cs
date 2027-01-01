using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// Stored in <c>Port.userData</c> of every dialogue port. The id is unique within its node and is
    /// what saved connections refer to, so it must stay stable.
    /// </summary>
    public sealed class DSPortInfo
    {
        public string Id { get; }

        /// <summary>
        /// Kind of the port. For a bridge port it follows the bridge's connections, so read it through
        /// <see cref="BridgeResolver.GetEffectiveKind"/> when the port may belong to a bridge.
        /// </summary>
        public PortKind Kind { get; internal set; }

        /// <summary>
        /// True for the corner ports of a <c>BridgeNode</c>. Compatibility looks through them to the real
        /// ports at both ends of the bridge.
        /// </summary>
        public bool IsBridge { get; }

        public DSPortInfo(string id, PortKind kind, bool isBridge = false)
        {
            Id = id;
            Kind = kind;
            IsBridge = isBridge;
        }

        public override string ToString() => $"{Kind}:{Id}";
    }
}
