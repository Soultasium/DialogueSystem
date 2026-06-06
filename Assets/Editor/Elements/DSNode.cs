using System;
using System.Collections.Generic;
using System.Linq;
using Soulpace.Dialogues.Data;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Utilities.Extensions;
using Soulpace.Dialogues.Editor.Utilities.Styling;
using Soulpace.Dialogues.Editor.Utilities.Text;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Soulpace.Dialogues.Editor.Elements
{
    public class DSNode : Node
    {
        private const float MIN_WIDTH = 200f;
        private const float MAX_WIDTH = 800f;
        private const float MIN_HEIGHT = 150f;
        private const float MAX_HEIGHT = 800f;

        private const string ON_START_EVENT = "OnStart";
        private const string ON_END_EVENT = "OnEnd";

        protected DSGraphView GraphView;
        private Color _defaultBackgroundColor;

        private VisualElement _textSectionContainer;
        private TextField _textTextField;

        private VisualElement _eventsContainer;
        private VisualElement _eventPortsRow;
        private VisualElement _onStartEventElement;
        private VisualElement _onEndEventElement;
        private VisualElement _customEventsContainer;

        private bool _isResizing = false;
        private Vector2 _lastMousePosition;

        public string ID { get; set; }
        public string DialogueName { get; set; }
        public List<DSChoiceSaveData> Choices { get; set; }
        public List<DSEventSaveData> Events { get; set; }
        public string Text { get; set; }
        public DSDialogueType DialogueType { get; set; }
        public DSGroup Group { get; set; }
        
        private Vector2 _savedSize = new Vector2(350f, 400f);

        public override bool expanded
        {
            get => base.expanded;
            set
            {
                if (value && !base.expanded)
                {
                    style.minHeight = MIN_HEIGHT;
                    style.width = _savedSize.x;
                    style.height = _savedSize.y;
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

        public virtual void Initialize(string nodeName, DSGraphView graphView, Vector2 position)
        {
            ID = Guid.NewGuid().ToString();
            DialogueName = nodeName;
            Choices = new List<DSChoiceSaveData>();
            Events = new List<DSEventSaveData>();
            Text = "Dialogue text";

            GraphView = graphView;
            _defaultBackgroundColor = new Color(29f / 255f, 29f / 255f, 30f / 255f);

            SetPosition(new Rect(position, new Vector2(350f, 400f)));
            style.width = 350f;
            style.height = 400f;

            mainContainer.AddToClassList("ds-node__main-container");
            extensionContainer.AddToClassList("ds-node__extension-container");
            AddToClassList("ds-node--resizable");
        }

        public virtual void Draw()
        {
            DrawTitleContainer();
            DrawInputContainer();
            DrawTextSection();
            DrawEventsSection();
            SetupResizeHandles();

            RefreshExpandedState();

            this.ExecuteOnceOnLayout(SetupStretch);
        }

        // ── Stretch ──────────────────────────────────────────────────

        private void SetupStretch()
        {
            // Walk from node-border up to this, forcing every intermediate
            // element (including the unnamed Layer) to flex-grow
            var nodeBorder = this.Q("node-border");
            var current = nodeBorder;
            while (current != null && current != this)
            {
                current.style.flexGrow = 1;
                current.style.flexDirection = FlexDirection.Column;
                current = current.parent;
            }

            this.Q("title").style.flexShrink = 0;
            this.Q("contents").style.flexGrow = 1;
            this.Q("contents").style.flexDirection = FlexDirection.Column;

            extensionContainer.parent.style.flexGrow = 1;
            extensionContainer.parent.style.flexDirection = FlexDirection.Column;
            extensionContainer.style.flexGrow = 1;
            extensionContainer.style.flexDirection = FlexDirection.Column;

            _textSectionContainer.style.flexGrow = 1;

            var input = _textTextField.Q(className: "unity-base-text-field__input");
            input.style.flexGrow = 1;
            input.style.whiteSpace = WhiteSpace.Normal;

            _eventsContainer.style.flexGrow = 0;
            _eventsContainer.style.flexShrink = 0;
        }

        // ── Title Container ──────────────────────────────────────────

        protected virtual void DrawTitleContainer()
        {
            TextField dialogueNameTextField = DSElementUtilities.CreateTextField(DialogueName,
                onValueChange: callback =>
                {
                    TextField target = (TextField)callback.target;
                    target.value = callback.newValue.RemoveSpecialCharacters();
                    target.style.width = Mathf.Max(60f, target.value.Length * 7.5f);

                    if (string.IsNullOrEmpty(target.value))
                    {
                        if (!string.IsNullOrEmpty(DialogueName)) ++GraphView.NameErrorsAmount;
                    }
                    else if (string.IsNullOrEmpty(DialogueName))
                    {
                        --GraphView.NameErrorsAmount;
                    }

                    if (Group == null)
                    {
                        GraphView.RemoveUngroupedNode(this);
                        DialogueName = target.value;
                        GraphView.AddUngroupedNode(this);
                        return;
                    }

                    DSGroup currentGroup = Group;
                    GraphView.RemoveGroupedNode(this, Group);
                    DialogueName = target.value;
                    GraphView.AddGroupedNode(this, currentGroup);
                });
            
            dialogueNameTextField.style.flexGrow = 0;
            dialogueNameTextField.style.width = Mathf.Max(60f, DialogueName.Length * 7.5f);
            
            dialogueNameTextField.AddClasses(
                "ds-node__textfield",
                "ds-node__filename-textfield",
                "ds-node__textfield__hidden");
            
            dialogueNameTextField.pickingMode = PickingMode.Ignore;
            
            Label pencilIcon = new Label("✏");
            pencilIcon.AddToClassList("ds-node__pencil-icon");
            
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;

            titleContainer.Insert(0, pencilIcon);
            titleContainer.Insert(1, dialogueNameTextField);
            titleContainer.Insert(2, spacer);
        }

        // ── Input Container ──────────────────────────────────────────

        protected virtual void DrawInputContainer()
        {
            Port inputPort = this.CreatePort("Dialogue Connection",
                Orientation.Horizontal, Direction.Input, Port.Capacity.Multi);
            inputContainer.Add(inputPort);
        }

        // ── Text Section ─────────────────────────────────────────────

        protected virtual void DrawTextSection()
        {
            _textSectionContainer = new VisualElement();
            _textSectionContainer.AddToClassList("ds-node__text-section");

            _textTextField = DSElementUtilities.CreateTextArea(Text, onValueChange: callback =>
            {
                Text = callback.newValue;
            });
            _textTextField.AddClasses("ds-node__textfield", "ds-node__quote-textfield");

            _textSectionContainer.Add(_textTextField);
            extensionContainer.Add(_textSectionContainer);
        }

        // ── Events Section ───────────────────────────────────────────

        protected virtual void DrawEventsSection()
        {
            _eventsContainer = new VisualElement();
            _eventsContainer.AddToClassList("ds-node__events-container");

            VisualElement eventsHeader = new VisualElement();
            eventsHeader.AddToClassList("ds-node__events-header");

            Label eventsLabel = new Label("Events");
            eventsLabel.AddToClassList("ds-node__events-label");

            Button addEventButton = new Button(AddCustomEventPort) { text = "+" };
            addEventButton.AddToClassList("ds-node__event-add-button");

            eventsHeader.Add(eventsLabel);
            eventsHeader.Add(addEventButton);

            _eventPortsRow = new VisualElement();
            _eventPortsRow.AddToClassList("ds-node__event-ports-row");

            _onStartEventElement = CreateStaticEventElement(ON_START_EVENT, isStart: true);
            _eventPortsRow.Add(_onStartEventElement);

            _customEventsContainer = new VisualElement();
            _customEventsContainer.style.flexDirection = FlexDirection.Row;
            _customEventsContainer.style.flexWrap = Wrap.Wrap;
            _eventPortsRow.Add(_customEventsContainer);

            _onEndEventElement = CreateStaticEventElement(ON_END_EVENT, isStart: false);
            _eventPortsRow.Add(_onEndEventElement);

            foreach (var eventData in Events)
            {
                if (eventData.EventName != ON_START_EVENT && eventData.EventName != ON_END_EVENT)
                    CreateCustomEventElement(eventData);
            }

            _eventsContainer.Add(eventsHeader);
            _eventsContainer.Add(_eventPortsRow);
            extensionContainer.Add(_eventsContainer);
        }

        private VisualElement CreateStaticEventElement(string eventName, bool isStart)
        {
            var col = new VisualElement();
            col.style.flexDirection = FlexDirection.Column;
            col.style.alignItems = Align.Center;
            col.style.marginLeft = 4;
            col.style.marginRight = 4;
            col.style.marginTop = 2;

            var spacer = new VisualElement();
            spacer.style.height = 18;
            spacer.style.marginBottom = 2;
            col.Add(spacer);

            var box = new VisualElement();
            box.style.backgroundColor = isStart ? new Color(0.2f, 0.4f, 0.2f) : new Color(0.4f, 0.2f, 0.2f);
            box.style.borderTopLeftRadius = 4;
            box.style.borderTopRightRadius = 4;
            box.style.borderBottomLeftRadius = 4;
            box.style.borderBottomRightRadius = 4;
            box.style.paddingTop = 4;
            box.style.paddingBottom = 4;
            box.style.paddingLeft = 8;
            box.style.paddingRight = 8;
            box.style.minWidth = 50;
            box.style.alignItems = Align.Center;

            var lbl = new Label(eventName);
            lbl.style.color = Color.white;
            lbl.style.fontSize = 10;
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            box.Add(lbl);
            col.Add(box);

            Port port = this.CreatePort("", Orientation.Vertical, Direction.Output, Port.Capacity.Single);
            port.portName = "";
            port.style.alignSelf = Align.Center;

            DSEventSaveData data = Events.FirstOrDefault(e => e.EventName == eventName);
            if (data == null)
            {
                data = new DSEventSaveData(eventName);
                if (isStart) Events.Insert(0, data);
                else Events.Add(data);
            }

            port.userData = data;
            col.Add(port);
            return col;
        }

        private void CreateCustomEventElement(DSEventSaveData eventData)
        {
            var col = new VisualElement();
            col.style.flexDirection = FlexDirection.Column;
            col.style.alignItems = Align.Center;
            col.style.marginLeft = 4;
            col.style.marginRight = 4;
            col.style.marginTop = 2;
            col.userData = eventData;

            var deleteBtn = new Button(() => RemoveCustomEventPort(eventData, col)) { text = "×" };
            deleteBtn.AddToClassList("ds-node__event-delete-button");
            col.Add(deleteBtn);

            var box = new VisualElement();
            box.style.backgroundColor = new Color(0.3f, 0.3f, 0.4f);
            box.style.borderTopLeftRadius = 4;
            box.style.borderTopRightRadius = 4;
            box.style.borderBottomLeftRadius = 4;
            box.style.borderBottomRightRadius = 4;
            box.style.paddingTop = 2;
            box.style.paddingBottom = 2;
            box.style.paddingLeft = 4;
            box.style.paddingRight = 4;
            box.style.minWidth = 50;
            box.style.alignItems = Align.Center;

            var nameField = new TextField { value = eventData.EventName };
            nameField.style.minWidth = 40;
            nameField.style.maxWidth = 80;
            nameField.AddToClassList("ds-node__textfield__hidden");
            nameField.RegisterValueChangedCallback(e => eventData.EventName = e.newValue);
            box.Add(nameField);
            col.Add(box);

            Port port = this.CreatePort("", Orientation.Vertical, Direction.Output, Port.Capacity.Single);
            port.portName = "";
            port.style.alignSelf = Align.Center;
            port.userData = eventData;
            col.Add(port);

            _customEventsContainer.Add(col);
        }

        // ── Resize ───────────────────────────────────────────────────

        private void SetupResizeHandles()
        {
            var right = new VisualElement();
            right.AddClasses("ds-node__resize-handle", "ds-node__resize-handle--right");

            var bottom = new VisualElement();
            bottom.AddClasses("ds-node__resize-handle", "ds-node__resize-handle--bottom");

            var corner = new VisualElement();
            corner.AddClasses("ds-node__resize-handle", "ds-node__resize-handle--corner");

            RegisterResizeEvents(right, resizeWidth: true, resizeHeight: false);
            RegisterResizeEvents(bottom, resizeWidth: false, resizeHeight: true);
            RegisterResizeEvents(corner, resizeWidth: true, resizeHeight: true);

            Add(right);
            Add(bottom);
            Add(corner);

            right.BringToFront();
            bottom.BringToFront();
            corner.BringToFront();
        }

        private void RegisterResizeEvents(VisualElement handle, bool resizeWidth, bool resizeHeight)
        {
            handle.RegisterCallback<MouseDownEvent>(evt =>
            {
                _isResizing = true;
                _lastMousePosition = evt.mousePosition;
                handle.CaptureMouse();
                evt.StopPropagation();
            });

            handle.RegisterCallback<MouseMoveEvent>(evt =>
            {
                if (!_isResizing) return;

                Vector2 delta = evt.mousePosition - _lastMousePosition;
                Rect rect = GetPosition();

                if (resizeWidth)
                {
                    rect.width = Mathf.Clamp(rect.width + delta.x, MIN_WIDTH, MAX_WIDTH);
                    style.width = rect.width;
                }

                if (resizeHeight)
                {
                    rect.height = Mathf.Clamp(rect.height + delta.y, MIN_HEIGHT, MAX_HEIGHT);
                    style.height = rect.height;
                }

                SetPosition(rect);
                _lastMousePosition = evt.mousePosition;
                evt.StopPropagation();
            });

            handle.RegisterCallback<MouseUpEvent>(evt =>
            {
                _isResizing = false;
                handle.ReleaseMouse();
            });
        }

        // ── Events ───────────────────────────────────────────────────

        protected void AddCustomEventPort()
        {
            int idx = Events.Count(e => e.EventName != ON_START_EVENT && e.EventName != ON_END_EVENT) + 1;
            var data = new DSEventSaveData($"Event{idx}");

            int at = Events.FindIndex(e => e.EventName == ON_END_EVENT);
            if (at >= 0) Events.Insert(at, data);
            else Events.Add(data);

            CreateCustomEventElement(data);
            GraphView?.NotifyGraphModified();
        }

        protected void RemoveCustomEventPort(DSEventSaveData eventData, VisualElement col)
        {
            Port port = col.Q<Port>();
            if (port != null && port.connected) GraphView.DeleteElements(port.connections);
            Events.Remove(eventData);
            _customEventsContainer.Remove(col);
            GraphView?.NotifyGraphModified();
        }

        public IEnumerable<Port> GetEventPorts()
        {
            var list = new List<Port>();
            var s = _onStartEventElement?.Q<Port>();
            if (s != null) list.Add(s);
            foreach (var c in _customEventsContainer.Children())
            {
                var p = c.Q<Port>();
                if (p != null) list.Add(p);
            }
            var e = _onEndEventElement?.Q<Port>();
            if (e != null) list.Add(e);
            return list;
        }

        public void DisconnectEventPorts()
        {
            foreach (var port in GetEventPorts())
                if (port.connected)
                    GraphView.DeleteElements(port.connections);
        }

        // ── Context Menu ─────────────────────────────────────────────

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Disconnect Input Ports", _ => DisconnectInputPorts());
            evt.menu.AppendAction("Disconnect Output Ports", _ => DisconnectOutputPorts());
            evt.menu.AppendAction("Disconnect Event Ports", _ => DisconnectEventPorts());
            evt.menu.AppendSeparator();
            evt.menu.AppendAction("Add Event", _ => AddCustomEventPort());
            evt.menu.AppendAction("Add Selected to New Group",
                _ => GraphView.CreateGroup("DialogueGroup", GetPosition().position));
            base.BuildContextualMenu(evt);
        }

        // ── Utilities ────────────────────────────────────────────────

        public void DisconnectAllPorts()
        {
            DisconnectInputPorts();
            DisconnectOutputPorts();
            DisconnectEventPorts();
        }

        public void DisconnectInputPorts() => DisconnectPorts(inputContainer);
        public void DisconnectOutputPorts() => DisconnectPorts(outputContainer);

        private void DisconnectPorts(VisualElement container)
        {
            foreach (var el in container.Children())
            {
                if (el is not Port port || !port.connected) continue;
                GraphView.DeleteElements(port.connections);
            }
        }

        public bool IsStartingNode()
        {
            Port inputPort = (Port)inputContainer.Children().First();
            return !inputPort.connected;
        }

        public void SetErrorStyle(Color color) => mainContainer.style.backgroundColor = color;
        public void ResetStyle() => mainContainer.style.backgroundColor = _defaultBackgroundColor;
    }
}