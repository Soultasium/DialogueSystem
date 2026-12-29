using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.UI;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Editor.Utilities.Extensions;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// Base class of every dialogue node. Owns everything shared between node types: the editable ID,
    /// the id-addressed port registry, the Enter/Exit and OnStart/OnEnd builders, resizing, the context
    /// menu and the save/load hooks.
    /// <para>
    /// To add a node type, derive from this class, tag it with <see cref="DialogueNodeAttribute"/>, declare
    /// ports in <see cref="BuildPorts"/> (for example <see cref="AddFlowEnter"/> / <see cref="AddFlowExit"/>) and
    /// add content in <see cref="BuildBody"/>. See <c>ExampleCustomNode</c> for a complete sample.
    /// </para>
    /// </summary>
    public abstract class NodeBase : Node
    {
        private const float DEFAULT_MIN_WIDTH = 200f;
        private const float MAX_WIDTH = 800f;
        private const float DEFAULT_MIN_HEIGHT = 150f;
        private const float MAX_HEIGHT = 800f;

        // ID field: width follows the text, with a few characters of room to keep typing.
        private const float ID_FIELD_MIN_WIDTH = 60f;
        private const float ID_FIELD_CHAR_WIDTH = 7.5f;
        private const int ID_FIELD_EXTRA_CHARS = 3;

        private readonly Dictionary<string, Port> _ports = new Dictionary<string, Port>();

        [System.Flags]
        private enum ResizeEdge
        {
            None = 0,
            Left = 1,
            Right = 2,
            Top = 4,
            Bottom = 8
        }

        private bool _isResizing;
        private const string SPEAKER_PRESET_CLASS = "ds-node__speaker-textfield--preset";

        private TextField _speakerField;
        private Button _speakerButton;
        private string _speakerTooltip;
        private Vector2 _resizeStartMouse;
        private Rect _resizeStartRect;
        private Vector2 _savedSize = new Vector2(350f, 400f);
        private bool _heightFollowsContent;

        protected GraphView GraphView;

        /// <summary>
        /// Human-readable node ID. Unique within the graph; assigned and renamed only through <see cref="Elements.GraphView"/>.
        /// </summary>
        public string ID { get; internal set; }

        /// <summary>
        /// Stable string that identifies the node type. Used as the ID prefix and saved with the node.
        /// By default it is the type id from the class's <see cref="DialogueNodeAttribute"/>, so a derived
        /// node does not have to override it.
        /// </summary>
        public virtual string TypeId => NodeRegistry.GetTypeId(GetType());

        public DSGroup Group { get; set; }

        /// <summary>
        /// Who speaks in this node. Saved for every node; shown by nodes that call <see cref="AddSpeakerField"/>.
        /// </summary>
        public string Speaker { get; set; } = string.Empty;

        /// <summary>
        /// Smallest height the user can resize the node to. Must fit the title, the port rows and every
        /// fixed-size section (such as the OnStart | OnEnd row), so those never get clipped.
        /// </summary>
        protected virtual float MinHeight => DEFAULT_MIN_HEIGHT;

        /// <summary>
        /// Smallest width the user can resize the node to.
        /// </summary>
        protected virtual float MinWidth => DEFAULT_MIN_WIDTH;

        /// <summary>
        /// Size of a freshly created node. Override it in a derived node, for example to make a node
        /// without content small.
        /// </summary>
        protected virtual Vector2 DefaultSize => new Vector2(350f, 400f);

        /// <summary>
        /// Whether the node shows the editable ID title bar. A node without one (for example the bridge)
        /// has no ID field; its ID is still generated and saved.
        /// </summary>
        protected virtual bool HasTitle => true;

        /// <summary>
        /// Whether the user can resize the node with the edge and corner handles.
        /// </summary>
        protected virtual bool IsResizable => true;

        /// <summary>
        /// Whether the user can change the node's height. A node whose height always fits its content (no
        /// content, or content that sizes itself) returns false, so only the width handles are offered.
        /// A derived node that adds content below the ports overrides this to return true.
        /// </summary>
        protected virtual bool IsVerticallyResizable => true;

        /// <summary>
        /// When true, the node has no fixed height: the layout sizes it to its content, so it grows and shrinks
        /// by itself when content is added, removed or wrapped. Use it together with <see cref="IsVerticallyResizable"/>
        /// returning false.
        /// </summary>
        protected virtual bool AutoHeight => false;

        /// <summary>
        /// True while the node's height is driven by its content and not by a size the user dragged.
        /// A derived node that measures its own content sets it and then calls <see cref="SetContentHeight"/>.
        /// The first manual vertical resize turns it off.
        /// </summary>
        protected bool HeightFollowsContent
        {
            get => _heightFollowsContent;
            set => _heightFollowsContent = value;
        }

        public IReadOnlyCollection<Port> Ports => _ports.Values;

        public override bool expanded
        {
            get => base.expanded;
            set
            {
                if (value && !base.expanded)
                {
                    style.width = _savedSize.x;
                    ApplyHeightStyle();
                }
                else if (!value && base.expanded)
                {
                    _savedSize = new Vector2(resolvedStyle.width, resolvedStyle.height);
                    style.height = StyleKeyword.Auto;
                    style.minHeight = StyleKeyword.Auto;
                }
                base.expanded = value;
            }
        }

        #region Lifecycle

        public virtual void Initialize(GraphView graphView, Vector2 position)
        {
            GraphView = graphView;
            _savedSize = DefaultSize;

            SetPosition(new Rect(position, _savedSize));
            style.width = _savedSize.x;
            ApplyHeightStyle();

            mainContainer.AddToClassList("ds-node__main-container");
            extensionContainer.AddToClassList("ds-node__extension-container");
            AddToClassList("ds-node");

            if (IsResizable)
                AddToClassList("ds-node--resizable");
            AddToClassList($"ds-node--{TypeId.ToLowerInvariant()}");
        }

        public void Draw()
        {
            if (HasTitle)
                DrawTitleContainer();

            BuildPorts();
            BuildBody();

            if (IsResizable)
                SetupResizeHandles();

            RefreshExpandedState();

            this.ExecuteOnceOnLayout(() => NodeStretchHelper.Apply(this));
        }

        /// <summary>
        /// Declare the node's ports (Enter/Exit and so on). Called after the title is drawn.
        /// </summary>
        protected abstract void BuildPorts();

        /// <summary>
        /// Add the node's content to the extension container. Called after <see cref="BuildPorts"/>.
        /// </summary>
        protected virtual void BuildBody() { }

        #endregion

        #region Save / Load

        /// <summary>
        /// Applies <see cref="MinHeight"/> to the node. Call after <see cref="MinHeight"/> changed.
        /// </summary>
        protected void ApplyMinHeight()
        {
            if (expanded && !AutoHeight)
                style.minHeight = MinHeight;
        }

        private void ApplyHeightStyle()
        {
            if (AutoHeight)
            {
                style.height = StyleKeyword.Auto;
                style.minHeight = StyleKeyword.Auto;
                return;
            }

            style.minHeight = MinHeight;
            style.height = _savedSize.y;
        }

        /// <summary>
        /// Tells the graph that the node's content changed, so it is marked as modified.
        /// </summary>
        protected void NotifyModified() => GraphView?.NotifyGraphModified();

        /// <summary>
        /// Sets the node height from its content. Does nothing once the user resized the node by hand.
        /// </summary>
        protected void SetContentHeight(float height)
        {
            if (!_heightFollowsContent || !expanded || AutoHeight)
                return;

            _savedSize.y = height;
            style.height = height;
        }

        public virtual NodeData ToData()
        {
            NodeData data = new NodeData(ID, TypeId, GetPosition().position);
            data.SetGroupId(Group?.ID);
            data.SetSpeaker(Speaker);
            Vector2 size = GetCurrentSize();

            // A height that only follows the content is not saved, so the node keeps fitting after a reload.
            if (_heightFollowsContent)
                size.y = 0f;

            data.SetCustomSize(size);
            return data;
        }

        public virtual void ApplyData(NodeData data)
        {
            Speaker = data.Speaker;
            _speakerField?.SetValueWithoutNotify(Speaker);
            RefreshSpeakerPreset();

            if (data.CustomSize.x > 0f)
            {
                _savedSize.x = data.CustomSize.x;
                style.width = _savedSize.x;
            }

            // A saved height means the user resized the node by hand. Nodes whose height fits their content
            // ignore it (graphs saved before the height was locked may still carry one).
            if (IsVerticallyResizable && data.CustomSize.y > 0f)
            {
                _savedSize.y = data.CustomSize.y;
                style.height = _savedSize.y;
                _heightFollowsContent = false;
            }
        }

        private Vector2 GetCurrentSize()
        {
            if (!expanded)
                return _savedSize;

            float width = resolvedStyle.width;
            float height = resolvedStyle.height;

            if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
                return _savedSize;

            return new Vector2(width, height);
        }

        #endregion

        #region Speaker

        /// <summary>
        /// Adds the Speaker row to the extension container: a free text field and a button that lists the
        /// speakers of the <see cref="SpeakerDatabase"/> set in the editor config.
        /// </summary>
        protected void AddSpeakerField(string tooltip = null)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("ds-node__speaker-row");

            _speakerField = DSElementUtilities.CreateTextField(Speaker, "Speaker", callback =>
            {
                Speaker = callback.newValue;
                RefreshSpeakerPreset();
                NotifyModified();
            });
            _speakerField.AddClasses("ds-node__textfield", "ds-node__speaker-textfield");
            _speakerTooltip = tooltip;
            row.Add(_speakerField);

            TextField field = _speakerField;
            Button pickButton = new Button(() =>
            {
                RefreshSpeakerPreset();
                SpeakerMenu.Show(speaker => field.value = speaker);
            }) { text = "▼" };
            pickButton.AddToClassList("ds-node__speaker-button");
            pickButton.tooltip = "Pick a known speaker";
            row.Add(pickButton);
            _speakerButton = pickButton;

            extensionContainer.Add(row);

            RefreshSpeakerPreset();

            // Listen only while the node is on screen, so a closed graph leaves no subscriptions behind.
            row.RegisterCallback<AttachToPanelEvent>(_ => ListenForSpeakerChanges(true));
            row.RegisterCallback<DetachFromPanelEvent>(_ => ListenForSpeakerChanges(false));
        }

        private void ListenForSpeakerChanges(bool listen)
        {
            SpeakerDatabase.Edited -= RefreshSpeakerPreset;
            EditorApplication.projectChanged -= RefreshSpeakerPreset; // a database asset was deleted

            if (!listen)
                return;

            SpeakerDatabase.Edited += RefreshSpeakerPreset;
            EditorApplication.projectChanged += RefreshSpeakerPreset;
            RefreshSpeakerPreset();
        }

        private void RefreshSpeakerPreset() =>
            RefreshSpeakerPreset(DSEditorConfigProvider.GetConfig().SpeakerDatabase);

        /// <summary>
        /// When the name is one of the database's, highlights the Speaker field, explains it in its tooltip and
        /// gives the drop-down arrow the speaker's colour.
        /// </summary>
        public void RefreshSpeakerPreset(SpeakerDatabase database)
        {
            if (_speakerField == null)
                return;

            SpeakerDefinition preset = database != null ? database.Find(Speaker) : null;
            bool isPreset = preset != null;
            _speakerField.EnableInClassList(SPEAKER_PRESET_CLASS, isPreset);

            if (isPreset)
            {
                // Same rule as in game: a fully transparent colour means the default one.
                Color color = preset.Color.a > 0f ? preset.Color : database.DefaultColor;
                color.a = 1f;
                _speakerButton.style.color = color;
            }
            else
            {
                _speakerButton.style.color = StyleKeyword.Null;
            }

            string hint;

            if (isPreset)
            {
                hint = $"'{Speaker.Trim()}' is a preset speaker from the Speaker Database." + System.Environment.NewLine +
                       "You can still type another name here to change it.";
            }
            else if (database != null)
            {
                hint = "Type any name, or pick a preset speaker with ▼.";
            }
            else
            {
                hint = "Type any name. To pick preset speakers, create a Speaker Database with ▼.";
            }

            _speakerField.tooltip = string.IsNullOrEmpty(_speakerTooltip)
                ? hint
                : _speakerTooltip + System.Environment.NewLine + hint;
        }

        #endregion

        #region Ports

        /// <summary>
        /// Optional extra rule for connections. Both nodes are asked, and either may refuse.
        /// <paramref name="mine"/> is this node's port; <paramref name="other"/> is the candidate partner.
        /// Kind, direction and "different node" are already checked by the time this is called.
        /// </summary>
        public virtual bool CanConnect(DSPortInfo mine, Port other) => true;

        /// <summary>
        /// Called by the graph view after every edge change and after loading, so a node can enable or disable
        /// its ports depending on what is connected. Does nothing by default.
        /// </summary>
        public virtual void RefreshConnectionState() { }

        /// <summary>
        /// Called by the graph view just before <paramref name="newEdge"/> (which touches one of this node's ports)
        /// is added. Returns the existing edges that must be removed because the new one replaces them.
        /// Nothing by default.
        /// </summary>
        public virtual IEnumerable<Edge> GetConflictingEdges(Edge newEdge) => Enumerable.Empty<Edge>();

        public Port GetPort(string portId) =>
            portId != null && _ports.TryGetValue(portId, out Port port) ? port : null;

        public List<Port> GetAllPorts() => _ports.Values.ToList();

        /// <summary>
        /// Creates and registers a port without adding it to the node's layout.
        /// Logs an error and returns null if the id is empty or already used on this node.
        /// </summary>
        protected Port AddPort(string id, PortKind kind, Direction direction, Port.Capacity capacity,
            Orientation orientation = Orientation.Horizontal, string label = "")
        {
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogError($"[{GetType().Name}] Port id must not be empty.");
                return null;
            }

            if (_ports.ContainsKey(id))
            {
                ReportDuplicatePort(id);
                return null;
            }

            Port port = Port.Create<DSEdge>(orientation, direction, capacity, typeof(bool));
            port.portName = label;
            port.userData = new DSPortInfo(id, kind);
            port.AddToClassList("ds-port");
            port.AddToClassList($"ds-port--{kind.ToString().ToLowerInvariant()}");

            _ports.Add(id, port);
            return port;
        }

        /// <summary>
        /// Called when a node declares the same port id twice. Logs an error by default;
        /// overridable so tests can verify the refusal without polluting the Console.
        /// </summary>
        protected virtual void ReportDuplicatePort(string id) =>
            Debug.LogError($"[{GetType().Name}] Duplicate port id '{id}' on node '{ID}'. Port ids must be unique per node.");

        /// <summary>
        /// Flow input on the left of the top row (accepts several incoming links).
        /// </summary>
        protected Port AddFlowEnter(string id = PortIds.ENTER, string label = "Enter")
        {
            Port port = AddPort(id, PortKind.Flow, Direction.Input, Port.Capacity.Multi, Orientation.Horizontal, label);
            if (port != null)
                inputContainer.Add(port);
            return port;
        }

        /// <summary>
        /// Flow output on the right of the top row.
        /// </summary>
        protected Port AddFlowExit(string id = PortIds.EXIT, string label = "Exit")
        {
            Port port = AddPort(id, PortKind.Flow, Direction.Output, Port.Capacity.Single, Orientation.Horizontal, label);
            if (port != null)
                outputContainer.Add(port);
            return port;
        }

        /// <summary>
        /// Port of an attachment node (Event or Condition kind), placed in the input or output container
        /// depending on its direction.
        /// </summary>
        protected Port AddAttachmentPort(PortKind kind, Direction direction, Orientation orientation = Orientation.Vertical,
            string id = PortIds.ATTACH, string label = "", Port.Capacity capacity = Port.Capacity.Single)
        {
            Port port = AddPort(id, kind, direction, capacity, orientation, label);
            if (port == null)
                return null;

            if (direction == Direction.Input)
                inputContainer.Add(port);
            else
                outputContainer.Add(port);

            return port;
        }

        /// <summary>
        /// Creates a labelled Event slot (vertical output port that accepts several events) and adds it to
        /// <paramref name="parent"/>. Returns the slot element.
        /// </summary>
        protected VisualElement AddEventSlot(string id, string label, VisualElement parent)
        {
            VisualElement slot = new VisualElement();
            slot.AddToClassList("ds-node__event-slot");

            Label slotLabel = new Label(label);
            slotLabel.AddToClassList("ds-node__event-slot-label");
            slot.Add(slotLabel);

            Port port = AddPort(id, PortKind.Event, Direction.Output, Port.Capacity.Multi, Orientation.Vertical);
            if (port != null)
            {
                port.AddToClassList("ds-node__event-slot-port");
                slot.Add(port);
            }

            parent.Add(slot);
            return slot;
        }

        /// <summary>
        /// Adds the standard <c>OnStart | OnEnd</c> row at the bottom of the extension container:
        /// two equal halves, each port centred in its half, edges leaving downwards.
        /// </summary>
        protected void AddEventSlotsRow()
        {
            VisualElement container = new VisualElement();
            container.AddToClassList("ds-node__events-container");

            VisualElement row = new VisualElement();
            row.AddToClassList("ds-node__event-slots");

            AddEventSlot(PortIds.ON_START, "OnStart", row);
            AddEventSlot(PortIds.ON_END, "OnEnd", row);

            container.Add(row);
            extensionContainer.Add(container);
        }

        /// <summary>
        /// Removes a port from the registry and deletes every edge connected to it. The caller is responsible
        /// for taking the port element out of the node's layout.
        /// </summary>
        protected void RemovePort(string id)
        {
            if (id == null || !_ports.TryGetValue(id, out Port port))
                return;

            List<Edge> edges = port.connections.ToList();

            if (edges.Count > 0 && GraphView != null)
            {
                GraphView.DeleteElements(edges);
            }

            // Make sure neither end keeps a reference to a deleted edge.
            foreach (Edge edge in edges)
            {
                edge.input?.Disconnect(edge);
                edge.output?.Disconnect(edge);
            }

            _ports.Remove(id);
        }

        public void DisconnectAllPorts() => DisconnectPorts(null);
        public void DisconnectInputPorts() => DisconnectPorts(Direction.Input);
        public void DisconnectOutputPorts() => DisconnectPorts(Direction.Output);

        private void DisconnectPorts(Direction? direction)
        {
            List<Edge> edges = _ports.Values
                .Where(port => port.connected && (direction == null || port.direction == direction))
                .SelectMany(port => port.connections)
                .Distinct()
                .ToList();

            if (edges.Count > 0)
            {
                GraphView.DeleteElements(edges);
            }
        }

        #endregion

        #region Title (ID)

        protected virtual void DrawTitleContainer()
        {
            TextField idTextField = DSElementUtilities.CreateTextField(ID, onValueChange: OnIdFieldChanged);

            // Commit on Enter / focus loss only, so half-typed IDs are never uniquified.
            idTextField.isDelayed = true;

            idTextField.AddClasses(
                "ds-node__textfield",
                "ds-node__filename-textfield",
                "ds-node__textfield__hidden");

            // Only the field's width follows the text (see FitIdFieldWidth), so the rest of the title bar
            // stays free for dragging the node.
            FitIdFieldWidth(idTextField, ID);
            idTextField.RegisterCallback<KeyUpEvent>(_ => FitIdFieldWidth(idTextField, idTextField.text));

            Label pencilIcon = new Label("✏");
            pencilIcon.AddToClassList("ds-node__pencil-icon");
            pencilIcon.pickingMode = PickingMode.Ignore;

            titleContainer.Insert(0, pencilIcon);
            titleContainer.Insert(1, idTextField);
        }

        private void OnIdFieldChanged(ChangeEvent<string> callback)
        {
            TextField target = (TextField)callback.target;

            // GraphView sanitizes, uniquifies and registers the ID; empty input keeps the old ID.
            string committedId = GraphView.RenameNode(this, callback.newValue);

            target.SetValueWithoutNotify(committedId);
            FitIdFieldWidth(target, committedId);
        }

        /// <summary>
        /// Sizes the ID field to its text plus some room to keep typing. The USS min-width and
        /// flex-shrink still apply, so a narrow node can shrink it.
        /// </summary>
        private static void FitIdFieldWidth(TextField field, string text)
        {
            int length = string.IsNullOrEmpty(text) ? 0 : text.Length;
            field.style.width = Mathf.Max(ID_FIELD_MIN_WIDTH, (length + ID_FIELD_EXTRA_CHARS) * ID_FIELD_CHAR_WIDTH);
        }

        #endregion

        #region Resize

        private void SetupResizeHandles()
        {
            // Edges first, corners last so the corners win where handles overlap.
            AddResizeHandle("left", ResizeEdge.Left);
            AddResizeHandle("right", ResizeEdge.Right);

            if (!IsVerticallyResizable)
                return;

            AddResizeHandle("top", ResizeEdge.Top);
            AddResizeHandle("bottom", ResizeEdge.Bottom);
            AddResizeHandle("top-left", ResizeEdge.Top | ResizeEdge.Left);
            AddResizeHandle("top-right", ResizeEdge.Top | ResizeEdge.Right);
            AddResizeHandle("bottom-left", ResizeEdge.Bottom | ResizeEdge.Left);
            AddResizeHandle("corner", ResizeEdge.Bottom | ResizeEdge.Right);
        }

        private void AddResizeHandle(string name, ResizeEdge edges)
        {
            VisualElement handle = new VisualElement();
            handle.AddClasses("ds-node__resize-handle", $"ds-node__resize-handle--{name}");

            RegisterResizeEvents(handle, edges);

            Add(handle);
            handle.BringToFront();
        }

        private void RegisterResizeEvents(VisualElement handle, ResizeEdge edges)
        {
            handle.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.button != 0) return;

                _isResizing = true;
                _resizeStartMouse = evt.mousePosition;
                _resizeStartRect = GetPosition();
                handle.CaptureMouse();
                evt.StopPropagation();
            });

            handle.RegisterCallback<MouseMoveEvent>(evt =>
            {
                if (!_isResizing) return;

                // Mouse delta is in screen space, the node lives in the zoomed content space.
                float zoom = GraphView != null && GraphView.scale > 0f ? GraphView.scale : 1f;
                Vector2 delta = (evt.mousePosition - _resizeStartMouse) / zoom;

                Rect rect = _resizeStartRect;

                if ((edges & ResizeEdge.Right) != 0)
                {
                    rect.width = Mathf.Clamp(_resizeStartRect.width + delta.x, MinWidth, MAX_WIDTH);
                }
                else if ((edges & ResizeEdge.Left) != 0)
                {
                    // The right edge stays put, so the node origin moves by the width change.
                    rect.width = Mathf.Clamp(_resizeStartRect.width - delta.x, MinWidth, MAX_WIDTH);
                    rect.x = _resizeStartRect.xMax - rect.width;
                }

                if ((edges & ResizeEdge.Bottom) != 0)
                {
                    rect.height = Mathf.Clamp(_resizeStartRect.height + delta.y, MinHeight, MAX_HEIGHT);
                }
                else if ((edges & ResizeEdge.Top) != 0)
                {
                    rect.height = Mathf.Clamp(_resizeStartRect.height - delta.y, MinHeight, MAX_HEIGHT);
                    rect.y = _resizeStartRect.yMax - rect.height;
                }

                if ((edges & (ResizeEdge.Top | ResizeEdge.Bottom)) != 0)
                    _heightFollowsContent = false;

                style.width = rect.width;
                style.height = rect.height;
                SetPosition(rect);
                evt.StopPropagation();
            });

            handle.RegisterCallback<MouseUpEvent>(evt =>
            {
                if (!_isResizing) return;

                _isResizing = false;
                handle.ReleaseMouse();
                evt.StopPropagation();

                // A resize changes the saved node size, so the graph has unsaved changes.
                NotifyModified();
            });
        }

        #endregion

        #region Context Menu

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Disconnect Input Ports", _ => DisconnectInputPorts());
            evt.menu.AppendAction("Disconnect Output Ports", _ => DisconnectOutputPorts());
            evt.menu.AppendAction("Disconnect All Ports", _ => DisconnectAllPorts());
            evt.menu.AppendSeparator();
            evt.menu.AppendAction("Add Selected to New Group",
                _ => GraphView.CreateGroup("DialogueGroup", GetPosition().position));
            base.BuildContextualMenu(evt);
        }

        #endregion
    }
}
