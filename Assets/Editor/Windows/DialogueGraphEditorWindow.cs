using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements;
using AnimaForge.Dialogues.Editor.UI.Toolbar;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using AnimaForge.Dialogues.Editor.Utilities.UndoRedo;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.UIElements;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Windows
{
    /// <summary>
    /// Main editor window for the Dialogue System.
    /// Integrates the graph view, side toolbar, session management, and undo system.
    /// Supports multiple instances for working on multiple graphs simultaneously.
    /// </summary>
    public class DialogueGraphEditorWindow : EditorWindow
    {
        private const string WINDOW_TITLE = "Dialogue Graph";
        private const string DEFAULT_GRAPH_NAME = "NewDialogueGraph";

        // Serialized state for domain reload persistence
        [SerializeField] private string _persistedGraphPath;
        [SerializeField] private string _persistedGraphName;
        [SerializeField] private bool _persistedIsNewGraph;
        [SerializeField] private bool _persistedHasGraph;

        // Core systems
        private DSEditorConfig _config;
        private GraphOpener _opener;

        // Collected while Unity imports, handled right after.
        private readonly List<(string from, string to)> _pendingMoves = new List<(string from, string to)>();
        private bool _isListRefreshPending;
        private GraphSession _session;
        private GraphRepository _repository;
        private GraphViewBridge _bridge;
        private UndoBus _undoBus;

        // UI elements
        private VisualElement _mainContainer;
        private VisualElement _contentContainer;
        private GraphView _graphView;
        private SideToolbar _sideToolbar;
        private VisualElement _noGraphOverlay;

        // Auto-save tracking
        private double _lastUpdateTime;
        
        // Track if we're in the process of closing
        private bool _isClosing;
        

        // Window-bound shortcuts. Unity's global Edit > Undo shortcut takes Ctrl+Z before the window's own key
        // handling sees it, and it only knows Unity's Undo system, which the graph history doesn't use.
        [Shortcut("Dialogue System/Undo", typeof(DialogueGraphEditorWindow), KeyCode.Z, ShortcutModifiers.Action)]
        private static void UndoShortcut(ShortcutArguments args)
        {
            (args.context as DialogueGraphEditorWindow)?.PerformUndo();
        }

        [Shortcut("Dialogue System/Redo", typeof(DialogueGraphEditorWindow), KeyCode.Y, ShortcutModifiers.Action)]
        private static void RedoShortcut(ShortcutArguments args)
        {
            (args.context as DialogueGraphEditorWindow)?.PerformRedo();
        }

        [Shortcut("Dialogue System/Redo (Shift+Z)", typeof(DialogueGraphEditorWindow), KeyCode.Z, ShortcutModifiers.Action | ShortcutModifiers.Shift)]
        private static void RedoShiftShortcut(ShortcutArguments args)
        {
            (args.context as DialogueGraphEditorWindow)?.PerformRedo();
        }

        [MenuItem("Tools/Dialogue System/Dialogue Graph", false, 0)]
        public static void OpenWindow()
        {
            // Create a new instance each time to support multiple windows
            var window = CreateWindow<DialogueGraphEditorWindow>();
            window.titleContent = new GUIContent(WINDOW_TITLE);
            window.minSize = new Vector2(800, 600);
            window.Show();
        }

        /// <summary>
        /// Open a new window with a specific graph loaded
        /// </summary>
        public static DialogueGraphEditorWindow OpenWindowWithGraph(string graphPath)
        {
            var window = CreateWindow<DialogueGraphEditorWindow>();
            window.titleContent = new GUIContent(WINDOW_TITLE);
            window.minSize = new Vector2(800, 600);
            window.Show();
            
            // Load the graph after the window is shown
            if (!string.IsNullOrEmpty(graphPath))
            {
                // Delay load to ensure window is fully initialized
                EditorApplication.delayCall += () => window.LoadGraphFromPath(graphPath);
            }
            
            return window;
        }

        /// <summary>
        /// Show a graph asset in the editor: in the window that has it open, else in one that is open, else in a new
        /// one. Unsaved changes of the graph being replaced are asked about.
        /// </summary>
        public static void Show(DSDialogueGraphData graph)
        {
            string path = AssetDatabase.GetAssetPath(graph);

            if (string.IsNullOrEmpty(path))
                return;

            DialogueGraphEditorWindow[] windows = Resources.FindObjectsOfTypeAll<DialogueGraphEditorWindow>();

            DialogueGraphEditorWindow window =
                windows.FirstOrDefault(w => w._session != null && w._session.CurrentGraphPath == path) ??
                windows.FirstOrDefault();

            if (window == null)
            {
                OpenWindow();
                window = Resources.FindObjectsOfTypeAll<DialogueGraphEditorWindow>().First();
            }

            window.Show();
            window.Focus();
            window.ShowGraph(graph, path);
        }

        private void ShowGraph(DSDialogueGraphData graph, string path)
        {
            _opener.Open(graph);

            // Not the case when the user chose to keep the graph that was open.
            if (_session.CurrentGraphPath != path)
                return;

            _sideToolbar.RefreshGraphList();
            _sideToolbar.SetActiveGraph(path);
            _sideToolbar.FocusActiveGraph();

            // The nodes have no size until the next layout.
            _graphView.schedule.Execute(() => _graphView.FrameAll()).StartingIn(100);
        }

        private void OnEnable()
        {
            rootVisualElement.Clear();
            
            InitializeSystems();
            BuildUI();

            GraphAssetWatcher.Moved += OnAssetsMoved;
            GraphAssetWatcher.Changed += OnAssetsChanged;
            
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.wantsToQuit += OnWantsToQuit;
            
            // Check if this is a domain reload with persisted state
            if (_persistedHasGraph)
            {
                RestorePersistedState();
            }
            else
            {
                // Check for recovery data (only restore if found, don't auto-create)
                CheckForRecovery();
            }
        }

        /// <summary>
        /// Restore state after domain reload
        /// </summary>
        private void RestorePersistedState()
        {
            if (!string.IsNullOrEmpty(_persistedGraphPath) && !_persistedIsNewGraph)
            {
                // Load existing saved graph
                if (_session.LoadGraph(_persistedGraphPath))
                {
                    _sideToolbar.SetActiveGraph(_persistedGraphPath);
                }
                else
                {
                    // Graph file no longer exists, show empty state
                    ClearPersistedState();
                    ShowNoGraphOverlay(true);
                    UpdateWindowTitle();
                }
            }
            else if (_persistedIsNewGraph && !string.IsNullOrEmpty(_persistedGraphName))
            {
                // Restore unsaved new graph from temp data
                if (GraphSession.HasTempDataToRecover(_config))
                {
                    var (tempGraph, metadata) = GraphSession.GetTempRecoveryData(_config);
                    if (tempGraph != null)
                    {
                        _session.LoadFromTempData(tempGraph, metadata);
                        _sideToolbar.SetCurrentUnsavedGraph(_session.CurrentGraphName, _session.IsDirty);
                        _sideToolbar.UpdateDisplayedGraphName(_session.CurrentGraphName, _session.IsDirty);
                    }
                    else
                    {
                        ClearPersistedState();
                        ShowNoGraphOverlay(true);
                        UpdateWindowTitle();
                    }
                }
                else
                {
                    // No temp data, create new graph with persisted name
                    _session.CreateNewGraph(_persistedGraphName);
                    _sideToolbar.SetCurrentUnsavedGraph(_persistedGraphName, _session.IsDirty);
                }
            }
            else
            {
                ClearPersistedState();
                ShowNoGraphOverlay(true);
                UpdateWindowTitle();
            }
        }

        /// <summary>
        /// Persist current state for domain reload
        /// </summary>
        private void PersistCurrentState()
        {
            if (_session != null && _session.HasGraph)
            {
                _persistedGraphPath = _session.CurrentGraphPath;
                _persistedGraphName = _session.CurrentGraphName;
                _persistedIsNewGraph = _session.IsNewGraph;
                _persistedHasGraph = true;
                
                // Also save to temp for content recovery
                if (_session.IsDirty)
                {
                    _bridge?.SaveViewToGraph();
                    _session.SaveToTemp();
                }
            }
            else
            {
                ClearPersistedState();
            }
        }

        private void ClearPersistedState()
        {
            _persistedGraphPath = null;
            _persistedGraphName = null;
            _persistedIsNewGraph = false;
            _persistedHasGraph = false;
        }

        private void OnDisable()
        {
            // Persist state for domain reload
            PersistCurrentState();
            
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.wantsToQuit -= OnWantsToQuit;
            GraphAssetWatcher.Moved -= OnAssetsMoved;
            GraphAssetWatcher.Changed -= OnAssetsChanged;
            EditorApplication.delayCall -= RefreshAfterAssetChanges;
            _isListRefreshPending = false;
            
            // Unsubscribe from graph modifications
            if (_graphView != null)
            {
                _graphView.OnGraphModified -= OnGraphViewModified;
            }
            
            // Dispose undo bus
            _undoBus?.Dispose();
            _undoBus = null;
            
            // Save to temp on window close if dirty (unless we're quitting and user chose not to save)
            if (!_isClosing)
            {
                _session?.Dispose();
            }
        }

        private void OnDestroy()
        {
            // Additional cleanup if needed
            if (_graphView != null)
            {
                _graphView.OnGraphModified -= OnGraphViewModified;
            }
            
            _undoBus?.Dispose();
            _undoBus = null;
            
            _session?.Dispose();
        }

        /// <summary>
        /// Called when Unity wants to quit. Return false to cancel quit.
        /// </summary>
        private bool OnWantsToQuit()
        {
            if (_session == null || !_session.IsDirty)
                return true;

            // Sync view to data before checking
            _bridge?.SaveViewToGraph();

            int option = EditorUtility.DisplayDialogComplex(
                "Unsaved Changes",
                $"The graph '{_session.CurrentGraphName}' has unsaved changes.\n\nDo you want to save before quitting?",
                "Save",
                "Cancel",
                "Don't Save");

            switch (option)
            {
                case 0: // Save
                    if (!SaveCurrentGraph())
                        return false;

                    _isClosing = true;
                    return true;
                case 1: // Cancel - don't quit
                    return false;
                case 2: // Don't Save - quit without saving
                    _session.DeleteTempFiles();
                    _isClosing = true;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Override to add unsaved changes check when closing the window
        /// </summary>
        public override void SaveChanges()
        {
            if (_session != null && _session.IsDirty)
            {
                _bridge?.SaveViewToGraph();
                _session.Save();
            }
            base.SaveChanges();
        }

        /// <summary>
        /// Unity calls this to check if window has unsaved changes
        /// </summary>
        public bool HasUnsavedChanges()
        {
            return _session?.IsDirty ?? false;
        }

        private void InitializeSystems()
        {
            _config = DSEditorConfigProvider.GetConfig();
            _repository = new GraphRepository(_config);
            _session = new GraphSession(_config);
            _opener = new GraphOpener(_config, _session, new EditorGraphOpenDialogs(), SaveCurrentGraph);
            
            // Subscribe to session events
            _session.OnDirtyStateChanged += OnDirtyStateChanged;
            _session.OnGraphLoaded += OnGraphLoaded;
            _session.OnGraphSaved += OnGraphSaved;
            _session.OnAutoSaved += OnAutoSaved;
        }

        private void BuildUI()
        {
            // Main container
            _mainContainer = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    flexGrow = 1
                }
            };
            _mainContainer.StretchToParentSize();

            // Content container (holds graph view)
            _contentContainer = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Column,
                    flexGrow = 1
                }
            };

            // Create graph view
            CreateGraphView();

            // Create side toolbar
            CreateSideToolbar();

            // Add elements
            _mainContainer.Add(_sideToolbar);
            _mainContainer.Add(_contentContainer);
            rootVisualElement.Add(_mainContainer);

            // Add styles
            rootVisualElement.AddStyleSheets("DialogueSystem/Styles/DSVariables.uss");

            // Fallback for the shortcuts above: keys that reach the UI directly.
            rootVisualElement.RegisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);
        }

        private void OnRootKeyDown(KeyDownEvent evt)
        {
            bool ctrl = evt.ctrlKey || evt.commandKey;

            if (!ctrl)
                return;

            if (evt.keyCode == KeyCode.Z && !evt.shiftKey)
            {
                PerformUndo();
            }
            else if (evt.keyCode == KeyCode.Y || (evt.keyCode == KeyCode.Z && evt.shiftKey))
            {
                PerformRedo();
            }
            else
            {
                return;
            }

            evt.StopImmediatePropagation();
        }

        private void PerformUndo()
        {
            if (_session == null || !_session.HasGraph || _undoBus == null)
                return;

            // Anything the view holds that was not synced yet becomes part of the history this way.
            _bridge?.SaveViewToGraph();
            _undoBus.PerformUndo();
        }

        private void PerformRedo()
        {
            if (_session == null || !_session.HasGraph || _undoBus == null)
                return;

            _bridge?.SaveViewToGraph();
            _undoBus.PerformRedo();
        }

        private void CreateGraphView()
        {
            _graphView = new GraphView(this);
            _graphView.style.flexGrow = 1;
            
            _contentContainer.Add(_graphView);

            // Create bridge for data sync
            _bridge = new GraphViewBridge(_graphView);
            
            // Subscribe to graph modifications - save state for undo support
            _graphView.OnGraphModified += OnGraphViewModified;
            
            // Create "no graph" overlay
            CreateNoGraphOverlay();
        }

        /// <summary>
        /// Called when the visual graph is modified. Saves state for undo support.
        /// </summary>
        private void OnGraphViewModified()
        {
            if (_session == null || !_session.HasGraph)
                return;
            
            // Save the current view state to data (records an undo step)
            _bridge?.SaveViewToGraph("Modify Dialogue Graph");
            
            // Mark the session as dirty
            _session.MarkDirty();
        }

        private void CreateNoGraphOverlay()
        {
            _noGraphOverlay = new VisualElement();
            _noGraphOverlay.style.position = Position.Absolute;
            _noGraphOverlay.style.top = 0;
            _noGraphOverlay.style.left = 0;
            _noGraphOverlay.style.right = 0;
            _noGraphOverlay.style.bottom = 0;
            _noGraphOverlay.style.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.95f);
            _noGraphOverlay.style.alignItems = Align.Center;
            _noGraphOverlay.style.justifyContent = Justify.Center;
            _noGraphOverlay.pickingMode = PickingMode.Position; // Block interactions underneath
            
            // Container for overlay content
            var overlayContent = new VisualElement();
            overlayContent.style.alignItems = Align.Center;
            overlayContent.style.paddingTop = 20;
            overlayContent.style.paddingBottom = 20;
            overlayContent.style.paddingLeft = 40;
            overlayContent.style.paddingRight = 40;
            overlayContent.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f);
            overlayContent.style.borderTopLeftRadius = 8;
            overlayContent.style.borderTopRightRadius = 8;
            overlayContent.style.borderBottomLeftRadius = 8;
            overlayContent.style.borderBottomRightRadius = 8;
            
            // Title
            var title = new Label("No Graph Loaded");
            title.style.fontSize = 18;
            title.style.color = new Color(0.8f, 0.8f, 0.8f, 1f);
            title.style.marginBottom = 8;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            overlayContent.Add(title);
            
            // Subtitle
            var subtitle = new Label("Create a new graph or select one from the sidebar");
            subtitle.style.fontSize = 12;
            subtitle.style.color = new Color(0.6f, 0.6f, 0.6f, 1f);
            subtitle.style.marginBottom = 16;
            overlayContent.Add(subtitle);
            
            // Create new graph button
            var createButton = new Button(OnNewGraphRequested)
            {
                text = "+ Create New Graph"
            };
            createButton.style.height = 32;
            createButton.style.paddingLeft = 20;
            createButton.style.paddingRight = 20;
            createButton.style.fontSize = 14;
            createButton.style.backgroundColor = new Color(0.2f, 0.4f, 0.6f, 1f);
            createButton.style.borderTopLeftRadius = 4;
            createButton.style.borderTopRightRadius = 4;
            createButton.style.borderBottomLeftRadius = 4;
            createButton.style.borderBottomRightRadius = 4;
            overlayContent.Add(createButton);
            
            _noGraphOverlay.Add(overlayContent);
            _contentContainer.Add(_noGraphOverlay);
            
            // Start with overlay visible (no graph loaded)
            ShowNoGraphOverlay(true);
        }

        private void ShowNoGraphOverlay(bool show)
        {
            if (_noGraphOverlay != null)
            {
                _noGraphOverlay.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void CreateSideToolbar()
        {
            _sideToolbar = new SideToolbar(
                _config,
                _repository,
                onGraphSelected: OnGraphSelectedFromToolbar,
                onNewGraphRequested: OnNewGraphRequested,
                isDirtyFunc: () => _session?.IsDirty ?? false,
                getCurrentGraphPathFunc: () => _session?.CurrentGraphPath,
                getCurrentGraphNameFunc: () => _session?.CurrentGraphName);

            _sideToolbar.OnSaveRequested += OnSaveRequested;
            _sideToolbar.OnSaveAsRequested += OnSaveAsRequested;
            _sideToolbar.OnExportRequested += OnExportRequested;
            _sideToolbar.OnRenameRequested += OnRenameRequested;
            _sideToolbar.AcceptGraphDrops(_opener.FindGraphs, OnGraphsDropped);
            _sideToolbar.OnMoveRequested += OnMoveRequested;
        }

        /// <summary>
        /// Check for recovery data - only restore if found, don't auto-create new graph
        /// </summary>
        private void CheckForRecovery()
        {
            if (!GraphSession.HasTempDataToRecover(_config))
            {
                // No recovery data - start with empty state (no graph loaded)
                ShowNoGraphOverlay(true);
                UpdateWindowTitle();
                return;
            }

            var (tempGraph, metadata) = GraphSession.GetTempRecoveryData(_config);
            
            if (tempGraph == null)
            {
                // Recovery data is corrupt, delete it and start empty
                _session.DeleteTempFiles();
                ShowNoGraphOverlay(true);
                UpdateWindowTitle();
                return;
            }

            // Ask user if they want to recover
            bool recover = EditorUtility.DisplayDialog(
                "Recover Unsaved Work",
                $"Found unsaved work: '{metadata?.OriginalGraphName ?? "Unknown"}'\n\nWould you like to recover it?",
                "Recover",
                "Discard");

            if (recover)
            {
                // Load the recovered data (OnGraphLoaded will hide overlay)
                _session.LoadFromTempData(tempGraph, metadata);
                
                // If the recovered graph was associated with a saved file, highlight it
                if (metadata != null && !string.IsNullOrEmpty(metadata.OriginalGraphPath) && !metadata.WasNewGraph)
                {
                    _sideToolbar.SetActiveGraph(metadata.OriginalGraphPath);
                }
                else
                {
                    // It was an unsaved new graph - show it in the list
                    _sideToolbar.SetCurrentUnsavedGraph(_session.CurrentGraphName, _session.IsDirty);
                }
                
                _sideToolbar.UpdateDisplayedGraphName(_session.CurrentGraphName, _session.IsDirty);
            }
            else
            {
                // User chose to discard - delete temp files and show overlay
                _session.DeleteTempFiles();
                ShowNoGraphOverlay(true);
                UpdateWindowTitle();
            }
        }

        /// <summary>
        /// Load a graph from path (public API for external use)
        /// </summary>
        public void LoadGraphFromPath(string graphPath)
        {
            if (string.IsNullOrEmpty(graphPath))
                return;
            
            if (!_opener.TryLeaveCurrent())
                return;
                
            if (_session.LoadGraph(graphPath))
            {
                _sideToolbar.SetActiveGraph(graphPath);
            }
        }

        #region Event Handlers

        private void OnGraphSelectedFromToolbar(string graphPath)
        {
            if (!_opener.TryLeaveCurrent())
                return;
            
            if (_session.LoadGraph(graphPath))
            {
                _sideToolbar.SetActiveGraph(graphPath);
            }
        }

        private void OnNewGraphRequested()
        {
            if (!_opener.TryLeaveCurrent())
                return;
            
            string uniqueName = _repository.GetUniqueGraphName(DEFAULT_GRAPH_NAME);
            _session.CreateNewGraph(uniqueName);
            
            // Show the new unsaved graph in the sidebar
            _sideToolbar.SetCurrentUnsavedGraph(uniqueName, _session.IsDirty);
        }

        private void OnSaveRequested() => SaveCurrentGraph();

        // False when nothing was saved: the save failed, or the user closed the file dialog.
        private bool SaveCurrentGraph()
        {
            if (_session == null || !_session.HasGraph)
                return false;
                
            // Sync view to data before saving
            _bridge?.SaveViewToGraph();
            
            if (!_session.Save())
                return false;

            _sideToolbar.RefreshGraphList();
            _sideToolbar.SetActiveGraph(_session.CurrentGraphPath);
            return true;
        }

        private void OnSaveAsRequested()
        {
            if (_session == null || !_session.HasGraph)
                return;
                
            _bridge?.SaveViewToGraph();
            if (_session.SaveAs())
            {
                _sideToolbar.RefreshGraphList();
                _sideToolbar.SetActiveGraph(_session.CurrentGraphPath);
            }
        }

        /// <summary>
        /// Exports the current graph as one readable DialogueGraphAsset and highlights it in the Project window.
        /// </summary>
        private void OnExportRequested()
        {
            if (_session == null || !_session.HasGraph)
                return;

            // Sync view to data so the export matches what is on screen, even before saving.
            _bridge?.SaveViewToGraph();

            var asset = DSGraphExporter.Export(_session.CurrentGraphData, _config);
            if (asset == null)
            {
                EditorUtility.DisplayDialog("Export Failed", "The graph could not be exported. See the Console for details.", "OK");
                return;
            }

            Debug.Log($"Graph exported to: {AssetDatabase.GetAssetPath(asset)}", asset);
            EditorGUIUtility.PingObject(asset);
        }

        private void OnRenameRequested(string newName)
        {
            if (_session == null || !_session.HasGraph || string.IsNullOrWhiteSpace(newName))
                return;

            // Sanitize the name
            newName = _repository.SanitizeGraphName(newName);
            
            // Get unique name if needed (excluding current graph's path)
            string currentPath = _session.CurrentGraphPath;
            string uniqueName = _repository.GetUniqueGraphName(newName, currentPath);
            
            // Update the session's graph name
            _session.RenameGraph(uniqueName);
            
            // Update UI
            _sideToolbar.UpdateDisplayedGraphName(uniqueName, _session.IsDirty);
            UpdateWindowTitle();
            
            // If the graph is already saved, we need to refresh the list
            if (!_session.IsNewGraph)
            {
                _sideToolbar.RefreshGraphList();
                _sideToolbar.SetActiveGraph(_session.CurrentGraphPath);
            }
            else
            {
                // Update the unsaved graph item in the list
                _sideToolbar.SetCurrentUnsavedGraph(uniqueName, _session.IsDirty);
            }
        }

        private void OnDirtyStateChanged(bool isDirty)
        {
            UpdateWindowTitle();
            
            if (_session?.HasGraph == true)
            {
                _sideToolbar?.UpdateDisplayedGraphName(_session.CurrentGraphName, isDirty);
            }
            
            // Update the hasUnsavedChanges state for Unity's window management
            hasUnsavedChanges = isDirty;
        }

        private void OnGraphLoaded(DSDialogueGraphData graphData)
        {
            // Hide the overlay - we now have a graph
            ShowNoGraphOverlay(false);
            
            // Dispose old undo bus and create new one for this graph
            _undoBus?.Dispose();
            _undoBus = new UndoBus();
            _undoBus.Initialize(graphData);
            _undoBus.OnUndoRedoPerformed += OnUndoRedoPerformed;
            
            // Initialize bridge with new data and undo bus
            _bridge.Initialize(graphData, _undoBus);
            _bridge.LoadGraphToView();
            
            // Persist state for domain reload
            PersistCurrentState();
            
            UpdateWindowTitle();
            _sideToolbar?.UpdateDisplayedGraphName(_session.CurrentGraphName, _session.IsDirty);
        }

        private void OnGraphSaved(string path)
        {
            // Clear undo history after save to prevent undoing past save point
            _undoBus?.ClearHistory();
            
            // Persist state for domain reload
            PersistCurrentState();
            
            UpdateWindowTitle();
            _sideToolbar?.UpdateDisplayedGraphName(_session.CurrentGraphName, false);
            
            Debug.Log($"Graph saved to: {path}");
        }

        private void OnAutoSaved()
        {
            // Optional: Show brief notification
            // Debug.Log("Auto-saved");
        }

        /// <summary>
        /// Called when Unity's undo/redo is performed. Reloads the view from data.
        /// </summary>
        private void OnUndoRedoPerformed()
        {
            if (_session == null || !_session.HasGraph || _bridge == null || _graphView == null)
                return;
            
            // Save the pan and zoom of the graph content before reload
            Vector3 viewPosition = _graphView.viewTransform.position;
            Vector3 viewScale = _graphView.viewTransform.scale;
            
            // Reload the visual graph from the (now reverted) data model
            _bridge.LoadGraphToView();
            
            // Restore pan and zoom to avoid jarring changes
            _graphView.UpdateViewTransform(viewPosition, viewScale);
            
            // Mark as dirty since we just did undo/redo
            _session.MarkDirty();
        }

        private void OnEditorUpdate()
        {
            // Only auto-save if we have a graph
            if (_session == null || !_session.HasGraph)
                return;
                
            // Auto-save check
            double currentTime = EditorApplication.timeSinceStartup;
            if (currentTime - _lastUpdateTime >= 1.0) // Check every second
            {
                _lastUpdateTime = currentTime;
                
                // Sync view to data before auto-save
                if (_session.IsDirty)
                {
                    _bridge?.SaveViewToGraph();
                }
                
                _session.AutoSaveToTemp();
            }
        }

        #endregion

        #region Keyboard Shortcuts

        private void OnGUI()
        {
            HandleKeyboardShortcuts();
        }

        private void HandleKeyboardShortcuts()
        {
            Event e = Event.current;
            
            if (e.type != EventType.KeyDown)
                return;

            bool ctrl = e.control || e.command;

            // Ctrl+S - Save
            if (ctrl && e.keyCode == KeyCode.S && !e.shift)
            {
                OnSaveRequested();
                e.Use();
            }
            // Ctrl+Shift+S - Save As
            else if (ctrl && e.keyCode == KeyCode.S && e.shift)
            {
                OnSaveAsRequested();
                e.Use();
            }
            // Undo and redo are handled by the window shortcuts and OnRootKeyDown.
            // Ctrl+N - New Graph
            else if (ctrl && e.keyCode == KeyCode.N)
            {
                OnNewGraphRequested();
                e.Use();
            }
        }

        // Follow the open graph at once, so that no save can go to its old place.
        private void OnAssetsMoved(IReadOnlyList<(string from, string to)> moves)
        {
            foreach ((string from, string to) in moves)
            {
                _session.OnGraphMoved(from, to);
                _sideToolbar.FollowMove(from, to);
                _pendingMoves.Add((from, to));
            }
        }

        private void OnAssetsChanged(IReadOnlyList<string> paths)
        {
            // Graphs and folders matter; the auto-save writes its own files every so often.
            bool concernsList = paths.Any(path =>
                (path.EndsWith(".asset") || !System.IO.Path.HasExtension(path) || AssetDatabase.IsValidFolder(path)) &&
                !path.StartsWith(_config.TempPath + "/"));

            if (!concernsList || _isListRefreshPending)
                return;

            _isListRefreshPending = true;
            EditorApplication.delayCall += RefreshAfterAssetChanges;
        }

        private void RefreshAfterAssetChanges()
        {
            _isListRefreshPending = false;

            foreach ((string from, string to) in _pendingMoves)
            {
                var graph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(to);

                if (GraphRepository.FollowFileRename(graph, from, to))
                {
                    EditorUtility.SetDirty(graph);
                    AssetDatabase.SaveAssetIfDirty(graph);
                }
            }

            bool moved = _pendingMoves.Count > 0;
            _pendingMoves.Clear();

            _sideToolbar.RefreshGraphList();

            if (!moved || !_session.HasGraph)
                return;

            _sideToolbar.UpdateDisplayedGraphName(_session.CurrentGraphName, _session.IsDirty);
            UpdateWindowTitle();
            PersistCurrentState();
        }

        private void OnMoveRequested(string path, string folder)
        {
            string newPath = _repository.MoveGraph(path, folder, out string error);

            if (newPath == null)
            {
                ShowNotification(new GUIContent(error));
                return;
            }

            bool isOpenGraph = _session.CurrentGraphPath == path;
            _session.OnGraphMoved(path, newPath);

            if (isOpenGraph)
                PersistCurrentState();

            _sideToolbar.OnGraphMoved(path, newPath);
        }

        private void OnGraphsDropped(IReadOnlyList<DSDialogueGraphData> graphs)
        {
            if (graphs.Count > 1)
                ShowNotification(new GUIContent($"Several graphs dropped: opening '{graphs[0].GraphName}'."));

            string path = AssetDatabase.GetAssetPath(graphs[0]);
            _opener.Open(graphs[0]);

            // Show it in the list, also when it was open already. The asset may be newer than the list.
            if (_session.CurrentGraphPath == path)
            {
                _sideToolbar.RefreshGraphList();
                _sideToolbar.SetActiveGraph(path);
            }
        }

        #endregion

        #region Window Management

        private void UpdateWindowTitle()
        {
            string title = WINDOW_TITLE;
            
            if (_session?.HasGraph == true)
            {
                title = $"{_session.CurrentGraphName} - {WINDOW_TITLE}";
                
                if (_session.IsDirty)
                {
                    title = $"*{title}";
                }
            }
            
            titleContent = new GUIContent(title);
        }

        #endregion
    }
}