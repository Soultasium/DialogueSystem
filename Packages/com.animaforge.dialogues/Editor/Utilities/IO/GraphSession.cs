using System;
using System.IO;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using UnityEditor;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Manages the current graph editing session including dirty state and auto-save.
    /// Undo/redo is handled by <c>UndoBus</c> (a snapshot history that does not touch Unity's Undo system).
    /// </summary>
    public class GraphSession : IDisposable
    {
        private readonly DSEditorConfig _config;
        
        private DSDialogueGraphData _currentGraphData;
        private DSDialogueGraphData _lastSavedState;
        private string _currentGraphPath;
        private bool _isNewGraph;
        private bool _isDirty;
        private double _lastAutoSaveTime;
        private bool _disposed;

        /// <summary>
        /// Event fired when dirty state changes
        /// </summary>
        public event Action<bool> OnDirtyStateChanged;
        
        /// <summary>
        /// Event fired when a graph is loaded
        /// </summary>
        public event Action<DSDialogueGraphData> OnGraphLoaded;
        
        /// <summary>
        /// Event fired when the graph is saved
        /// </summary>
        public event Action<string> OnGraphSaved;
        
        /// <summary>
        /// Event fired when auto-save occurs
        /// </summary>
        public event Action OnAutoSaved;

        public DSDialogueGraphData CurrentGraphData => _currentGraphData;
        public string CurrentGraphPath => _currentGraphPath;
        public string CurrentGraphName => _currentGraphData?.GraphName ?? "Untitled";
        public bool IsNewGraph => _isNewGraph;
        public bool IsDirty => _isDirty;
        public bool HasGraph => _currentGraphData != null;

        public GraphSession(DSEditorConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// Create a new empty graph
        /// </summary>
        public void CreateNewGraph(string graphName = "NewDialogueGraph")
        {
            // Clean up previous session
            CleanupCurrentSession();
            
            _currentGraphData = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            KeepAlive(_currentGraphData);
            _currentGraphData.Initialize(graphName);
            _currentGraphPath = null;
            _isNewGraph = true;
            _lastSavedState = null;
            
            SetDirty(false);  // New graphs start clean, dirty only when modified
            
            OnGraphLoaded?.Invoke(_currentGraphData);
        }

        /// <summary>
        /// Load a graph from a ScriptableObject asset
        /// </summary>
        public bool LoadGraph(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return false;

            var loadedGraph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(assetPath);
            if (loadedGraph == null)
            {
                Debug.LogError($"Failed to load graph from: {assetPath}");
                return false;
            }

            // Clean up previous session
            CleanupCurrentSession();

            // Create a working copy
            _currentGraphData = loadedGraph.Clone();
            KeepAlive(_currentGraphData);

            // Graphs made with the Create menu have no name; it is written on the next save.
            if (string.IsNullOrWhiteSpace(_currentGraphData.GraphName))
                _currentGraphData.SetGraphName(GraphRepository.GetDisplayName(_currentGraphData, assetPath));

            _currentGraphPath = assetPath;
            _isNewGraph = false;
            _lastSavedState = loadedGraph.Clone();
            
            SetDirty(false);
            
            OnGraphLoaded?.Invoke(_currentGraphData);
            
            return true;
        }

        /// <summary>
        /// Tell the session an asset moved, so the next save of the open graph goes to its new place.
        /// </summary>
        public void OnGraphMoved(string oldPath, string newPath)
        {
            string moved = GraphRepository.Relocate(_currentGraphPath, oldPath, newPath);

            if (moved == _currentGraphPath)
                return;

            GraphRepository.FollowFileRename(_currentGraphData, _currentGraphPath, moved);
            _currentGraphPath = moved;
        }

        /// <summary>
        /// Load graph from temp recovery data
        /// </summary>
        public bool LoadFromTempData(DSDialogueGraphData tempData, DSTempGraphMetadata metadata)
        {
            if (tempData == null)
                return false;

            CleanupCurrentSession();

            _currentGraphData = tempData.Clone();
            KeepAlive(_currentGraphData);
            _currentGraphPath = metadata?.OriginalGraphPath;
            _isNewGraph = metadata?.WasNewGraph ?? true;
            _lastSavedState = null; // No saved state since this is recovery
            
            SetDirty(true);
            
            OnGraphLoaded?.Invoke(_currentGraphData);
            
            return true;
        }

        /// <summary>
        /// Save the current graph to its current path (or prompt for new path if new)
        /// </summary>
        public bool Save()
        {
            if (_currentGraphData == null)
                return false;

            if (_isNewGraph || string.IsNullOrEmpty(_currentGraphPath))
            {
                return SaveAs();
            }

            return SaveToPath(_currentGraphPath);
        }

        /// <summary>
        /// Save the current graph to a new path
        /// </summary>
        public bool SaveAs()
        {
            if (_currentGraphData == null)
                return false;

            string defaultName = _currentGraphData.GraphName;
            string path = EditorUtility.SaveFilePanelInProject(
                "Save Dialogue Graph",
                defaultName,
                "asset",
                "Save your dialogue graph",
                _config.GraphsPath);

            if (string.IsNullOrEmpty(path))
                return false;

            // Update graph name from file name
            string fileName = Path.GetFileNameWithoutExtension(path);
            _currentGraphData.SetGraphName(fileName);

            return SaveToPath(path);
        }

        /// <summary>
        /// Save to a specific path
        /// </summary>
        private bool SaveToPath(string path)
        {
            try
            {
                // Ensure directory exists
                string directory = Path.GetDirectoryName(path);
                if (!AssetDatabase.IsValidFolder(directory))
                {
                    CreateFoldersRecursively(directory);
                }

                // Check if asset already exists
                var existingAsset = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(path);
                
                if (existingAsset != null)
                {
                    // Update existing asset
                    existingAsset.CopyFrom(_currentGraphData);
                    EditorUtility.SetDirty(existingAsset);
                }
                else
                {
                    // Create new asset
                    var assetToSave = _currentGraphData.Clone();
                    AssetDatabase.CreateAsset(assetToSave, path);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                _currentGraphPath = path;
                _isNewGraph = false;
                _lastSavedState = _currentGraphData.Clone();
                
                SetDirty(false);
                
                // Delete temp file after successful save
                DeleteTempFiles();
                
                OnGraphSaved?.Invoke(path);
                
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save graph: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Auto-save to temp file (called periodically)
        /// </summary>
        public void AutoSaveToTemp()
        {
            if (_currentGraphData == null || !_config.AutoSaveEnabled)
                return;

            if (!_isDirty)
                return;

            double currentTime = EditorApplication.timeSinceStartup;
            if (currentTime - _lastAutoSaveTime < _config.AutoSaveInterval)
                return;

            _lastAutoSaveTime = currentTime;
            SaveToTemp();
        }

        /// <summary>
        /// Force save to temp file
        /// </summary>
        public void SaveToTemp()
        {
            if (_currentGraphData == null)
                return;

            try
            {
                // Ensure temp directory exists
                string tempDir = _config.TempPath;
                if (!AssetDatabase.IsValidFolder(tempDir))
                {
                    CreateFoldersRecursively(tempDir);
                }

                // Save graph data
                string tempGraphPath = _config.TempGraphPath;
                var existingTemp = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(tempGraphPath);
                
                if (existingTemp != null)
                {
                    existingTemp.CopyFrom(_currentGraphData);
                    EditorUtility.SetDirty(existingTemp);
                }
                else
                {
                    var tempAsset = _currentGraphData.Clone();
                    AssetDatabase.CreateAsset(tempAsset, tempGraphPath);
                }

                // Save metadata
                var metadata = new DSTempGraphMetadata(
                    _currentGraphData.GraphName,
                    _currentGraphPath,
                    _isNewGraph);
                
                string metaPath = _config.TempMetaPath.Replace("Assets/", "");
                string fullMetaPath = Path.Combine(Application.dataPath, metaPath);
                File.WriteAllText(fullMetaPath, metadata.ToJson());

                AssetDatabase.SaveAssets();
                
                OnAutoSaved?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Auto-save failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Check if there's temp data to recover
        /// </summary>
        public static bool HasTempDataToRecover(DSEditorConfig config)
        {
            if (config == null)
                return false;

            string tempGraphPath = config.TempGraphPath;
            var tempGraph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(tempGraphPath);
            
            return tempGraph != null;
        }

        /// <summary>
        /// Get temp recovery data
        /// </summary>
        public static (DSDialogueGraphData graph, DSTempGraphMetadata metadata) GetTempRecoveryData(DSEditorConfig config)
        {
            if (config == null)
                return (null, null);

            string tempGraphPath = config.TempGraphPath;
            var tempGraph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(tempGraphPath);
            
            if (tempGraph == null)
                return (null, null);

            DSTempGraphMetadata metadata = null;
            string metaPath = config.TempMetaPath.Replace("Assets/", "");
            string fullMetaPath = Path.Combine(Application.dataPath, metaPath);
            
            if (File.Exists(fullMetaPath))
            {
                string json = File.ReadAllText(fullMetaPath);
                metadata = DSTempGraphMetadata.FromJson(json);
            }

            return (tempGraph, metadata);
        }

        /// <summary>
        /// Delete temp files
        /// </summary>
        public void DeleteTempFiles()
        {
            try
            {
                string tempGraphPath = _config.TempGraphPath;
                if (AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(tempGraphPath) != null)
                {
                    AssetDatabase.DeleteAsset(tempGraphPath);
                }

                string metaPath = _config.TempMetaPath.Replace("Assets/", "");
                string fullMetaPath = Path.Combine(Application.dataPath, metaPath);
                if (File.Exists(fullMetaPath))
                {
                    File.Delete(fullMetaPath);
                }

                AssetDatabase.Refresh();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to delete temp files: {ex.Message}");
            }
        }

        /// <summary>
        /// Mark the session as dirty (has unsaved changes)
        /// </summary>
        public void MarkDirty()
        {
            SetDirty(true);
        }

        /// <summary>
        /// Rename the current graph
        /// </summary>
        public bool RenameGraph(string newName)
        {
            if (_currentGraphData == null || string.IsNullOrWhiteSpace(newName))
                return false;

            string oldName = _currentGraphData.GraphName;
            
            // Update the graph data
            _currentGraphData.SetGraphName(newName);
            
            // If graph is already saved, rename the asset file too
            if (!_isNewGraph && !string.IsNullOrEmpty(_currentGraphPath))
            {
                try
                {
                    string directory = Path.GetDirectoryName(_currentGraphPath);
                    string newPath = Path.Combine(directory, $"{newName}.asset").Replace('\\', '/');
                    
                    // Only rename if the path actually changes
                    if (_currentGraphPath != newPath)
                    {
                        string error = AssetDatabase.RenameAsset(_currentGraphPath, newName);
                        
                        if (!string.IsNullOrEmpty(error))
                        {
                            Debug.LogError($"Failed to rename asset: {error}");
                            // Revert the name change in data
                            _currentGraphData.SetGraphName(oldName);
                            return false;
                        }
                        
                        _currentGraphPath = newPath;
                        
                        // Mark the asset as dirty so Unity saves the name change
                        var asset = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(_currentGraphPath);
                        if (asset != null)
                        {
                            asset.SetGraphName(newName);
                            EditorUtility.SetDirty(asset);
                            AssetDatabase.SaveAssets();
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to rename graph: {ex.Message}");
                    _currentGraphData.SetGraphName(oldName);
                    return false;
                }
                
                // Mark as dirty only for already-saved graphs (name is saved in asset)
                SetDirty(true);
            }
            // For new graphs, renaming doesn't make it dirty - it's just metadata
            
            return true;
        }

        /// <summary>
        /// The working copy only lives in memory. Without these flags Unity destroys it when the scene is reloaded
        /// (for example when scene changes are discarded), after which saving and dirty tracking silently stop.
        /// </summary>
        private static void KeepAlive(DSDialogueGraphData data)
        {
            data.hideFlags = HideFlags.HideAndDontSave;
        }

        private void SetDirty(bool dirty)
        {
            if (_isDirty != dirty)
            {
                _isDirty = dirty;
                OnDirtyStateChanged?.Invoke(_isDirty);
            }
        }

        private void CleanupCurrentSession()
        {
            _currentGraphData = null;
            _lastSavedState = null;
            _currentGraphPath = null;
            _isNewGraph = false;
            SetDirty(false);
        }

        private void CreateFoldersRecursively(string path)
        {
            string[] folders = path.Split('/');
            string currentPath = folders[0];

            for (int i = 1; i < folders.Length; i++)
            {
                string parentPath = currentPath;
                currentPath = $"{currentPath}/{folders[i]}";
                
                if (!AssetDatabase.IsValidFolder(currentPath))
                {
                    AssetDatabase.CreateFolder(parentPath, folders[i]);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            
            // Save to temp before disposing if dirty
            if (_isDirty && _currentGraphData != null)
            {
                SaveToTemp();
            }
        }
    }
}