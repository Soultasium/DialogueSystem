using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Data;
using AnimaForge.Dialogues.Editor.Utilities.Naming;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using AnimaForge.Dialogues.Editor.Utilities.Text;
using AnimaForge.Dialogues.Editor.Windows;
using UnityEngine;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Elements
{
    public class GraphView : UnityEditor.Experimental.GraphView.GraphView
    {
        private EditorWindow _editorWindow;
        private DSSearchWindow _searchWindow;
        
        private MiniMap _minimap;

        /// <summary>
        /// Graph-wide registry of node IDs. The single source of truth for ID uniqueness.
        /// </summary>
        private readonly Dictionary<string, NodeBase> _nodesById = new Dictionary<string, NodeBase>();
        
        /// <summary>
        /// When true, suppresses OnGraphModified events (used during loading)
        /// </summary>
        public bool SuppressModificationEvents { get; set; }
        
        /// <summary>
        /// Event fired when the graph is modified (nodes added/removed, connections changed, etc.)
        /// </summary>
        public event Action OnGraphModified;
        
        /// <summary>
        /// Fires the OnGraphModified event if not suppressed
        /// </summary>
        public void NotifyGraphModified()
        {
            if (!SuppressModificationEvents)
            {
                OnGraphModified?.Invoke();
            }
        }
        
        public GraphView(EditorWindow editorWindow)
        {
            _editorWindow = editorWindow;
            
            AddManipulators();
            AddSearchWindow();
            AddMiniMap();
            AddGridBackground();
            
            OnElementsDeleted();
            OnGroupElementsAdded();
            OnGroupElementsRemoved();
            OnGroupRenamed();
            OnGraphViewChanged();
            
            AddStyles();
            AddMiniMapStyles();
            
            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.T)
                    CreateTestNode(GetLocalMousePosition(evt.originalMousePosition));
            });
        }

        #region Overrides

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            List<Port> compatiblePorts = new List<Port>();

            ports.ForEach(port =>
            {
                if (startPort == port)
                    return;

                if (startPort.node == port.node)
                    return;

                if (startPort.direction == port.direction)
                    return;

                compatiblePorts.Add(port);
            });
            
            return compatiblePorts;
        }

        #endregion
        
        #region Manipulators
        
        private void AddManipulators()
        {
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale * 2);

            // Order of these is important!
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            // Context menus disabled - using SearchWindow instead
            // this.AddManipulator(CreateNodeContextualMenu("Add Node (Single Choice)", NodeType.Default));
            // this.AddManipulator(CreateGroupContextualMenu());
        }

        private IManipulator CreateNodeContextualMenu(string actionTitle, NodeType nodeType)
        {
            ContextualMenuManipulator contextualMenuManipulator = new ContextualMenuManipulator(
                menuEvent => menuEvent.menu.AppendAction(
                    actionTitle,
                    actionEvent => AddElement(CreateNode(nodeType,
                        GetLocalMousePosition(actionEvent.eventInfo.localMousePosition)))));
            
            return contextualMenuManipulator;
        }

        private IManipulator CreateGroupContextualMenu()
        {
            ContextualMenuManipulator contextualMenuManipulator = new ContextualMenuManipulator(
                menuEvent => menuEvent.menu.AppendAction(
                    "Add Group",
                    actionEvent => CreateGroup("DialogueGroup",
                        GetLocalMousePosition(actionEvent.eventInfo.localMousePosition))));
            
            return contextualMenuManipulator;
        }
        
        #endregion

        #region Elements Creation

        /// <summary>
        /// Creates a node and registers its ID. When <paramref name="desiredId"/> is null a
        /// <c>Type_xxxxxx</c> ID is generated; otherwise it is sanitized and uniquified.
        /// The caller is responsible for adding the node to the graph with AddElement.
        /// </summary>
        public NodeBase CreateNode(NodeType type, Vector2 position, bool shouldDraw = true, string desiredId = null)
        {
            (Type nodeClass, string idPrefix) = type switch
            {
                NodeType.Default => (typeof(DefaultChoiceNode), "Text"),
                NodeType.Event => (typeof(EventNode), "Event"),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
            
            NodeBase nodeBase = (NodeBase)Activator.CreateInstance(nodeClass);
            
            nodeBase.Initialize(this, position);

            RegisterNode(nodeBase, desiredId ?? UniqueIdUtility.Generate(idPrefix));

            if (shouldDraw)
            {
                nodeBase.Draw();
            }

            NotifyGraphModified();
            
            return nodeBase;
        }
        
        public TestNode CreateTestNode(Vector2 mousePosition)
        {
            TestNode node = new TestNode();
            node.Initialize(mousePosition);
            node.Draw();
            AddElement(node);
            return node;
        }
        
        public DSGroup CreateGroup(string title, Vector2 mousePosition)
        {
            DSGroup group = new DSGroup(title, mousePosition);
            
            AddElement(group);

            foreach (var selectable in selection)
            {
                var selectedElement = (GraphElement)selectable;
                if(selectedElement is not NodeBase node)
                    continue;
                
                group.AddElement(node);
            }
            
            // Notify that graph was modified
            NotifyGraphModified();
            
            return group;
        }

        #endregion

        #region Node ID Registry

        public int RegisteredNodeCount => _nodesById.Count;

        public bool IsIdRegistered(string id) => id != null && _nodesById.ContainsKey(id);

        public bool TryGetNode(string id, out NodeBase node)
        {
            node = null;
            return id != null && _nodesById.TryGetValue(id, out node);
        }

        /// <summary>
        /// Assigns a graph-unique ID to the node and stores it in the registry.
        /// Returns the ID that was actually assigned.
        /// </summary>
        public string RegisterNode(NodeBase node, string desiredId)
        {
            UnregisterNode(node);

            string sanitized = UniqueIdUtility.Sanitize(desiredId);

            if (string.IsNullOrEmpty(sanitized))
            {
                sanitized = UniqueIdUtility.Generate("Node");
            }

            string uniqueId = UniqueIdUtility.MakeUnique(sanitized, _nodesById.ContainsKey);

            node.ID = uniqueId;
            _nodesById[uniqueId] = node;

            return uniqueId;
        }

        /// <summary>
        /// Renames a node. The requested ID is sanitized and uniquified (<c>Something</c>, <c>Something_1</c>, ...).
        /// Empty input keeps the current ID. Returns the ID the node ended up with.
        /// </summary>
        public string RenameNode(NodeBase node, string desiredId)
        {
            string sanitized = UniqueIdUtility.Sanitize(desiredId);

            if (string.IsNullOrEmpty(sanitized) || sanitized == node.ID)
                return node.ID;

            string uniqueId = UniqueIdUtility.MakeUnique(sanitized, _nodesById.ContainsKey);

            UnregisterNode(node);

            node.ID = uniqueId;
            _nodesById[uniqueId] = node;

            NotifyGraphModified();

            return uniqueId;
        }

        public void UnregisterNode(NodeBase node)
        {
            if (node?.ID == null)
                return;

            if (_nodesById.TryGetValue(node.ID, out NodeBase registered) && registered == node)
            {
                _nodesById.Remove(node.ID);
            }
        }

        #endregion

        #region Callbacks

        private void OnElementsDeleted()
        {
            deleteSelection = (operationName, askUser) =>
            {
                HashSet<GraphElement> elementsToDelete = CollectElementsToDelete();

                if (elementsToDelete.Count == 0)
                    return;

                // Take nodes out of their groups first, so the groups never hold stale references.
                foreach (NodeBase node in elementsToDelete.OfType<NodeBase>())
                {
                    if (node.Group != null && node.Group.containedElements.Contains(node))
                    {
                        node.Group.RemoveElement(node);
                    }
                }

                ClearSelection();

                // One call removes groups, nodes and edges. graphViewChanged unregisters IDs and notifies once.
                DeleteElements(elementsToDelete);

                // Make sure no port keeps a reference to a deleted edge.
                foreach (Edge edge in elementsToDelete.OfType<Edge>())
                {
                    edge.input?.Disconnect(edge);
                    edge.output?.Disconnect(edge);
                }
            };
        }

        /// <summary>
        /// Selected nodes, the nodes inside selected groups, the groups themselves and every edge
        /// connected to a node that is going away.
        /// </summary>
        private HashSet<GraphElement> CollectElementsToDelete()
        {
            HashSet<GraphElement> elements = new HashSet<GraphElement>();

            foreach (ISelectable selectable in selection)
            {
                switch (selectable)
                {
                    case DSGroup group:
                        elements.Add(group);
                        foreach (GraphElement contained in group.containedElements)
                        {
                            if (contained is NodeBase groupedNode)
                                elements.Add(groupedNode);
                        }
                        break;
                    case NodeBase node:
                        elements.Add(node);
                        break;
                    case Edge edge:
                        elements.Add(edge);
                        break;
                }
            }

            foreach (NodeBase node in elements.OfType<NodeBase>().ToList())
            {
                foreach (Port port in node.GetAllPorts())
                {
                    foreach (Edge edge in port.connections)
                    {
                        elements.Add(edge);
                    }
                }
            }

            return elements;
        }

        private void OnGroupElementsAdded()
        {
            elementsAddedToGroup = (group, elements) =>
            {
                foreach (GraphElement element in elements)
                {
                    if (element is NodeBase node)
                    {
                        node.Group = (DSGroup)group;
                    }
                }
            };
        }

        private void OnGroupElementsRemoved()
        {
            elementsRemovedFromGroup = (group, elements) =>
            {
                foreach (GraphElement element in elements)
                {
                    if (element is NodeBase node)
                    {
                        node.Group = null;
                    }
                }
            };
        }

        private void OnGroupRenamed()
        {
            groupTitleChanged = (group, newTitle) =>
            {
                group.title = newTitle.RemoveSpecialCharacters();

                NotifyGraphModified();
            };
        }

        private void OnGraphViewChanged()
        {
            graphViewChanged = (changes) =>
            {
                bool modified = changes.edgesToCreate is { Count: > 0 };

                if (changes.elementsToRemove != null)
                {
                    foreach (GraphElement element in changes.elementsToRemove)
                    {
                        if (element is NodeBase node)
                        {
                            UnregisterNode(node);
                        }
                    }

                    modified |= changes.elementsToRemove.Count > 0;
                }

                if (modified)
                {
                    NotifyGraphModified();
                }

                return changes;
            };
        }

        #endregion

        #region Elements Addition
        
        private void AddSearchWindow()
        {
            if (_searchWindow == null)
            {
                _searchWindow = ScriptableObject.CreateInstance<DSSearchWindow>();
                
                _searchWindow.Initialize(this);
            }

            nodeCreationRequest = context =>
                SearchWindow.Open(new SearchWindowContext(context.screenMousePosition), _searchWindow);
        }

        private void AddMiniMap()
        {
            _minimap = new MiniMap()
            {
                anchored = false,
            };
            
            _minimap.SetPosition(new Rect(15, 50, 200, 180));
            
            Add(_minimap);

            _minimap.visible = false;
        }
        
        private void AddGridBackground()
        {
            GridBackground gridBackground = new GridBackground();
            
            gridBackground.StretchToParentSize();
            
            Insert(0, gridBackground);
        }

        private void AddStyles()
        {
            this.AddStyleSheets(
                "DialogueSystem/Styles/DSGraphViewStyles.uss",
                "DialogueSystem/Styles/DSNodeStyles.uss");
        }

        private void AddMiniMapStyles()
        {
            StyleColor backgroundColor = new StyleColor(new Color32(29, 29, 30, 255));
            StyleColor borderColor = new StyleColor(new Color32(51, 51, 51, 255));
            
            _minimap.style.backgroundColor = backgroundColor;
            
            _minimap.style.borderTopColor = borderColor;
            _minimap.style.borderBottomColor = borderColor;
            _minimap.style.borderLeftColor = borderColor;
            _minimap.style.borderRightColor = borderColor;
        }

        #endregion

        #region Utilities

        public Vector2 GetLocalMousePosition(Vector2 mousePosition, bool isSearchWindow = false)
        {
            Vector2 worldMousePosition = mousePosition;
            
            if (isSearchWindow)
            {
                worldMousePosition -= _editorWindow.position.position;
            }
            
            Vector2 localMousePosition = contentViewContainer.WorldToLocal(worldMousePosition);
            
            return localMousePosition;
        }

        public void ClearGraph()
        {
            graphElements.ForEach(graphElement => RemoveElement(graphElement));
            
            _nodesById.Clear();
        }

        public void ToggleMiniMap()
        {
            _minimap.visible = !_minimap.visible;
        }

        #endregion
    }
}
