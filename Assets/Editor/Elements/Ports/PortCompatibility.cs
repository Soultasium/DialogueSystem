using AnimaForge.Dialogues.Editor.Elements.Nodes;
using UnityEditor.Experimental.GraphView;

namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// Decides whether two ports may be connected.
    /// A node can only be connected through ports it declares, so a node without a Flow port can never
    /// receive flow, while any node that declares Flow Enter/Exit ports plugs into Text/Choice flow.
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

            if (infoA.Kind != infoB.Kind)
                return false;

            // Both ends may refuse a partner.
            if (a.node is NodeBase nodeA && !nodeA.CanConnect(infoA, b))
                return false;

            if (b.node is NodeBase nodeB && !nodeB.CanConnect(infoB, a))
                return false;

            return true;
        }
    }
}
