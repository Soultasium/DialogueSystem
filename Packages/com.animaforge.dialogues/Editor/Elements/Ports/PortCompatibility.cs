using AnimaForge.Dialogues.Editor.Elements.Nodes;
using UnityEditor.Experimental.GraphView;

namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// Decides whether two ports may be connected.
    /// A node can only be connected through ports it declares, so a node without a Flow port can never
    /// receive flow, while any node that declares Flow Enter/Exit ports plugs into Text/Choice flow.
    /// <para>
    /// A <see cref="BridgeNode"/> only extends a connection, so a bridge port is judged by the real ports
    /// behind its bridge: the whole chain from the upstream output to the downstream input must be compatible.
    /// </para>
    /// </summary>
    public static class PortCompatibility
    {
        public static bool AreCompatible(Port a, Port b)
        {
            if (a == null || b == null || a == b)
                return false;

            if (a.node == b.node)
                return false;

            if (a.direction == b.direction)
                return false;

            if (a.userData is not DSPortInfo infoA || b.userData is not DSPortInfo infoB)
                return false;

            if (!infoA.IsBridge && !infoB.IsBridge)
                return AreRealPortsCompatible(a, b);

            return AreCompatibleThroughBridge(a, b);
        }

        /// <summary>
        /// Kind, "different node" and each node's own <see cref="NodeBase.CanConnect"/> rule, for two
        /// real (non-bridge) ports of opposite direction.
        /// </summary>
        private static bool AreRealPortsCompatible(Port a, Port b)
        {
            if (a == b || a.node == b.node || a.direction == b.direction)
                return false;

            if (a.userData is not DSPortInfo infoA || b.userData is not DSPortInfo infoB)
                return false;

            if (infoA.Kind != infoB.Kind)
                return false;

            // Both ends may refuse a partner.
            if (a.node is NodeBase nodeA && !nodeA.CanConnect(infoA, b))
                return false;

            if (b.node is NodeBase nodeB && !nodeB.CanConnect(infoB, a))
                return false;

            return true;
        }

        private static bool AreCompatibleThroughBridge(Port a, Port b)
        {
            // A disabled or hidden bridge corner refuses new links.
            if (!IsAvailable(a) || !IsAvailable(b))
                return false;

            Port output = a.direction == Direction.Output ? a : b;
            Port input = output == a ? b : a;

            // A bridge that already knows its kind only extends that kind. An unconnected bridge has no kind
            // yet and adopts the one it is connected to, so only two known kinds can clash here.
            if (BridgeKindIsKnown(output) && BridgeKindIsKnown(input) &&
                BridgeResolver.GetEffectiveKind(output) != BridgeResolver.GetEffectiveKind(input))
                return false;

            // The real endpoints on both sides must accept each other, end to end.
            foreach (Port upstream in BridgeResolver.FindEndpoints(output))
            {
                foreach (Port downstream in BridgeResolver.FindEndpoints(input))
                {
                    if (!AreRealPortsCompatible(upstream, downstream))
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// A real port always has a kind; a bridge port only has one once its bridge is connected to a real port.
        /// </summary>
        private static bool BridgeKindIsKnown(Port port) =>
            !BridgeResolver.IsBridgePort(port) ||
            (port.node is BridgeNode bridge && BridgeResolver.FindKind(bridge).HasValue);

        private static bool IsAvailable(Port port) =>
            !BridgeResolver.IsBridgePort(port) ||
            (!port.ClassListContains(BridgeNode.DISABLED_CLASS) && !port.ClassListContains(BridgeNode.HIDDEN_CLASS));
    }
}
