using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// A rhombus (diamond) with one port at each corner that only extends a connection:
    /// <c>A -&gt; Bridge -&gt; B</c> behaves exactly like <c>A -&gt; B</c>, and bridges can be chained.
    /// It carries no data and never appears in the exported asset.
    /// <list type="bullet">
    /// <item>It works for every port kind. The first connection fixes the kind and the corner dots take that
    /// kind's colour; an unconnected bridge is neutral gray.</item>
    /// <item>It accepts at most <see cref="MaxConnections"/> connections, one coming in and one going out.
    /// Once both are used, the free corners are greyed out and refuse links.</item>
    /// <item>Compatibility is checked end to end, see <see cref="PortCompatibility"/>.</item>
    /// </list>
    /// Unity ports have a fixed direction, so every corner holds an input and an output port on top of each
    /// other (ids <c>n:in</c> / <c>n:out</c>, ...). <see cref="RefreshBridgeState"/> shows only the halves that
    /// can currently be used, so a corner looks like one dot that works in either direction.
    /// </summary>
    [DialogueNode(TYPE_ID, "Dialogue Node/Bridge")]
    public sealed class BridgeNode : NodeBase
    {
        public const string TYPE_ID = NodeTypeIds.BRIDGE;
        public const int MaxConnections = 2;

        public const string DISABLED_CLASS = "ds-port--disabled";
        public const string HIDDEN_CLASS = "ds-port--hidden";
        public const string NEUTRAL_CLASS = "ds-port--neutral";

        private const string SELECTED_CLASS = "ds-bridge__diamond--selected";

        private static readonly string[] Corners = { "n", "e", "s", "w" };

        private static readonly string[] KindClasses =
        {
            "ds-port--flow", "ds-port--event", "ds-port--condition", NEUTRAL_CLASS
        };

        private static readonly CustomStyleProperty<Color> FillProperty = new CustomStyleProperty<Color>("--ds-bridge-fill");
        private static readonly CustomStyleProperty<Color> BorderProperty = new CustomStyleProperty<Color>("--ds-bridge-border");

        private readonly List<Port> _halves = new List<Port>();
        private VisualElement _diamond;

        // Fallbacks only, the real colours come from DSVariables.uss through the --ds-bridge-* variables.
        private Color _fill = new Color(0.2f, 0.2f, 0.22f);
        private Color _border = new Color(0.6f, 0.6f, 0.6f);

        public override string TypeId => TYPE_ID;

        protected override bool HasTitle => false;
        protected override bool IsResizable => false;
        protected override Vector2 DefaultSize => new Vector2(72f, 72f);
        protected override float MinWidth => 0f;
        protected override float MinHeight => 0f;

        /// <summary>
        /// Every corner port, input and output halves together.
        /// </summary>
        public IReadOnlyList<Port> Halves => _halves;

        /// <summary>
        /// Kind of the connections this bridge extends. Null while it is not connected to a real port.
        /// </summary>
        public PortKind? ActiveKind => BridgeResolver.FindKind(this);

        /// <summary>
        /// Number of edges attached to the bridge (at most <see cref="MaxConnections"/> in a valid graph).
        /// </summary>
        public int ConnectionCount => _halves.SelectMany(h => h.connections).Distinct().Count();

        public override void Initialize(GraphView graphView, Vector2 position)
        {
            base.Initialize(graphView, position);

            // A bridge has no content to fold.
            capabilities &= ~Capabilities.Collapsible;
        }

        public override void RefreshConnectionState() => RefreshBridgeState();

        public static string PortId(string corner, bool isInput) => $"{corner}:{(isInput ? "in" : "out")}";

        protected override void BuildPorts()
        {
            tooltip = ID;

            _diamond = new VisualElement();
            _diamond.AddToClassList("ds-bridge__diamond");
            _diamond.generateVisualContent += DrawDiamond;
            _diamond.RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
            _diamond.RegisterCallback<GeometryChangedEvent>(_ => _diamond.MarkDirtyRepaint());

            foreach (string corner in Corners)
            {
                // Input first, output on top: a corner you drag from creates an outgoing link.
                AddHalf(corner, Direction.Input);
                AddHalf(corner, Direction.Output);
            }

            // hierarchy.Add: the diamond must stay a direct child of the node, outside the hidden node chrome.
            hierarchy.Add(_diamond);

            RefreshBridgeState();
        }

        private void AddHalf(string corner, Direction direction)
        {
            string id = PortId(corner, direction == Direction.Input);
            // Top and bottom links leave vertically, left and right ones horizontally. The orientation must match
            // the direction of DSEdge's tangent, otherwise Unity's curve rounding gets confused.
            Orientation orientation = corner == "n" || corner == "s" ? Orientation.Vertical : Orientation.Horizontal;
            Port port = AddPort(id, PortKind.Flow, direction, Port.Capacity.Single, orientation);

            if (port == null)
                return;

            port.userData = new DSPortInfo(id, PortKind.Flow, true);
            port.AddToClassList("ds-bridge__port");
            port.AddToClassList($"ds-bridge__port--{corner}");

            _halves.Add(port);
            _diamond.Add(port);
        }

        /// <summary>
        /// Enforces the occupancy rules and updates the look. Call it after every edge change in the graph:
        /// <list type="bullet">
        /// <item>nothing connected: both halves of every corner are offered;</item>
        /// <item>one connection: occupied corners keep their connected half, free corners only offer the
        /// opposite direction;</item>
        /// <item>two connections: free corners are greyed out and refuse new links.</item>
        /// </list>
        /// </summary>
        public void RefreshBridgeState()
        {
            int connections = ConnectionCount;
            bool hasIncoming = _halves.Any(h => h.direction == Direction.Input && h.connected);
            bool hasOutgoing = _halves.Any(h => h.direction == Direction.Output && h.connected);

            foreach (string corner in Corners)
            {
                Port incoming = GetPort(PortId(corner, true));
                Port outgoing = GetPort(PortId(corner, false));

                if (incoming == null || outgoing == null)
                    continue;

                if (incoming.connected || outgoing.connected)
                {
                    // An occupied corner shows only the half that holds the link.
                    SetState(incoming, incoming.connected, true);
                    SetState(outgoing, outgoing.connected, true);
                }
                else if (connections >= MaxConnections)
                {
                    SetState(incoming, true, false);
                    SetState(outgoing, true, false);
                }
                else if (hasIncoming)
                {
                    SetState(incoming, false, false);
                    SetState(outgoing, true, true);
                }
                else if (hasOutgoing)
                {
                    SetState(incoming, true, true);
                    SetState(outgoing, false, false);
                }
                else
                {
                    SetState(incoming, true, true);
                    SetState(outgoing, true, true);
                }
            }

            ApplyKind(ActiveKind);
        }

        private static void SetState(Port port, bool visible, bool enabled)
        {
            port.EnableInClassList(HIDDEN_CLASS, !visible);
            port.EnableInClassList(DISABLED_CLASS, visible && !enabled);
            port.SetEnabled(enabled);
        }

        private void ApplyKind(PortKind? kind)
        {
            string kindClass = kind.HasValue ? $"ds-port--{kind.Value.ToString().ToLowerInvariant()}" : NEUTRAL_CLASS;

            foreach (Port half in _halves)
            {
                foreach (string cls in KindClasses)
                    half.RemoveFromClassList(cls);

                half.AddToClassList(kindClass);

                if (kind.HasValue && half.userData is DSPortInfo info)
                    info.Kind = kind.Value;
            }
        }

        #region Diamond drawing

        // USS cannot draw a polygon, so the rhombus is painted here. Its colours come from USS variables.
        private void DrawDiamond(MeshGenerationContext context)
        {
            Rect rect = _diamond.contentRect;
            if (rect.width <= 2f || rect.height <= 2f)
                return;

            const float inset = 1f;
            Vector2 center = rect.center;

            Painter2D painter = context.painter2D;
            painter.lineWidth = 2f;
            painter.lineJoin = LineJoin.Round;
            painter.fillColor = _fill;
            painter.strokeColor = _border;

            painter.BeginPath();
            painter.MoveTo(new Vector2(center.x, rect.yMin + inset));
            painter.LineTo(new Vector2(rect.xMax - inset, center.y));
            painter.LineTo(new Vector2(center.x, rect.yMax - inset));
            painter.LineTo(new Vector2(rect.xMin + inset, center.y));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }

        private void OnStyleResolved(CustomStyleResolvedEvent evt)
        {
            if (evt.customStyle.TryGetValue(FillProperty, out Color fill))
                _fill = fill;

            if (evt.customStyle.TryGetValue(BorderProperty, out Color border))
                _border = border;

            _diamond.MarkDirtyRepaint();
        }

        public override void OnSelected()
        {
            base.OnSelected();
            _diamond?.AddToClassList(SELECTED_CLASS);
        }

        public override void OnUnselected()
        {
            base.OnUnselected();
            _diamond?.RemoveFromClassList(SELECTED_CLASS);
        }

        #endregion
    }
}
