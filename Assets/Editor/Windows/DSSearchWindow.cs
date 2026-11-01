using System.Collections.Generic;
using AnimaForge.Dialogues.Data;
using AnimaForge.Dialogues.Editor.Elements;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using GraphView = AnimaForge.Dialogues.Editor.Elements.GraphView;

namespace AnimaForge.Dialogues.Editor.Windows
{
    public class DSSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private GraphView _graphView;
        private Texture2D _indentationIcon;
        
        
        public void Initialize(GraphView graphView)
        {
            _graphView = graphView;

            _indentationIcon = new Texture2D(1, 1);
            _indentationIcon.SetPixel(0, 0, Color.clear);
            _indentationIcon.Apply();
        }
        
        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            List<SearchTreeEntry> searchTreeEntries = new List<SearchTreeEntry>()
            {
                new SearchTreeGroupEntry(new GUIContent("Create Element")),
                new SearchTreeGroupEntry(new GUIContent("Dialogue Node"), 1),
                new SearchTreeEntry(new GUIContent("Default Choice", _indentationIcon))
                {
                    level = 2,
                    userData = NodeType.Default
                },
                new SearchTreeEntry(new GUIContent("Event Node", _indentationIcon))
                {
                    level = 2,
                    userData = NodeType.Event
                },
                new SearchTreeGroupEntry(new GUIContent("Dialogue Group"), 1),
                new SearchTreeEntry(new GUIContent("Single Group", _indentationIcon))
                {
                    level = 2,
                    userData = new Group()
                }
            };
            
            return searchTreeEntries;
        }

        public bool OnSelectEntry(SearchTreeEntry searchTreeEntry, SearchWindowContext context)
        {
            Vector2 localMousePosition = _graphView.GetLocalMousePosition(context.screenMousePosition, true);
            
            switch (searchTreeEntry.userData)
            {
                case NodeType.Default:
                {
                    NodeBase nodeBase = _graphView.CreateNode(NodeType.Default, localMousePosition);
                    _graphView.AddElement(nodeBase);
                    return true;
                }
                case NodeType.Event:
                {
                    NodeBase nodeBase = _graphView.CreateNode(NodeType.Event, localMousePosition);
                    _graphView.AddElement(nodeBase);
                    return true;
                }
                case Group _:
                {
                    _graphView.CreateGroup("DialogueGroup", localMousePosition);
                    return true;
                }
                
                default:
                    return false;
            }
        }
    }
}