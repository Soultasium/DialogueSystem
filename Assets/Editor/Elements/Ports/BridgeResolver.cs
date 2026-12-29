using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor.Experimental.GraphView;

namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// Looks through <see cref="BridgeNode"/> chains to the real (non-bridge) ports behind them.
    /// A bridge is a pass-through: <c>A -&gt; Bridge -&gt; B</c> behaves exactly like <c>A -&gt; B</c>.
    /// Every walk tracks the bridges it already visited, so a loop of bridges cannot hang the editor.
    /// </summary>
    public static class BridgeResolver
    {
        public static bool IsBridgePort(Port port) => port?.userData is DSPortInfo { IsBridge: true };

        /// <summary>
        /// Kind of a port. A bridge port takes the kind of the real ports behind its bridge (or the kind it
        /// last had, while the bridge is not connected to anything).
        /// </summary>
        public static PortKind GetEffectiveKind(Port port)
        {
            if (port?.userData is not DSPortInfo info)
                return PortKind.Flow;

            if (info.IsBridge && port.node is BridgeNode bridge)
                return FindKind(bridge) ?? info.Kind;

            return info.Kind;
        }

        /// <summary>
        /// Kind of the bridge, taken from any real port it is (indirectly) connected to. Null while it is
        /// not connected to a real port.
        /// </summary>
        public static PortKind? FindKind(BridgeNode bridge)
        {
            Port real = FindUpstream(bridge).Concat(FindDownstream(bridge)).FirstOrDefault();
            return real?.userData is DSPortInfo info ? info.Kind : (PortKind?)null;
        }

        /// <summary>
        /// Real output ports that feed the bridge, following bridge chains.
        /// </summary>
        public static List<Port> FindUpstream(BridgeNode bridge)
        {
            List<Port> result = new List<Port>();
            Walk(bridge, Direction.Input, new HashSet<BridgeNode>(), result);
            return result;
        }

        /// <summary>
        /// Real input ports the bridge feeds, following bridge chains.
        /// </summary>
        public static List<Port> FindDownstream(BridgeNode bridge)
        {
            List<Port> result = new List<Port>();
            Walk(bridge, Direction.Output, new HashSet<BridgeNode>(), result);
            return result;
        }

        /// <summary>
        /// The real endpoints behind <paramref name="port"/> on the given side: the port itself when it is a
        /// real port, or the ports behind its bridge when it is a bridge port.
        /// </summary>
        public static List<Port> FindEndpoints(Port port)
        {
            if (!IsBridgePort(port))
                return new List<Port> { port };

            return port.node is BridgeNode bridge
                ? (port.direction == Direction.Output ? FindUpstream(bridge) : FindDownstream(bridge))
                : new List<Port>();
        }

        private static void Walk(BridgeNode bridge, Direction side, HashSet<BridgeNode> visited, List<Port> result)
        {
            if (!visited.Add(bridge))
                return;

            foreach (Port half in bridge.Halves.Where(h => h.direction == side))
            {
                foreach (Edge edge in half.connections)
                {
                    // Upstream: the edge's output port feeds our input half. Downstream: the reverse.
                    Port other = side == Direction.Input ? edge.output : edge.input;
                    if (other == null)
                        continue;

                    if (other.node is BridgeNode next && IsBridgePort(other))
                        Walk(next, side, visited, result);
                    else
                        result.Add(other);
                }
            }
        }
    }
}
