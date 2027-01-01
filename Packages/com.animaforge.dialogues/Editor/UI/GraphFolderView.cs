using System;
using UnityEditor;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.UI.Toolbar
{
    /// <summary>
    /// A folder of the graph list: a header that opens and closes what is inside. Alt + click does the same to
    /// every folder underneath.
    /// </summary>
    public class GraphFolderView : VisualElement
    {
        private const string CLOSED_ARROW = "▶";
        private const string OPEN_ARROW = "▼";

        private readonly Action<GraphFolderView> _onChanged;
        private readonly Label _arrow;
        private readonly Image _icon;

        /// <summary>Folder path, or another name that identifies the folder.</summary>
        public string Key { get; }

        /// <summary>Sub-folders and graphs go here.</summary>
        public VisualElement Content { get; }

        public bool IsExpanded { get; private set; }

        public string Title { get; }

        public GraphFolderView(string key, string title, string headerTooltip, Action<GraphFolderView> onChanged)
        {
            Key = key;
            Title = title;
            _onChanged = onChanged;
            AddToClassList("ds-graph-folder");

            var header = new VisualElement { tooltip = $"{headerTooltip}\nAlt + click: also every folder inside" };
            header.AddToClassList("ds-graph-folder__header");

            _arrow = new Label(CLOSED_ARROW);
            _arrow.AddToClassList("ds-graph-folder__arrow");
            header.Add(_arrow);

            _icon = new Image();
            _icon.AddToClassList("ds-graph-folder__icon");
            header.Add(_icon);

            var label = new Label(title);
            label.AddToClassList("ds-graph-folder__name");
            header.Add(label);

            header.RegisterCallback<ClickEvent>(evt => Toggle(evt.altKey));

            Content = new VisualElement();
            Content.AddToClassList("ds-graph-folder__content");

            Add(header);
            Add(Content);

            Apply(false);
        }

        /// <summary>
        /// Open a closed folder or close an open one, with <paramref name="includeChildren"/> also all below it.
        /// </summary>
        public void Toggle(bool includeChildren)
        {
            bool expand = !IsExpanded;

            if (includeChildren)
                Content.Query<GraphFolderView>().ForEach(child => child.SetExpanded(expand));

            SetExpanded(expand);
        }

        public void SetExpanded(bool expanded)
        {
            if (IsExpanded == expanded)
                return;

            Apply(expanded);
            _onChanged?.Invoke(this);
        }

        /// <summary>
        /// Show the content for now, whatever <see cref="IsExpanded"/> says. Nothing is remembered.
        /// </summary>
        public void ShowOpen(bool open) => Draw(open || IsExpanded);

        private void Apply(bool expanded)
        {
            IsExpanded = expanded;
            Draw(expanded);
        }

        private void Draw(bool open)
        {
            Content.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            _arrow.text = open ? OPEN_ARROW : CLOSED_ARROW;
            _icon.image = EditorGUIUtility.IconContent(open ? "FolderOpened Icon" : "Folder Icon").image;
        }
    }
}
