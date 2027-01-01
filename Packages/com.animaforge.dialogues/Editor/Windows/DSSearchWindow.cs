using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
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
                new SearchTreeGroupEntry(new GUIContent("Create Element"))
            };

            AddNodeEntries(searchTreeEntries);

            searchTreeEntries.Add(new SearchTreeGroupEntry(new GUIContent("Dialogue Group"), 1));
            searchTreeEntries.Add(new SearchTreeEntry(new GUIContent("Single Group", _indentationIcon))
            {
                level = 2,
                userData = new Group()
            });

            return searchTreeEntries;
        }

        /// <summary>
        /// Adds one entry per node type found by <see cref="NodeRegistry"/>. Every segment of a menu path
        /// except the last becomes a group, created once, so "Dialogue Node/Text Node" lists under "Dialogue Node".
        /// </summary>
        private void AddNodeEntries(List<SearchTreeEntry> searchTreeEntries)
        {
            HashSet<string> createdGroups = new HashSet<string>();

            foreach (NodeRegistry.Entry entry in NodeRegistry.Entries.Where(e => !e.Hidden))
            {
                string[] segments = entry.MenuPath
                    .Split('/')
                    .Select(segment => segment.Trim())
                    .Where(segment => segment.Length > 0)
                    .ToArray();

                if (segments.Length == 0)
                    segments = new[] { entry.TypeId };

                string groupPath = string.Empty;
                for (int i = 0; i < segments.Length - 1; i++)
                {
                    groupPath = i == 0 ? segments[i] : $"{groupPath}/{segments[i]}";
                    if (createdGroups.Add(groupPath))
                        searchTreeEntries.Add(new SearchTreeGroupEntry(new GUIContent(segments[i]), i + 1));
                }

                searchTreeEntries.Add(new SearchTreeEntry(new GUIContent(segments[^1], _indentationIcon))
                {
                    level = segments.Length,
                    userData = entry.TypeId
                });
            }
        }

        public bool OnSelectEntry(SearchTreeEntry searchTreeEntry, SearchWindowContext context)
        {
            Vector2 localMousePosition = _graphView.GetLocalMousePosition(context.screenMousePosition, true);
            
            switch (searchTreeEntry.userData)
            {
                case string typeId:
                {
                    NodeBase nodeBase = _graphView.CreateNode(typeId, localMousePosition);
                    if (nodeBase == null)
                        return false;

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