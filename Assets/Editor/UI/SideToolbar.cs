using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Utilities.Extensions;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using AnimaForge.Dialogues.Editor.Utilities.System;
using AnimaForge.Dialogues.Editor.Utilities.Text;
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
        private ScrollView _graphListScrollView;
        private VisualElement _graphListContainer;
        private VisualElement _contentContainer;
        private VisualElement _toolbarContent;

        private float _expandedWidth = DEFAULT_EXPANDED_WIDTH;
        private bool _isExpanded = true;
        private bool _isResizing = false;
        private Vector2 _lastMousePosition;

        private List<GraphListItem> _graphItems = new List<GraphListItem>();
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
            
            _pingAssetButton = new Button(PingCurrentAsset)
            {
                tooltip = "Reveal in Project window"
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
            _newGraphButton.AddToClassList("ds-toolbar__new-button");
            _contentContainer.Add(_newGraphButton);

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
            _graphListContainer.Clear();
            _graphItems.Clear();
            _unsavedGraphItem = null;

            // Get saved graphs from repository
            var graphs = _repository.GetAllGraphs();

            foreach (var graph in graphs)
            {
                var item = new GraphListItem(graph, OnGraphItemClicked, OnGraphItemDelete);
                _graphItems.Add(item);
                _graphListContainer.Add(item);

                // Mark active if this is the current graph
                if (graph.Path == _activeGraphPath)
                {
                    item.SetActive(true);
                }
            }

            // Add unsaved graph item if we have one
            UpdateUnsavedGraphItem();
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
            }
            
            // Remove unsaved item from list if we're now on a saved graph
            if (!string.IsNullOrEmpty(graphPath) && graphPath != UNSAVED_GRAPH_PATH && _unsavedGraphItem != null)
            {
                _graphListContainer.Remove(_unsavedGraphItem);
                _graphItems.Remove(_unsavedGraphItem);
                _unsavedGraphItem = null;
                _currentUnsavedGraphName = null;
            }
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