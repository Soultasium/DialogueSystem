using System;
using System.Collections.Generic;
using Soulpace.Dialogues.Data;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Data.Validation;
using Soulpace.Dialogues.Editor.Utilities.Styling;
using Soulpace.Dialogues.Editor.Utilities.Text;
using Soulpace.Dialogues.Editor.Windows;
using UnityEngine;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace Soulpace.Dialogues.Editor.Elements
{
    public class GraphView : UnityEditor.Experimental.GraphView.GraphView
    {
        private EditorWindow _editorWindow;
        private DSSearchWindow _searchWindow;
        
        private MiniMap _minimap;

        private SerializableDictionary<string, DSNodeErrorData> _ungroupedNodes;
        private SerializableDictionary<string, DSGroupErrorData> _groups;
        private SerializableDictionary<Group, SerializableDictionary<string, DSNodeErrorData>> _groupedNodes;

        private int _nameErrorsAmount = 0;
        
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

        public int NameErrorsAmount
        {
            get => _nameErrorsAmount;
            set
            {
                _nameErrorsAmount = value;
                // Note: EnableSaving/DisableSaving removed - handled by new system
            }
        }
        
        
        public GraphView(EditorWindow editorWindow)
        {
            _editorWindow = editorWindow;
            
            _ungroupedNodes = new SerializableDictionary<string, DSNodeErrorData>();
            _groups = new SerializableDictionary<string, DSGroupErrorData>();
            _groupedNodes = new SerializableDictionary<Group, SerializableDictionary<string, DSNodeErrorData>>();
            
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
            // this.AddManipulator(CreateNodeContextualMenu("Add Node (Single Choice)", DSDialogueType.SingleChoice));
            // this.AddManipulator(CreateNodeContextualMenu("Add Node (Multiple Choice)", DSDialogueType.MultipleChoice));
            // this.AddManipulator(CreateGroupContextualMenu());
        }

        private IManipulator CreateNodeContextualMenu(string actionTitle, NodeType nodeType)
        {
            ContextualMenuManipulator contextualMenuManipulator = new ContextualMenuManipulator(
                menuEvent => menuEvent.menu.AppendAction(
                    actionTitle,
                    actionEvent => AddElement(CreateNode("DialogueName", nodeType,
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

        public NodeBase CreateNode(string nodeName, NodeType type, Vector2 mousePosition,
            bool shouldDraw = true)
        {
            Type nodeType = type switch
            {
                NodeType.SingleChoice => typeof(SimpleNode),
                NodeType.MultipleChoice => typeof(MultipleChoiceNodeBase),
                NodeType.ChoiceNode => typeof(ChoiceNode),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
            
            NodeBase nodeBase = (NodeBase)Activator.CreateInstance(nodeType);
            
            nodeBase.Initialize(nodeName, this, mousePosition);

            if (shouldDraw)
            {
                nodeBase.Draw();
            }

            AddUngroupedNode(nodeBase);
            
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
            
            AddGroup(group);
            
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

        #region Callbacks

        private void OnElementsDeleted()
        {
            deleteSelection = (operationName, askUser) =>
            {
                int count = selection.Count;
                for (int i = count -1; i >= 0; i--)
                {
                    switch (selection[i])
                    {
                        case DSGroup group:
                        {
                            List<NodeBase> nodesToDelete = new List<NodeBase>();
                            foreach (GraphElement groupElement in group.containedElements)
                            {
                                if (groupElement is not NodeBase groupNode)
                                    continue;

                                nodesToDelete.Add(groupNode);
                            }

                            for (int j = nodesToDelete.Count - 1; j >= 0; j--)
                            {
                                group.RemoveElement(nodesToDelete[j]);
                            }

                            RemoveGroup(group);
                            RemoveElement(group);
                            break;
                        }                        
                        case NodeBase node:
                        {
                            node.Group?.RemoveElement(node);
                            RemoveUngroupedNode(node);
                            
                            node.DisconnectAllPorts();
                            
                            RemoveElement(node);
                            break;
                        }
                        case Edge edge:
                        {
                            RemoveElement(edge);
                            break;
                        }
                    }
                }
                
                // Notify that graph was modified
                NotifyGraphModified();
            };
        }

        private void OnGroupElementsAdded()
        {
            elementsAddedToGroup = (group, elements) =>
            {
                foreach (GraphElement element in elements)
                {
                    if (element is not NodeBase node)
                        continue;

                    DSGroup dsGroup = (DSGroup)group;
                    
                    RemoveUngroupedNode(node);
                    AddGroupedNode(node, dsGroup);
                }
            };
        }

        private void OnGroupElementsRemoved()
        {
            elementsRemovedFromGroup = (group, elements) =>
            {
                foreach (GraphElement element in elements)
                {
                    if (element is not NodeBase node)
                        continue;

                    RemoveGroupedNode(node, group);
                    AddUngroupedNode(node);
                }
            };
        }

        private void OnGroupRenamed()
        {
            groupTitleChanged = (group, newTitle) =>
            {
                DSGroup dsGroup = (DSGroup)group;

                dsGroup.title = newTitle.RemoveSpecialCharacters();

                if (string.IsNullOrEmpty(dsGroup.title))
                {
                    if (!string.IsNullOrEmpty(dsGroup.OldTitle))
                    {
                        ++NameErrorsAmount;
                    }
                }
                else if (string.IsNullOrEmpty(dsGroup.OldTitle))
                {
                    --NameErrorsAmount;
                }

                RemoveGroup(dsGroup);
                
                dsGroup.OldTitle = dsGroup.title;
                
                AddGroup(dsGroup);
            };
        }

        private void OnGraphViewChanged()
        {
            graphViewChanged = (changes) =>
            {
                bool modified = false;
                
                if (changes.edgesToCreate != null)
                {
                    foreach (var edge in changes.edgesToCreate)
                    {
                        NodeBase nextNodeBase = (NodeBase)edge.input.node;

                        ChoiceSaveData choiceData = (ChoiceSaveData)edge.output.userData;

                        choiceData.NodeID = nextNodeBase.ID;
                    }
                    modified = changes.edgesToCreate.Count > 0;
                }

                if (changes.elementsToRemove != null)
                {
                    foreach (var element in changes.elementsToRemove)
                    {
                        if (element is not Edge edge)
                            continue;

                        ChoiceSaveData choiceData = (ChoiceSaveData)edge.output.userData;

                        choiceData.NodeID = "";
                    }
                    modified = modified || changes.elementsToRemove.Count > 0;
                }

                // Notify that graph was modified
                if (modified)
                {
                    NotifyGraphModified();
                }

                return changes;
            };
        }

        #endregion
        
        #region Repeated Elements
        
        public void AddUngroupedNode(NodeBase nodeBase)
        {
            string nodeName = nodeBase.DialogueName.ToLower();

            if (!_ungroupedNodes.TryGetValue(nodeName, out var ungroupedNode))
            {
                DSNodeErrorData nodeErrorData = new DSNodeErrorData();
                
                nodeErrorData.Nodes.Add(nodeBase);
                
                _ungroupedNodes.Add(nodeName, nodeErrorData);

                return;
            }

            List<NodeBase> ungroupedNodesList = ungroupedNode.Nodes;

            ungroupedNodesList.Add(nodeBase);

            Color errorColor = _ungroupedNodes[nodeName].ErrorData.Color;

            nodeBase.SetErrorStyle(errorColor);

            if (ungroupedNodesList.Count == 2)
            {
                
                ++NameErrorsAmount
                    ;
                ungroupedNodesList[0].SetErrorStyle(errorColor);
            }
        }

        public void RemoveUngroupedNode(NodeBase nodeBase)
        {
            string nodeName = nodeBase.DialogueName.ToLower();
             
            List<NodeBase> ungroupedNodesList = _ungroupedNodes[nodeName].Nodes;
             
            ungroupedNodesList.Remove(nodeBase);
             
            nodeBase.ResetStyle();

            if (ungroupedNodesList.Count == 1)
            {
                --NameErrorsAmount;
                
                ungroupedNodesList[0].ResetStyle();
                
                return;
            }

            if (ungroupedNodesList.Count == 0)
            {
                _ungroupedNodes.Remove(nodeName);
            }
        }

        private void AddGroup(DSGroup group)
        {
            string groupName = group.title.ToLower();

            if (!_groups.ContainsKey(groupName))
            {
                DSGroupErrorData groupErrorData = new DSGroupErrorData();

                groupErrorData.Groups.Add(group);

                _groups.Add(groupName, groupErrorData);

                return;
            }
            
            List<DSGroup> groupsList = _groups[groupName].Groups;
            
            groupsList.Add(group);
            
            Color errorColor = _groups[groupName].ErrorData.Color;
            
            group.SetErrorStyle(errorColor);

            if (groupsList.Count == 2)
            {
                ++NameErrorsAmount
                    ;
                
                groupsList[0].SetErrorStyle(errorColor);
            }
        }

        private void RemoveGroup(DSGroup group)
        {
            string oldGroupName = group.OldTitle.ToLower();

            List<DSGroup> groupsList = _groups[oldGroupName].Groups;
            
            _groups[oldGroupName].Groups.Remove(group);
            
            group.ResetStyle();

            if (groupsList.Count == 1)
            {
                --NameErrorsAmount
                    ;
                
                groupsList[0].ResetStyle();
                
                return;
            }

            if (groupsList.Count == 0)
            {
                _groups.Remove(oldGroupName);
            }
        }

        public void AddGroupedNode(NodeBase nodeBase, DSGroup group)
        {
            string nodeName = nodeBase.DialogueName.ToLower();
            
            nodeBase.Group = group;

            if (!_groupedNodes.ContainsKey(group))
            {
                _groupedNodes.Add(group, new SerializableDictionary<string, DSNodeErrorData>());
            }

            if (!_groupedNodes[group].ContainsKey(nodeName))
            {
                DSNodeErrorData nodeErrorData = new DSNodeErrorData();

                nodeErrorData.Nodes.Add(nodeBase);
                
                _groupedNodes[group].Add(nodeName, nodeErrorData);
                
                return;
            }
            
            List<NodeBase> groupedNodesList = _groupedNodes[group][nodeName].Nodes;
            
            groupedNodesList.Add(nodeBase);

            Color errorColor = _groupedNodes[group][nodeName].ErrorData.Color;

            nodeBase.SetErrorStyle(errorColor);

            if (groupedNodesList.Count == 2)
            {
                ++NameErrorsAmount
                    ;
                
                groupedNodesList[0].SetErrorStyle(errorColor);
            }
        }

        public void RemoveGroupedNode(NodeBase nodeBase, Group group)
        {
            string nodeName = nodeBase.DialogueName.ToLower();

            nodeBase.Group = null;

            List<NodeBase> groupedNodesList = _groupedNodes[group][nodeName].Nodes;

            groupedNodesList.Remove(nodeBase);
            
            nodeBase.ResetStyle();

            if (groupedNodesList.Count == 1)
            {
                --NameErrorsAmount
                    ;
                
                groupedNodesList[0].ResetStyle();
                
                return;
            }

            if (groupedNodesList.Count == 0)
            {
                _groupedNodes[group].Remove(nodeName);

                if (_groupedNodes[group].Count == 0)
                {
                    _groupedNodes.Remove(group);
                }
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
            
            _groups.Clear();
            _groupedNodes.Clear();
            _ungroupedNodes.Clear();

            NameErrorsAmount = 0;
        }

        public void ToggleMiniMap()
        {
            _minimap.visible = !_minimap.visible;
        }

        #endregion
    }
}