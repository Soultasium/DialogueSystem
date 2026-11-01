using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Repository for managing dialogue graph files.
    /// Handles loading, saving, and listing graphs.
    /// </summary>
    public class GraphRepository
    {
        private readonly DSEditorConfig _config;

        public GraphRepository(DSEditorConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// Get all available graphs (both old and new formats)
        /// </summary>
        public List<DSGraphInfo> GetAllGraphs()
        {
            var graphs = new List<DSGraphInfo>();
            
            EnsureDirectoryExists(_config.GraphsPath);
            
            // Find all graph assets
            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { _config.GraphsPath });
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                
                if (asset is DSDialogueGraphData newFormat)
                {
                    graphs.Add(new DSGraphInfo
                    {
                        Name = newFormat.GraphName,
                        Path = path,
                        IsLegacyFormat = false,
                        LastModified = newFormat.LastModifiedTimestamp
                    });
                }
                else if (asset is DSGraphSaveDataSO legacyFormat)
                {
                    graphs.Add(new DSGraphInfo
                    {
                        Name = legacyFormat.FileName,
                        Path = path,
                        IsLegacyFormat = true,
                        LastModified = 0 // Legacy format doesn't have timestamp
                    });
                }
            }
            
            // Sort by name
            graphs.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            
            return graphs;
        }

        /// <summary>
        /// Load a graph, converting from legacy format if necessary
        /// </summary>
        public DSDialogueGraphData LoadGraph(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            
            if (asset is DSDialogueGraphData newFormat)
            {
                return newFormat;
            }
            
            if (asset is DSGraphSaveDataSO legacyFormat)
            {
                // Convert legacy format to new format
                return DSGraphDataConverter.ConvertFromLegacy(legacyFormat);
            }
            
            return null;
        }

        /// <summary>
        /// Save a graph to the specified path
        /// </summary>
        public bool SaveGraph(DSDialogueGraphData graphData, string path)
        {
            if (graphData == null || string.IsNullOrEmpty(path))
                return false;

            try
            {
                EnsureDirectoryExists(Path.GetDirectoryName(path));
                
                var existingAsset = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(path);
                
                if (existingAsset != null)
                {
                    existingAsset.CopyFrom(graphData);
                    EditorUtility.SetDirty(existingAsset);
                }
                else
                {
                    var assetToSave = graphData.Clone();
                    AssetDatabase.CreateAsset(assetToSave, path);
                }
                
                AssetDatabase.SaveAssets();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save graph: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Create a new empty graph
        /// </summary>
        public DSDialogueGraphData CreateNewGraph(string name)
        {
            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize(name);
            return graph;
        }

        /// <summary>
        /// Delete a graph file
        /// </summary>
        public bool DeleteGraph(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            return AssetDatabase.DeleteAsset(path);
        }

        /// <summary>
        /// Rename a graph
        /// </summary>
        public bool RenameGraph(string oldPath, string newName)
        {
            if (string.IsNullOrEmpty(oldPath) || string.IsNullOrEmpty(newName))
                return false;

            string directory = Path.GetDirectoryName(oldPath);
            string newPath = Path.Combine(directory, $"{newName}.asset");
            
            string error = AssetDatabase.RenameAsset(oldPath, newName);
            
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError($"Failed to rename graph: {error}");
                return false;
            }

            // Also update the graph name inside the asset
            var graph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(newPath);
            if (graph != null)
            {
                graph.SetGraphName(newName);
                EditorUtility.SetDirty(graph);
                AssetDatabase.SaveAssets();
            }

            return true;
        }

        /// <summary>
        /// Duplicate a graph
        /// </summary>
        public DSDialogueGraphData DuplicateGraph(string sourcePath, string newName)
        {
            var sourceGraph = LoadGraph(sourcePath);
            if (sourceGraph == null)
                return null;

            var duplicate = sourceGraph.Clone();
            duplicate.Initialize(newName); // This generates a new ID
            
            return duplicate;
        }

        /// <summary>
        /// Migrate a legacy graph to new format
        /// </summary>
        public bool MigrateLegacyGraph(string legacyPath)
        {
            var legacyAsset = AssetDatabase.LoadAssetAtPath<DSGraphSaveDataSO>(legacyPath);
            if (legacyAsset == null)
                return false;

            var newFormat = DSGraphDataConverter.ConvertFromLegacy(legacyAsset);
            if (newFormat == null)
                return false;

            // Save new format with same name but different extension/location
            string directory = Path.GetDirectoryName(legacyPath);
            string name = Path.GetFileNameWithoutExtension(legacyPath);
            
            // Remove "Graph" suffix if present (legacy naming convention)
            if (name.EndsWith("Graph"))
            {
                name = name.Substring(0, name.Length - 5);
            }
            
            string newPath = Path.Combine(directory, $"{name}.asset");
            
            // If file already exists, add a suffix
            int counter = 1;
            while (AssetDatabase.LoadAssetAtPath<ScriptableObject>(newPath) != null)
            {
                newPath = Path.Combine(directory, $"{name}_v2_{counter}.asset");
                counter++;
            }

            return SaveGraph(newFormat, newPath);
        }

        /// <summary>
        /// Check if a graph with the given name exists
        /// </summary>
        public bool GraphExists(string name)
        {
            string path = Path.Combine(_config.GraphsPath, $"{name}.asset");
            return AssetDatabase.LoadAssetAtPath<ScriptableObject>(path) != null;
        }

        /// <summary>
        /// Check if a graph with the given name exists, optionally excluding a specific path
        /// </summary>
        public bool GraphExists(string name, string excludePath)
        {
            string path = Path.Combine(_config.GraphsPath, $"{name}.asset");
            
            // Normalize paths for comparison
            path = path.Replace("\\", "/");
            excludePath = excludePath?.Replace("\\", "/");
            
            if (path == excludePath)
                return false;
                
            return AssetDatabase.LoadAssetAtPath<ScriptableObject>(path) != null;
        }

        /// <summary>
        /// Get a unique graph name using (n) format
        /// </summary>
        public string GetUniqueGraphName(string baseName, string excludePath = null)
        {
            // Clean up the base name - remove any existing (n) suffix
            string cleanBaseName = RemoveNumericalSuffix(baseName);
            
            if (!GraphExists(cleanBaseName, excludePath))
                return cleanBaseName;

            int counter = 1;
            string uniqueName;
            
            do
            {
                uniqueName = $"{cleanBaseName} ({counter})";
                counter++;
            }
            while (GraphExists(uniqueName, excludePath));

            return uniqueName;
        }

        /// <summary>
        /// Remove existing numerical suffix like " (1)" or " (2)" from a name
        /// </summary>
        private string RemoveNumericalSuffix(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            // Match pattern like " (1)", " (2)", etc. at the end
            var match = Regex.Match(name, @"^(.+?)\s*\(\d+\)$");
            if (match.Success)
            {
                return match.Groups[1].Value.TrimEnd();
            }
            
            return name;
        }

        /// <summary>
        /// Validate and sanitize a graph name
        /// </summary>
        public string SanitizeGraphName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "Untitled";

            // Remove invalid filename characters
            char[] invalidChars = Path.GetInvalidFileNameChars();
            foreach (char c in invalidChars)
            {
                name = name.Replace(c.ToString(), "");
            }

            // Trim whitespace
            name = name.Trim();

            if (string.IsNullOrWhiteSpace(name))
                return "Untitled";

            return name;
        }

        private void EnsureDirectoryExists(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            if (AssetDatabase.IsValidFolder(path))
                return;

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
    }

    /// <summary>
    /// Information about a graph file
    /// </summary>
    public class DSGraphInfo
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public bool IsLegacyFormat { get; set; }
        public long LastModified { get; set; }
        
        public DateTime LastModifiedDateTime => 
            LastModified > 0 
                ? DateTimeOffset.FromUnixTimeSeconds(LastModified).LocalDateTime 
                : DateTime.MinValue;
    }
}