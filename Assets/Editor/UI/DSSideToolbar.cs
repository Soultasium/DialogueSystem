using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Utilities.Extensions;
using Soulpace.Dialogues.Editor.Utilities.IO;
using Soulpace.Dialogues.Editor.Utilities.Styling;
using Soulpace.Dialogues.Editor.Utilities.System;
using Soulpace.Dialogues.Editor.Utilities.Text;
using Soulpace.Dialogues.ScriptableObjects;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Soulpace.Dialogues.Editor.UI.Toolbar
{
    public class DSSideToolbar : VisualElement
    {
        private class GraphAssetData
        {
            public Button Button { get; set; }
            public string AssetName { get; set; }
            public string DisplayName { get; set; }
            public Label UnsavedIndicator { get; set; }

            public GraphAssetData(string assetName, string displayName)
            {
                AssetName = assetName;
                DisplayName = displayName;
            }
        }
        
        private const string DefaultFileName = "NewDialogueGraph";
        private const string UnfoldButtonIcon = "\u2192";
        private const string FoldButtonIcon = "\u2190";
        private const string UnsavedGraphIcon = "\u2605";
        
        private const float CollapsedWidth = 40f;
        private const float FileTextFieldButtonCollapseWidth = 50;
        private const float SaveButtonCollapseWidth = 100;
        
        private DSGraphConfig Config { get; set; }

        private TextField _fileNameTextField;
        private ScrollView _scrollView;
        private Button _saveButton;
        private Button _toggleButton;

        private float _defaultExpandedWidth = 400f;
        private bool _isExpanded = true;
        
        private VisualElement _gridContent;
        private bool _isResizing = false;
        private Vector2 _lastMousePosition;
        private List<GraphAssetData> _savedGraphs = new List<GraphAssetData>();
        
        // Track active button and unsaved state
        private GraphAssetData _activeGraphData = null;
        private bool _hasUnsavedChanges = false;

        public DSSideToolbar(VisualElement rootVisualElement, DSGraphConfig config)
        {
            Config = config;
            
            this.AddStyleSheets("DialogueSystem/DSSidePanelStyles.uss");
            AddToClassList("ds-toolbar__main-container");

            //rootVisualElement.Add(this);

            AddToolbar();
            AddResizeHandle();
            AddGridScrollView();

            RefreshButtons();
        }

        private void AddGridScrollView()
        {
            _gridContent = new VisualElement();
            _gridContent.AddToClassList("ds-toolbar__grid-container");

            _scrollView = new ScrollView(ScrollViewMode.Vertical);
            _scrollView.AddToClassList("ds-toolbar__scroll-view");

            var content = _scrollView.contentContainer;
            content.AddToClassList("ds-toolbar__grid");

            _gridContent.Add(_scrollView);
            Add(_gridContent);

            Button addButton = new Button(AddNewAsset)
            {
                text = "+"
            };
            addButton.AddToClassList("ds-toolbar__button-add");
            
            _scrollView.Add(addButton);
        }

        private void AddToolbar()
        {
            var toolbar = new UnityEditor.UIElements.Toolbar();
            
            _toggleButton = new Button(ToggleOverlay)
            {
                text = FoldButtonIcon
            };
            _toggleButton.AddToClassList("ds_toolbar__toggle-button");
            
            _fileNameTextField = DSElementUtilities.CreateTextField(DefaultFileName, "File Name:",
                callback =>
                {
                    _fileNameTextField.value = callback.newValue.RemoveWhitespaces().RemoveSpecialCharacters();
                });
            
            _saveButton = DSElementUtilities.CreateButton("Save", () => Save());
            
            toolbar.Add(_fileNameTextField);
            toolbar.Add(_saveButton);
            toolbar.Add(_toggleButton);
            
            toolbar.AddStyleSheets("DialogueSystem/DSSidePanelToolbarStyles.uss");
            
            Add(toolbar);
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
                resizeHandle.AddToClassList("ds-toolbar__resize-handle--dragging");
            });
            
            resizeHandle.RegisterCallback<MouseMoveEvent>(evt =>
            {
                if (!_isResizing) 
                    return;

                float delta = evt.mousePosition.x - _lastMousePosition.x;
                float newWidth = resolvedStyle.width + delta;
                _defaultExpandedWidth = Mathf.Clamp(newWidth, CollapsedWidth, 800);

                style.width = _defaultExpandedWidth;
                _lastMousePosition = evt.mousePosition;

                // Auto-expand if dragged past threshold
                if (!_isExpanded && newWidth > CollapsedWidth + 20f)
                {
                    _isExpanded = true;
                    _gridContent.style.display = DisplayStyle.Flex;
                    _toggleButton.text = "←";
                    
                    _saveButton.style.display = DisplayStyle.Flex;
                    _fileNameTextField.style.display = DisplayStyle.Flex;
                }
                else if (_isExpanded && newWidth <= CollapsedWidth + 20f)
                {
                    _isExpanded = false;
                    _gridContent.style.display = DisplayStyle.None;
                    _toggleButton.text = "→";
            
                    // Hide save button if not enough space
                    _saveButton.style.display = DisplayStyle.None;
                    _fileNameTextField.style.display = DisplayStyle.None;
                }
                
                SetVisibilityBasedOnWidth(_saveButton, newWidth, SaveButtonCollapseWidth);
                SetVisibilityBasedOnWidth(_fileNameTextField, newWidth, FileTextFieldButtonCollapseWidth);
            });

            resizeHandle.RegisterCallback<MouseUpEvent>(evt =>
            {
                if (!_isResizing) 
                    return;
                
                _isResizing = false;
                resizeHandle.ReleaseMouse();
                resizeHandle.RemoveFromClassList("ds-toolbar__resize-handle--dragging");
            });

            Add(resizeHandle);
        }

        private void SetVisibilityBasedOnWidth(VisualElement visualElement, float currentWidth, float maxWidth)
        {
            visualElement.style.display = currentWidth > maxWidth ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Save()
        {
            
        }

        private void AddNewAsset()
        {
            
        }

        private void ToggleOverlay()
        {
            _isExpanded = !_isExpanded;

            style.width = _isExpanded ? _defaultExpandedWidth : CollapsedWidth;
            _gridContent.style.display = _isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
            _toggleButton.text = _isExpanded ? FoldButtonIcon : UnfoldButtonIcon;
        }

        private void RefreshButtons()
        {
            for (int i = 0; i < _savedGraphs.Count; i++)
            {
                _gridContent.Remove(_savedGraphs[i].Button);
            }
            
            _savedGraphs.Clear();

            var graphs = DSIOUtility.GetAllSavedGraphSO();

            foreach (var graph in graphs)
            {
                GraphAssetData graphData = new GraphAssetData(graph.name, graph.FileName);
                Button button = CreateGraphButton(graphData);
                
                graphData.Button = button;
                
                _savedGraphs.Add(graphData);
                _scrollView.Add(button);
            }
        }
        
        private Button CreateGraphButton(GraphAssetData graphData)
        {
            Button button = new Button(() =>
            {
                OnGraphButtonClicked(graphData);
            });
            
            button.text = graphData.AssetName;
            button.AddToClassList("ds-toolbar__button");
            
            // Create star indicator (initially hidden)
            Label starIndicator = new Label(UnsavedGraphIcon);
            starIndicator.AddToClassList("ds-toolbar__button-star");
            starIndicator.style.display = DisplayStyle.None;
            
            button.Add(starIndicator);
            graphData.UnsavedIndicator = starIndicator;
            
            return button;
        }

        private void OnGraphButtonClicked(GraphAssetData graphData)
        {
            if (_activeGraphData == graphData)
                return;

            if (!_hasUnsavedChanges)
            {
                // No unsaved changes, just load the graph
                LoadGraph(graphData);

                return;
            }

            int option = EditorUtility.DisplayDialogComplex(
                "Unsaved Changes",
                $"The current graph '{_activeGraphData?.AssetName ?? "Untitled"}' has unsaved changes.\n\nDo you want to save before switching?",
                "Save",
                "Cancel",
                "Don't Save"
            );

            switch (option)
            {
                case 0: // Save
                    Save();
                    LoadGraph(graphData);
                    break;
                case 1: // Cancel
                    // Do nothing, stay on current graph
                    return;
                case 2: // Don't Save
                    LoadGraph(graphData);
                    break;
            }
        }

        private void LoadGraph(GraphAssetData graphData)
        {
            Debug.Log($"Loading {graphData.AssetName}");
            
            // Remove active state from previous button
            if (_activeGraphData != null && _activeGraphData.Button != null)
            {
                _activeGraphData.Button.RemoveFromClassList("ds-toolbar__button--active");
            }
            
            // Set new active button
            _activeGraphData = graphData;
            _activeGraphData.Button.AddToClassList("ds-toolbar__button--active");
            
            // Reset unsaved state when loading a new file
            MarkAsSaved();
            
            // Your file loading logic here
            // LoadGraphFromFile(graphData);
        }
        
        public void MarkAsUnsaved()
        {
            _hasUnsavedChanges = true;
            
            // Add unsaved class to save button
            _saveButton.AddToClassList("ds-toolbar__save-button--unsaved");
            
            // Show star on active button
            if (_activeGraphData != null && _activeGraphData.UnsavedIndicator != null)
            {
                _activeGraphData.UnsavedIndicator.style.display = DisplayStyle.Flex;
            }
        }
        
        private void MarkAsSaved()
        {
            _hasUnsavedChanges = false;
            
            // Remove unsaved class from save button
            _saveButton.RemoveFromClassList("ds-toolbar__save-button--unsaved");
            
            // Hide star on active button
            if (_activeGraphData != null && _activeGraphData.UnsavedIndicator != null)
            {
                _activeGraphData.UnsavedIndicator.style.display = DisplayStyle.None;
            }
        }
    }
}
