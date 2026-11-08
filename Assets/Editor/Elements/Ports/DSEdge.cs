using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Elements.Ports
{
    /// <summary>
    /// The edge used by every dialogue port. It looks and behaves like Unity's <see cref="Edge"/>, except that
    /// a link attached to a <c>BridgeNode</c> corner leaves that corner in the corner's own direction
    /// (up from the top corner, left from the left corner, ...). Unity's default control always leaves an
    /// output to the right (or down) and enters an input from the left (or top), which looks wrong on a bridge.
    /// </summary>
    public class DSEdge : Edge
    {
        private const float END_POINT_RADIUS = 4f;
        private const float INTERCEPT_WIDTH = 6f;

        protected override EdgeControl CreateEdgeControl() => new DSEdgeControl
        {
            capRadius = END_POINT_RADIUS,
            interceptWidth = INTERCEPT_WIDTH
        };

        public override void OnPortChanged(bool isInput)
        {
            base.OnPortChanged(isInput);

            if (edgeControl is DSEdgeControl control)
                control.SetDirections(PortDirections.Outward(output), PortDirections.Outward(input));
        }
    }

    /// <summary>
    /// Edge control that starts the curve of each end along a given direction instead of the fixed
    /// right/down (output) and left/up (input) of Unity's <see cref="EdgeControl"/>.
    /// </summary>
    public class DSEdgeControl : EdgeControl
    {
        // Same constants as the private ones in EdgeControl (k_EdgeLengthFromPort + k_EdgeTurnDiameter, k_EdgeTurnDiameter).
        private const float EDGE_LENGTH_FROM_PORT = 12f;
        private const float EDGE_TURN_DIAMETER = 16f;

        private Vector2? _outputDirection;
        private Vector2? _inputDirection;

        /// <summary>
        /// Sets the direction each end points away from its port. Null keeps Unity's default for that end.
        /// </summary>
        public void SetDirections(Vector2? outputDirection, Vector2? inputDirection)
        {
            if (_outputDirection == outputDirection && _inputDirection == inputDirection)
                return;

            _outputDirection = outputDirection;
            _inputDirection = inputDirection;
            PointsChanged();
        }

        protected override void ComputeControlPoints()
        {
            // The base call fills the array with Unity's default tangents (only when something changed).
            base.ComputeControlPoints();

            Vector2[] points = controlPoints;
            if (points == null || points.Length != 4)
                return;

            if (!_outputDirection.HasValue && !_inputDirection.HasValue)
                return;

            float offset = EDGE_LENGTH_FROM_PORT + EDGE_TURN_DIAMETER;
            offset = Mathf.Min(offset, (to - from).magnitude * 2f);
            offset = Mathf.Max(offset, EDGE_TURN_DIAMETER);

            if (_outputDirection.HasValue)
                points[1] = from + _outputDirection.Value * offset;

            if (_inputDirection.HasValue)
                points[2] = to + _inputDirection.Value * offset;
        }
    }

    /// <summary>
    /// Direction a link leaves a port, in UI Toolkit coordinates (y points down).
    /// </summary>
    internal static class PortDirections
    {
        /// <summary>
        /// Returns the direction away from a bridge corner port, or null for every other port
        /// (Unity's default tangent is used there).
        /// </summary>
        public static Vector2? Outward(Port port)
        {
            if (port == null)
                return null;

            // Side ports of attachment nodes (Event node): the link leaves away from the node edge.
            if (port.ClassListContains("ds-node__port-right"))
                return Vector2.right;

            if (port.ClassListContains("ds-node__port-left"))
                return Vector2.left;

            if (!(port.userData is DSPortInfo info) || !info.IsBridge)
                return null;

            if (string.IsNullOrEmpty(info.Id))
                return null;

            switch (info.Id[0])
            {
                case 'n': return new Vector2(0f, -1f);
                case 's': return new Vector2(0f, 1f);
                case 'e': return Vector2.right;
                case 'w': return Vector2.left;
                default: return null;
            }
        }
    }
}
