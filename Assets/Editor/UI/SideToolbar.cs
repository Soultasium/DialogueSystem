using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Utilities.Extensions;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using AnimaForge.Dialogues.Editor.Utilities.System;
using AnimaForge.Dialogues.Editor.Utilities.Text;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.UI.Toolbar
{
    /// <summary>
    /// Side toolbar for the dialogue graph editor.
    /// Handles graph selection, creation, and displays dirty state.
    /// </summary>
    public class SideToolbar : VisualElement
    {
        private const string DEFAULT_GRAPH_NAME = "NewDialogueGraph";
        private const string UNFOLD_ICON = "\u2192"; // →
        private const string FOLD_ICON = "\u2190";   // ←
        private const string DIRTY_INDICATOR = "*";
        private const string UNSAVED_GRAPH_PATH = "__UNSAVED__";
        private const string NO_GRAPH_PLACEHOLDER = "No graph loaded";
        
        private const float COLLAPSED_WIDTH = 40f;
        private const float DEFAULT_EXPANDED_WIDTH = 300f;
        private const float MIN_WIDTH = 150f;
        private const float MAX_WIDTH = 500f;
        private const string DROP_TARGET_CLASS = "ds-toolbar__main-container--drop";
        private const string UNSORTED_FOLDER_KEY = "__UNSORTED__";
        private const string MOVED_GRAPH_KEY = "AnimaForge.Dialogues.MovedGraph";
        private const string MOVE_TARGET_CLASS = "ds-graph-folder--drop";
        private const float DRAG_START_DISTANCE = 6f;
        private const string ACTIVE_PATH_CLASS = "ds-graph-folder--active-path";
        private const string FILTERED_OUT_CLASS = "ds-graph-list--filtered-out";
        private const string EXPANDED_FOLDERS_KEY = "AnimaForge.Dialogues.ExpandedFolders";

        private readonly DSEditorConfig _config;
        private readonly GraphRepository _repository;
        private readonly Action<string> _onGraphSelected;
        private readonly Action _onNewGraphRequested;
        private readonly Func<bool> _isDirtyFunc;
        private readonly Func<string> _getCurrentGraphPathFunc;
        private readonly Func<string> _getCurrentGraphNameFunc;

        private TextField _graphNameField;
        private Button _pingAssetButton;
        private Button _saveButton;
        private Button _saveAsButton;
        private Button _exportButton;
        private Button _toggleButton;
        private Button _newGraphButton;
        private TextField _searchField;
        private Label _noResultsLabel;
        private string _searchText = string.Empty;
        private ScrollView _graphListScrollView;
        private VisualElement _graphListContainer;
        private VisualElement _contentContainer;
        private VisualElement _toolbarContent;

        private float _expandedWidth = DEFAULT_EXPANDED_WIDTH;
        private bool _isExpanded = true;
        private bool _isResizing = false;
        private Vector2 _lastMousePosition;

        private List<GraphListItem> _graphItems = new List<GraphListItem>();
        private VisualElement _moveTarget; // highlighted while a graph of the list is dragged
        private string _activeGraphPath;
        
        // Track current unsaved graph info
        private GraphListItem _unsavedGraphItem;
        private string _currentUnsavedGraphName;
        
        // Track name editing
        private string _nameBeforeEdit;
        
        // Track if we have a graph loaded
        private bool _hasGraph = false;

        // Track unsaved changes, so the unfold button can show them while the panel is folded
        private bool _isGraphDirty = false;

        public event Action OnSaveRequested;
        public event Action OnSaveAsRequested;
        public event Action OnExportRequested;
        public event Action<string> OnRenameRequested;

        /// <summary>A graph of the list was dragged onto a folder: its path and that folder's.</summary>
        public event Action<string, string> OnMoveRequested;

        public SideToolbar(
            DSEditorConfig config,
            GraphRepository repository,
            Action<string> onGraphSelected,
            Action onNewGraphRequested,
            Func<bool> isDirtyFunc,
            Func<string> getCurrentGraphPathFunc,
            Func<string> getCurrentGraphNameFunc = null)
        {
            _config = config;
            _repository = repository;
            _onGraphSelected = onGraphSelected;
            _onNewGraphRequested = onNewGraphRequested;
            _isDirtyFunc = isDirtyFunc;
            _getCurrentGraphPathFunc = getCurrentGraphPathFunc;
            _getCurrentGraphNameFunc = getCurrentGraphNameFunc;

            this.AddStyleSheets("DialogueSystem/Styles/DSSidePanelStyles.uss");
            AddToClassList("ds-toolbar__main-container");

            BuildUI();
            RefreshGraphList();
            
            // Start in empty state
            SetEmptyState();
        }

        /// <summary>
        /// Let graph assets be dragged onto the bar.
        /// </summary>
        /// <param name="findGraphs">Picks the graphs out of the dragged objects; the drop is refused without one.</param>
        public void AcceptGraphDrops(Func<IEnumerable<UnityEngine.Object>, List<DSDialogueGraphData>> findGraphs,
            Action<IReadOnlyList<DSDialogueGraphData>> onDropped)
        {
            RegisterCallback<DragUpdatedEvent>(evt =>
            {
                // A graph of this list is moved; one from elsewhere is opened.
                if (DragAndDrop.GetGenericData(MOVED_GRAPH_KEY) is string)
                {
                    string folder = GetMoveFolder(evt.target as VisualElement);
                    DragAndDrop.visualMode = folder != null ? DragAndDropVisualMode.Move : DragAndDropVisualMode.Rejected;
                    HighlightMoveTarget(folder);
                    evt.StopPropagation();
                    return;
                }

                bool accepted = findGraphs(DragAndDrop.objectReferences).Count > 0;
                DragAndDrop.visualMode = accepted ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
                EnableInClassList(DROP_TARGET_CLASS, accepted);
                evt.StopPropagation();
            });

            RegisterCallback<DragPerformEvent>(evt =>
            {
                if (DragAndDrop.GetGenericData(MOVED_GRAPH_KEY) is string movedPath)
                {
                    string folder = GetMoveFolder(evt.target as VisualElement);
                    HighlightMoveTarget(null);
                    evt.StopPropagation();

                    if (folder != null)
                    {
                        DragAndDrop.AcceptDrag();
                        EditorApplication.delayCall += () => OnMoveRequested?.Invoke(movedPath, folder);
                    }

                    return;
                }

                List<DSDialogueGraphData> graphs = findGraphs(DragAndDrop.objectReferences);
                RemoveFromClassList(DROP_TARGET_CLASS);
                evt.StopPropagation();

                if (graphs.Count == 0)
                    return;

                DragAndDrop.AcceptDrag();

                // A dialog opened inside the drop event would leave the drag hanging.
                EditorApplication.delayCall += () => onDropped(graphs);
            });

            // Also raised when the pointer moves between the bar's own elements.
            RegisterCallback<DragLeaveEvent>(evt =>
            {
                if (worldBound.Contains(evt.mousePosition))
                    return;

                RemoveFromClassList(DROP_TARGET_CLASS);
                HighlightMoveTarget(null);
            });

            RegisterCallback<DragExitedEvent>(_ =>
            {
                RemoveFromClassList(DROP_TARGET_CLASS);
                HighlightMoveTarget(null);
            });
        }

        private void BuildUI()
        {
            // Top toolbar
            var toolbar = new VisualElement();
            toolbar.AddToClassList("ds-side-toolbar__header");

            // Container for content that should shrink/hide
            _toolbarContent = new VisualElement();
            _toolbarContent.AddToClassList("ds-side-toolbar__header-content");

            // Graph name field - editable
            _graphNameField = new TextField();
            _graphNameField.AddToClassList("ds-toolbar__name-field");
            _graphNameField.selectAllOnFocus = true;
            _graphNameField.selectAllOnMouseUp = true;
            _graphNameField.focusable = true;
            
            // Track when editing starts
            _graphNameField.RegisterCallback<FocusInEvent>(evt =>
            {
                if (!_hasGraph) return;
                // Store the current name (without dirty indicator)
                _nameBeforeEdit = _graphNameField.value.TrimEnd('*').Trim();
            });
            
            // Handle editing complete on blur
            _graphNameField.RegisterCallback<FocusOutEvent>(evt =>
            {
                if (!_hasGraph) return;
                OnNameEditComplete();
            });
            
            // Handle Enter key
            _graphNameField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (!_hasGraph) return;
                
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    OnNameEditComplete();
                    _graphNameField.Blur();
                    evt.StopPropagation();
                }
                else if (evt.keyCode == KeyCode.Escape)
                {
                    // Cancel editing - restore original name
                    bool isDirty = _isDirtyFunc?.Invoke() ?? false;
                    _graphNameField.value = isDirty ? $"{_nameBeforeEdit}*" : _nameBeforeEdit;
                    _graphNameField.Blur();
                    evt.StopPropagation();
                }
            });
            
            _pingAssetButton = new Button(() =>
            {
                FocusActiveGraph();
                PingCurrentAsset();
            })
            {
                tooltip = "Show the open graph in this list and in the Project window"
            };
            _pingAssetButton.AddToClassList("ds-toolbar__ping-button");

            var pingIcon = new Image();
            pingIcon.AddToClassList("ds-toolbar__ping-icon");
            _pingAssetButton.Add(pingIcon);
            
            _saveButton = new Button(() => OnSaveRequested?.Invoke())
            {
                text = "Save"
            };
            _saveButton.AddToClassList("ds-toolbar__save-button");

            _saveAsButton = new Button(() => OnSaveAsRequested?.Invoke())
            {
                text = "Save As"
            };
            _saveAsButton.AddToClassList("ds-toolbar__save-as-button");

            _exportButton = new Button(() => OnExportRequested?.Invoke())
            {
                text = "Export",
                tooltip = "Export the graph as a readable Dialogue Graph Asset"
            };
            _exportButton.AddToClassList("ds-toolbar__save-as-button");

            // Toggle button on the RIGHT (outside content wrapper)
            _toggleButton = new Button(ToggleExpanded)
            {
                text = FOLD_ICON
            };
            _toggleButton.AddToClassList("ds-toolbar__toggle-button");

            // Add to content wrapper
            _toolbarContent.Add(_graphNameField);
            _toolbarContent.Add(_pingAssetButton);
            _toolbarContent.Add(_saveButton);
            _toolbarContent.Add(_saveAsButton);
            _toolbarContent.Add(_exportButton);
            
            // Add content wrapper and toggle to toolbar
            toolbar.Add(_toolbarContent);
            toolbar.Add(_toggleButton);

            Add(toolbar);

            // Resize handle
            AddResizeHandle();

            // Content container (collapsible)
            _contentContainer = new VisualElement();
            _contentContainer.AddToClassList("ds-toolbar__content");

            // New graph button
            _newGraphButton = new Button(OnNewGraphClicked)
            {
                text = "+ New Graph"
            };

            _searchField = new TextField();
            _searchField.AddToClassList("ds-toolbar__search-field");
            _searchField.textEdition.placeholder = "Graph or folder name";
            _searchField.RegisterValueChangedCallback(evt => Search(evt.newValue));
            _searchField.RegisterCallback<KeyDownEvent>(OnSearchKeyDown, TrickleDown.TrickleDown);
            _contentContainer.Add(_searchField);

            _noResultsLabel = new Label("No graphs found");
            _noResultsLabel.AddToClassList("ds-toolbar__no-results");
            _noResultsLabel.style.display = DisplayStyle.None;
            _contentContainer.Add(_noResultsLabel);

            // Graph list
            _graphListScrollView = new ScrollView(ScrollViewMode.Vertical);
            _graphListScrollView.AddToClassList("ds-toolbar__scroll-view");

            _graphListContainer = new VisualElement();
            _graphListContainer.AddToClassList("ds-toolbar__graph-list");
            _graphListScrollView.Add(_graphListContainer);

            _contentContainer.Add(_graphListScrollView);

            Add(_contentContainer);

            // Refresh button at bottom
            var refreshButton = new Button(RefreshGraphList)
            {
                text = "↻ Refresh"
            };
            refreshButton.AddToClassList("ds-toolbar__refresh-button");
            _newGraphButton.AddToClassList("ds-toolbar__new-button");
            _contentContainer.Add(_newGraphButton);
            _contentContainer.Add(refreshButton);
        }
        
        private void PingCurrentAsset()
        {
            if (string.IsNullOrEmpty(_activeGraphPath) || _activeGraphPath == UNSAVED_GRAPH_PATH)
                return;

            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(_activeGraphPath);
            if (asset == null) return;

            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
            ProjectWindowUtil.ShowCreatedAsset(asset);
        }

        private void AddResizeHandle()
        {
            var resizeHandle = new VisualElement();
            resizeHandle.AddToClassList("ds-toolbar__resize-handle");

            var cursor = UnityDefaultCursor.DefaultCursor(UnityDefaultCursor.CursorType.ResizeHorizontal);
            resizeHandle.style.cursor = new StyleCursor(cursor);

            resizeHandle.RegisterCallback<MouseDownEvent>(evt =>
            {
                _isResizing = true;
                _lastMousePosition = evt.mousePosition;
                resizeHandle.CaptureMouse();
            });

            resizeHandle.RegisterCallback<MouseMoveEvent>(evt =>
            {
                if (!_isResizing) return;

                float delta = evt.mousePosition.x - _lastMousePosition.x;
                float newWidth = resolvedStyle.width + delta;
                _expandedWidth = Mathf.Clamp(newWidth, MIN_WIDTH, MAX_WIDTH);

                if (_isExpanded)
                {
                    style.width = _expandedWidth;
                }

                _lastMousePosition = evt.mousePosition;

                // Auto-collapse/expand based on drag
                if (_isExpanded && newWidth < COLLAPSED_WIDTH + 20f)
                {
                    SetExpanded(false);
                }
                else if (!_isExpanded && newWidth > COLLAPSED_WIDTH + 20f)
                {
                    SetExpanded(true);
                }
            });

            resizeHandle.RegisterCallback<MouseUpEvent>(evt =>
            {
                _isResizing = false;
                resizeHandle.ReleaseMouse();
            });

            Add(resizeHandle);
        }

        private void ToggleExpanded()
        {
            SetExpanded(!_isExpanded);
        }

        private void SetExpanded(bool expanded)
        {
            _isExpanded = expanded;
            style.width = _isExpanded ? _expandedWidth : COLLAPSED_WIDTH;
            _contentContainer.style.display = _isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
            _toggleButton.text = _isExpanded ? FOLD_ICON : UNFOLD_ICON;
            // Note: buttons are hidden via overflow:hidden on toolbarContent, not manually
            RefreshToggleButtonState();
        }

        /// <summary>
        /// While the panel is folded the Save button is hidden, so the unfold button takes over its unsaved highlight.
        /// </summary>
        private void RefreshToggleButtonState()
        {
            _toggleButton.EnableInClassList("ds-toolbar__toggle-button--dirty", !_isExpanded && _hasGraph && _isGraphDirty);
        }

        /// <summary>
        /// Set the toolbar to empty state (no graph loaded)
        /// </summary>
        private void SetEmptyState()
        {
            _hasGraph = false;
            _isGraphDirty = false;
            RefreshToggleButtonState();
            _graphNameField.value = NO_GRAPH_PLACEHOLDER;
            _graphNameField.SetEnabled(false);
            _pingAssetButton.SetEnabled(false);
            _saveButton.SetEnabled(false);
            _saveAsButton.SetEnabled(false);
            _exportButton.SetEnabled(false);
            _saveButton.RemoveFromClassList("ds-toolbar__save-button--dirty");
        }

        /// <summary>
        /// Set the toolbar to active state (graph is loaded)
        /// </summary>
        private void SetActiveState()
        {
            _hasGraph = true;
            _graphNameField.SetEnabled(true);
            _saveButton.SetEnabled(true);
            _saveAsButton.SetEnabled(true);
            _exportButton.SetEnabled(true);
            
            // Only enable ping if the graph is actually saved to disk
            bool isSaved = !string.IsNullOrEmpty(_activeGraphPath) && _activeGraphPath != UNSAVED_GRAPH_PATH;
            _pingAssetButton.SetEnabled(isSaved);
        }

        private void OnNameEditComplete()
        {
            if (!_hasGraph) return;
            
            // Get the new name (remove dirty indicator if present)
            string newName = _graphNameField.value.TrimEnd('*').Trim();
            
            // Check if name actually changed
            if (string.IsNullOrEmpty(newName) || newName == _nameBeforeEdit || newName == NO_GRAPH_PLACEHOLDER)
            {
                // Restore the display (with dirty indicator if needed)
                bool isDirty = _isDirtyFunc?.Invoke() ?? false;
                _graphNameField.value = isDirty ? $"{_nameBeforeEdit}*" : _nameBeforeEdit;
                return;
            }
            
            // Request rename
            OnRenameRequested?.Invoke(newName);
        }

        private void OnNewGraphClicked()
        {
            _onNewGraphRequested?.Invoke();
        }

        public void RefreshGraphList()
        {
            Vector2 scrolledTo = _graphListScrollView.scrollOffset;

            _graphListContainer.Clear();
            _graphItems.Clear();
            _unsavedGraphItem = null;

            DSGraphFolder root = _repository.GetGraphTree();
            var expanded = new HashSet<string>(SessionState.GetString(EXPANDED_FOLDERS_KEY, string.Empty).Split('\n'));

            // Folders on top, the Unsorted one last among them, then the graphs that are in no folder.
            foreach (DSGraphFolder folder in root.Folders)
                _graphListContainer.Add(CreateFolderView(folder, expanded));

            var unsorted = new GraphFolderView(UNSORTED_FOLDER_KEY, "Unsorted",
                $"Graphs outside {_config.GraphsPath}", RememberExpanded);
            unsorted.AddToClassList("ds-graph-folder--unsorted");

            foreach (DSGraphInfo graph in _repository.GetUnsortedGraphs())
                unsorted.Content.Add(CreateGraphItem(graph));

            unsorted.SetExpanded(expanded.Contains(UNSORTED_FOLDER_KEY));
            _graphListContainer.Add(unsorted);

            foreach (DSGraphInfo graph in root.Graphs)
                _graphListContainer.Add(CreateGraphItem(graph));

            // Add unsaved graph item if we have one
            UpdateUnsavedGraphItem();
            HighlightActivePath();
            Search(_searchField.value);

            // The new items have no size until the next layout.
            _graphListScrollView.schedule.Execute(() => _graphListScrollView.scrollOffset = scrolledTo);
        }

        /// <summary>
        /// Show only the graphs whose name, or a folder around them, contains the text. Folders with matches are
        /// shown open while searching. An empty text shows the whole list again.
        /// </summary>
        public void Search(string text)
        {
            _searchText = text?.Trim() ?? string.Empty;
            _searchField.SetValueWithoutNotify(text ?? string.Empty);

            int matches = Filter(_graphListContainer, false);

            _noResultsLabel.style.display =
                _searchText.Length > 0 && matches == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ClearSearch() => Search(string.Empty);

        private void OnSearchKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                ClearSearch();
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                GraphListItem first = _graphListContainer.Query<GraphListItem>().ToList().Find(IsShown);

                if (first != null)
                    OnGraphItemClicked(first.GraphInfo);

                evt.StopPropagation();
            }
        }

        // Whether the search shows the item: neither it nor a folder around it is filtered out.
        private bool IsShown(VisualElement item)
        {
            for (VisualElement element = item; element != _graphListContainer; element = element.parent)
            {
                if (element.ClassListContains(FILTERED_OUT_CLASS))
                    return false;
            }

            return true;
        }

        // Returns how many graphs below the container are shown.
        private int Filter(VisualElement container, bool folderMatched)
        {
            int matches = 0;

            foreach (VisualElement child in container.Children())
            {
                bool shown;

                if (child is GraphFolderView folder)
                {
                    bool nameMatches = _searchText.Length > 0 && Matches(folder.Title);
                    int inside = Filter(folder.Content, folderMatched || nameMatches);

                    matches += inside;
                    shown = _searchText.Length == 0 || nameMatches || folderMatched || inside > 0;
                    folder.ShowOpen(_searchText.Length > 0 && (inside > 0 || nameMatches));
                }
                else if (child is GraphListItem item)
                {
                    shown = _searchText.Length == 0 || folderMatched || Matches(item.GraphInfo.Name);

                    if (shown)
                        matches++;
                }
                else
                {
                    continue;
                }

                child.EnableInClassList(FILTERED_OUT_CLASS, !shown);
            }

            return matches;
        }

        private bool Matches(string name) => name.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>
        /// Open the folders around the open graph and scroll the list to it.
        /// </summary>
        public void FocusActiveGraph()
        {
            ClearSearch(); // the graph may be filtered out

            GraphListItem item = FindActiveItem();

            // The asset may be newer than the list.
            if (item == null)
            {
                RefreshGraphList();
                item = FindActiveItem();
            }

            if (item == null)
                return;

            Reveal(item);

            // Opened folders have no size until the next layout.
            _graphListScrollView.schedule.Execute(() => _graphListScrollView.ScrollTo(item)).StartingIn(50);
        }

        private GraphListItem FindActiveItem() =>
            _graphItems.Find(item => item.GraphInfo.Path == _activeGraphPath);

        // Colours the folders that lead to the open graph.
        private void HighlightActivePath()
        {
            _graphListContainer.Query<GraphFolderView>()
                .ForEach(folder => folder.RemoveFromClassList(ACTIVE_PATH_CLASS));

            for (VisualElement element = FindActiveItem()?.parent; element != null; element = element.parent)
            {
                if (element is GraphFolderView folder)
                    folder.AddToClassList(ACTIVE_PATH_CLASS);
            }
        }

        private GraphFolderView CreateFolderView(DSGraphFolder folder, ICollection<string> expanded)
        {
            var view = new GraphFolderView(folder.Path, folder.Name, folder.Path, RememberExpanded);

            foreach (DSGraphFolder subFolder in folder.Folders)
                view.Content.Add(CreateFolderView(subFolder, expanded));

            foreach (DSGraphInfo graph in folder.Graphs)
                view.Content.Add(CreateGraphItem(graph));

            view.SetExpanded(expanded.Contains(folder.Path));
            return view;
        }

        private GraphListItem CreateGraphItem(DSGraphInfo graph)
        {
            var item = new GraphListItem(graph, OnGraphItemClicked, OnGraphItemDelete) { tooltip = graph.Path };
            _graphItems.Add(item);
            MakeDraggable(item, graph.Path);

            if (graph.Path == _activeGraphPath)
            {
                item.SetActive(true);
                item.SetDirty(_isGraphDirty);
            }

            return item;
        }

        /// <summary>
        /// Keep track of the open graph when it, or a folder around it, moved. The list is not rebuilt.
        /// </summary>
        public void FollowMove(string oldPath, string newPath) =>
            _activeGraphPath = GraphRepository.Relocate(_activeGraphPath, oldPath, newPath);

        /// <summary>
        /// A graph asset moved: list it at its new place, opened up so it can be seen.
        /// </summary>
        public void OnGraphMoved(string oldPath, string newPath)
        {
            if (_activeGraphPath == oldPath)
                _activeGraphPath = newPath;

            RefreshGraphList();

            GraphListItem moved = _graphItems.Find(item => item.GraphInfo.Path == newPath);

            if (moved != null)
                Reveal(moved);
        }

        /// <summary>
        /// The folder a graph dropped on <paramref name="target"/> goes to: the folder under the pointer, the graphs
        /// folder for the rest of the list, or null where nothing can be moved to.
        /// </summary>
        public string GetMoveFolder(VisualElement target)
        {
            for (VisualElement element = target; element != null; element = element.parent)
            {
                if (element is GraphFolderView folder)
                    return folder.Key == UNSORTED_FOLDER_KEY ? null : folder.Key;

                if (element == _graphListScrollView)
                    return _config.GraphsPath;
            }

            return null;
        }

        // Dragging an item starts an ordinary asset drag, so it can also be dropped on a field or a Project folder.
        private static void MakeDraggable(VisualElement item, string path)
        {
            Vector2 pressedAt = default;
            bool pressed = false;

            item.RegisterCallback<PointerDownEvent>(evt =>
            {
                pressed = evt.button == 0;
                pressedAt = evt.position;
            }, TrickleDown.TrickleDown);

            item.RegisterCallback<PointerUpEvent>(_ => pressed = false, TrickleDown.TrickleDown);

            item.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!pressed || (evt.pressedButtons & 1) == 0 ||
                    Vector2.Distance(pressedAt, evt.position) < DRAG_START_DISTANCE)
                    return;

                pressed = false;

                var asset = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(path);

                if (asset == null)
                    return;

                // The button holds the pointer; letting go also keeps the drag from counting as a click.
                if (evt.target is VisualElement target)
                    target.ReleasePointer(evt.pointerId);

                DragAndDrop.PrepareStartDrag();
                DragAndDrop.objectReferences = new UnityEngine.Object[] { asset };
                DragAndDrop.SetGenericData(MOVED_GRAPH_KEY, path);
                DragAndDrop.StartDrag(asset.name);
            }, TrickleDown.TrickleDown);
        }

        private void HighlightMoveTarget(string folder)
        {
            VisualElement target = null;

            if (folder != null)
            {
                GraphFolderView view = _graphListContainer.Query<GraphFolderView>().Where(f => f.Key == folder).First();
                target = view != null ? (VisualElement)view : _graphListScrollView;
            }

            _moveTarget?.RemoveFromClassList(MOVE_TARGET_CLASS);
            _moveTarget = target;
            _moveTarget?.AddToClassList(MOVE_TARGET_CLASS);
        }

        // Which folders are open survives refreshing the list and recompiling.
        private void RememberExpanded(GraphFolderView changed)
        {
            var expanded = new HashSet<string>(SessionState.GetString(EXPANDED_FOLDERS_KEY, string.Empty).Split('\n'));

            if (changed.IsExpanded)
                expanded.Add(changed.Key);
            else
                expanded.Remove(changed.Key);

            SessionState.SetString(EXPANDED_FOLDERS_KEY, string.Join("\n", expanded));
        }

        // Opens the folders around the item, so it can be seen.
        private static void Reveal(VisualElement item)
        {
            for (VisualElement element = item.parent; element != null; element = element.parent)
            {
                if (element is GraphFolderView folder)
                    folder.SetExpanded(true);
            }
        }

        /// <summary>
        /// Update or create the unsaved graph item in the list
        /// </summary>
        private void UpdateUnsavedGraphItem()
        {
            string currentPath = _getCurrentGraphPathFunc?.Invoke();
            string currentName = _getCurrentGraphNameFunc?.Invoke() ?? _currentUnsavedGraphName;
            bool isDirty = _isDirtyFunc?.Invoke() ?? false;
            
            // If we have a saved path and it's not marked as unsaved, we don't need an unsaved item
            if (!string.IsNullOrEmpty(currentPath) && currentPath != UNSAVED_GRAPH_PATH)
            {
                // Remove unsaved item if it exists
                if (_unsavedGraphItem != null)
                {
                    _graphListContainer.Remove(_unsavedGraphItem);
                    _graphItems.Remove(_unsavedGraphItem);
                    _unsavedGraphItem = null;
                }
                return;
            }

            // We have an unsaved graph - create or update the item
            if (!string.IsNullOrEmpty(currentName))
            {
                _currentUnsavedGraphName = currentName;
                
                if (_unsavedGraphItem == null)
                {
                    // Create new unsaved graph info
                    var unsavedInfo = new DSGraphInfo
                    {
                        Name = currentName,
                        Path = UNSAVED_GRAPH_PATH,
                        LastModified = 0
                    };

                    _unsavedGraphItem = new GraphListItem(
                        unsavedInfo, 
                        OnUnsavedGraphItemClicked, 
                        null,  // Can't delete unsaved graph from list
                        isUnsaved: true);
                    
                    // Insert at the top of the list
                    _graphListContainer.Insert(0, _unsavedGraphItem);
                    _graphItems.Insert(0, _unsavedGraphItem);
                }
                else
                {
                    // Update existing item name
                    _unsavedGraphItem.UpdateName(currentName);
                }

                // Set active and dirty state
                if (_activeGraphPath == null || _activeGraphPath == UNSAVED_GRAPH_PATH)
                {
                    _unsavedGraphItem.SetActive(true);
                    _unsavedGraphItem.SetDirty(isDirty);
                }
            }
        }

        private void OnUnsavedGraphItemClicked(DSGraphInfo graphInfo)
        {
            // Already on the unsaved graph, nothing to do
        }

        private void OnGraphItemClicked(DSGraphInfo graphInfo)
        {
            if (graphInfo.Path == _activeGraphPath)
                return;

            _onGraphSelected?.Invoke(graphInfo.Path);
        }

        private void OnGraphItemDelete(DSGraphInfo graphInfo)
        {
            bool confirm = EditorUtility.DisplayDialog(
                "Delete Graph",
                $"Are you sure you want to delete '{graphInfo.Name}'?\n\nThis action cannot be undone.",
                "Delete",
                "Cancel");

            if (confirm)
            {
                _repository.DeleteGraph(graphInfo.Path);
                
                if (graphInfo.Path == _activeGraphPath)
                {
                    _activeGraphPath = null;
                    SetEmptyState();
                }
                
                RefreshGraphList();
            }
        }

        public void SetActiveGraph(string graphPath)
        {
            _activeGraphPath = graphPath;
            SetActiveState();

            foreach (var item in _graphItems)
            {
                bool isActive = (item.GraphInfo.Path == graphPath) || 
                                (string.IsNullOrEmpty(graphPath) && item.GraphInfo.Path == UNSAVED_GRAPH_PATH);
                item.SetActive(isActive);

                if (isActive)
                    Reveal(item);
            }
            
            // Remove unsaved item from list if we're now on a saved graph
            if (!string.IsNullOrEmpty(graphPath) && graphPath != UNSAVED_GRAPH_PATH && _unsavedGraphItem != null)
            {
                _graphListContainer.Remove(_unsavedGraphItem);
                _graphItems.Remove(_unsavedGraphItem);
                _unsavedGraphItem = null;
                _currentUnsavedGraphName = null;
            }

            HighlightActivePath();
        }

        /// <summary>
        /// Set the current unsaved graph (for new graphs that haven't been saved yet)
        /// </summary>
        public void SetCurrentUnsavedGraph(string graphName, bool isDirty)
        {
            _currentUnsavedGraphName = graphName;
            _activeGraphPath = UNSAVED_GRAPH_PATH;
            SetActiveState();
            
            _pingAssetButton.SetEnabled(false);
            
            // Update the list to show/update the unsaved item
            UpdateUnsavedGraphItem();
            
            if (_unsavedGraphItem != null)
            {
                _unsavedGraphItem.SetActive(true);
                _unsavedGraphItem.SetDirty(isDirty);
            }
            
            // Deactivate all saved graph items
            foreach (var item in _graphItems)
            {
                if (item != _unsavedGraphItem)
                {
                    item.SetActive(false);
                }
            }
            
            HighlightActivePath();

            // Update the name field
            UpdateDisplayedGraphName(graphName, isDirty);
        }

        public void UpdateDisplayedGraphName(string name, bool isDirty)
        {
            if (string.IsNullOrEmpty(name))
            {
                SetEmptyState();
                return;
            }
            
            SetActiveState();
            
            string displayName = isDirty ? $"{name}{DIRTY_INDICATOR}" : name;
            _graphNameField.value = displayName;

            _isGraphDirty = isDirty;
            RefreshToggleButtonState();

            // Update save button state
            if (isDirty)
            {
                _saveButton.AddToClassList("ds-toolbar__save-button--dirty");
            }
            else
            {
                _saveButton.RemoveFromClassList("ds-toolbar__save-button--dirty");
            }

            // Update the corresponding list item
            foreach (var item in _graphItems)
            {
                if (item.GraphInfo.Path == _activeGraphPath || 
                    (item.GraphInfo.Path == UNSAVED_GRAPH_PATH && (string.IsNullOrEmpty(_activeGraphPath) || _activeGraphPath == UNSAVED_GRAPH_PATH)))
                {
                    item.SetDirty(isDirty);
                    break;
                }
            }
            
            // Also update unsaved item if applicable
            if (_unsavedGraphItem != null && (string.IsNullOrEmpty(_activeGraphPath) || _activeGraphPath == UNSAVED_GRAPH_PATH))
            {
                _unsavedGraphItem.SetDirty(isDirty);
                _unsavedGraphItem.UpdateName(name);
            }
        }

        /// <summary>
        /// Individual graph item in the list
        /// </summary>
        private class GraphListItem : VisualElement
        {
            public DSGraphInfo GraphInfo { get; }
            
            private readonly Button _button;
            private readonly Label _nameLabel;
            private readonly Label _dirtyIndicator;
            private readonly Button _deleteButton;
            private readonly bool _isUnsaved;
            private bool _isActive;
            private bool _isDirty;

            public GraphListItem(
                DSGraphInfo graphInfo,
                Action<DSGraphInfo> onClick,
                Action<DSGraphInfo> onDelete,
                bool isUnsaved = false)
            {
                GraphInfo = graphInfo;
                _isUnsaved = isUnsaved;

                AddToClassList("ds-graph-list-item");
                
                if (isUnsaved)
                {
                    AddToClassList("ds-graph-list-item--unsaved");
                }

                _button = new Button(() => onClick?.Invoke(graphInfo));
                _button.AddToClassList("ds-graph-list-item__button");

                _nameLabel = new Label(graphInfo.Name);
                _nameLabel.AddToClassList("ds-graph-list-item__name");

                _dirtyIndicator = new Label(DIRTY_INDICATOR);
                _dirtyIndicator.AddToClassList("ds-graph-list-item__dirty");
                _dirtyIndicator.style.display = DisplayStyle.None;

                // Unsaved indicator
                if (isUnsaved)
                {
                    var unsavedBadge = new Label("(new)");
                    unsavedBadge.AddToClassList("ds-graph-list-item__unsaved-badge");
                    _button.Add(unsavedBadge);
                }

                _button.Add(_nameLabel);
                _button.Add(_dirtyIndicator);

                Add(_button);

                // Only show delete button for saved graphs
                if (onDelete != null && !isUnsaved)
                {
                    _deleteButton = new Button(() => onDelete?.Invoke(graphInfo))
                    {
                        text = "×"
                    };
                    _deleteButton.AddToClassList("ds-graph-list-item__delete");
                    Add(_deleteButton);
                }
            }

            public void SetActive(bool active)
            {
                _isActive = active;
                if (active)
                {
                    AddToClassList("ds-graph-list-item--active");
                }
                else
                {
                    RemoveFromClassList("ds-graph-list-item--active");
                }
            }

            public void SetDirty(bool dirty)
            {
                _isDirty = dirty;
                _dirtyIndicator.style.display = dirty ? DisplayStyle.Flex : DisplayStyle.None;
                
                if (dirty)
                {
                    AddToClassList("ds-graph-list-item--dirty");
                }
                else
                {
                    RemoveFromClassList("ds-graph-list-item--dirty");
                }
            }

            public void UpdateName(string newName)
            {
                _nameLabel.text = newName;
            }
        }
    }
}