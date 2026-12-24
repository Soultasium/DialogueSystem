using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using UnityEditor.Experimental.GraphView;
using AnimaForge.Dialogues.Runtime.Data;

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

        /// <summary>
        /// Saved-data version of the walk, used by the exporter. Every connection that ends in a bridge is
        /// followed to the real node behind it, so the result links real nodes directly and never mentions
        /// a bridge. Connections that start at a bridge, and chains that end nowhere, are dropped.
        /// </summary>
        public static List<DSConnectionData> ResolveConnections(IEnumerable<DSConnectionData> connections,
            Func<string, bool> isBridge)
        {
            List<DSConnectionData> all = connections.ToList();

            if (!all.Any(c => isBridge(c.SourceNodeId) || isBridge(c.TargetNodeId)))
                return all;

            // A bridge passes one connection through, so it has one outgoing connection.
            Dictionary<string, DSConnectionData> leavingBridge = new Dictionary<string, DSConnectionData>();
            foreach (DSConnectionData connection in all.Where(c => isBridge(c.SourceNodeId)))
                leavingBridge[connection.SourceNodeId] = connection;

            List<DSConnectionData> result = new List<DSConnectionData>();

            foreach (DSConnectionData connection in all)
            {
                if (isBridge(connection.SourceNodeId))
                    continue;

                if (!isBridge(connection.TargetNodeId))
                {
                    result.Add(connection);
                    continue;
                }

                HashSet<string> visited = new HashSet<string>();
                string current = connection.TargetNodeId;

                while (visited.Add(current) && leavingBridge.TryGetValue(current, out DSConnectionData next))
                {
                    if (!isBridge(next.TargetNodeId))
                    {
                        result.Add(new DSConnectionData(connection.SourceNodeId, connection.SourcePortId,
                            next.TargetNodeId, next.TargetPortId, connection.Kind));
                        break;
                    }

                    current = next.TargetNodeId;
                }
            }

            return result;
        }
    }
}
