using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.Elements.Ports;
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
        }

        #region Overrides

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            List<Port> compatiblePorts = new List<Port>();

            // Kind, direction, different node and each node's own CanConnect rule.
            ports.ForEach(port =>
            {
                if (PortCompatibility.AreCompatible(startPort, port))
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
            // this.AddManipulator(CreateNodeContextualMenu("Add Text Node", TextNode.TYPE_ID));
            // this.AddManipulator(CreateGroupContextualMenu());
        }

        private IManipulator CreateNodeContextualMenu(string actionTitle, string typeId)
        {
            ContextualMenuManipulator contextualMenuManipulator = new ContextualMenuManipulator(
                menuEvent => menuEvent.menu.AppendAction(
                    actionTitle,
                    actionEvent => AddElement(CreateNode(typeId,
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
        /// Creates a node of the given type id and registers its ID. When <paramref name="desiredId"/> is null a
        /// <c>Type_xxxxxx</c> ID is generated; otherwise it is sanitized and uniquified.
        /// The caller is responsible for adding the node to the graph with AddElement.
        /// Returns null (and logs an error) for an unknown type id.
        /// </summary>
        public NodeBase CreateNode(string typeId, Vector2 position, bool shouldDraw = true, string desiredId = null)
        {
            // Built-in and user-derived nodes are both found through their [DialogueNode] attribute.
            NodeBase nodeBase = NodeRegistry.Create(typeId);

            if (nodeBase == null)
            {
                Debug.LogError($"[DialogueGraph] Unknown node type id '{typeId}'.");
                return null;
            }
            
            nodeBase.Initialize(this, position);

            RegisterNode(nodeBase, desiredId ?? UniqueIdUtility.Generate(nodeBase.TypeId));

            if (shouldDraw)
            {
                nodeBase.Draw();
            }

            NotifyGraphModified();
            
            return nodeBase;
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

                // A bridge next to a deleted node or edge frees its corners again.
                RefreshBridges();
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

                if (modified)
                {
                    RemoveConflictingEdges(changes.edgesToCreate);
                }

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

                    // Edges from edgesToCreate are only added after this callback returns, so refresh afterwards.
                    schedule.Execute(RefreshBridges);
                }

                return changes;
            };
        }

        /// <summary>
        /// Deletes the links a node wants replaced by the links that are about to be created, for example the
        /// links on the opposite side of an <see cref="EventNode"/>.
        /// </summary>
        private void RemoveConflictingEdges(List<Edge> edgesToCreate)
        {
            List<GraphElement> conflicts = new List<GraphElement>();

            foreach (Edge newEdge in edgesToCreate)
            {
                foreach (Port port in new[] { newEdge.input, newEdge.output })
                {
                    if (port?.node is NodeBase node)
                    {
                        conflicts.AddRange(node.GetConflictingEdges(newEdge));
                    }
                }
            }

            if (conflicts.Count > 0)
            {
                DeleteElements(conflicts.Distinct().ToList());
            }
        }

        /// <summary>
        /// Re-applies the occupancy rules (two connections, one in and one out, kind colour) of every
        /// <see cref="BridgeNode"/>. Runs after every edge change and after loading.
        /// </summary>
        public void RefreshBridges()
        {
            foreach (NodeBase node in nodes.ToList().OfType<NodeBase>())
            {
                // Bridges, and any node that enables or disables ports depending on its connections.
                node.RefreshConnectionState();
            }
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
            
            _minimap.AddToClassList("ds-minimap");
            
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
            // Variables first: the other sheets read their colours from it.
            this.AddStyleSheets(
                "DialogueSystem/Styles/DSVariables.uss",
                "DialogueSystem/Styles/DSGraphViewStyles.uss",
                "DialogueSystem/Styles/DSNodeStyles.uss");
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
