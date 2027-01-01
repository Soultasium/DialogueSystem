using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using UnityEditor;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;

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
        /// The graphs folder with everything below it. Folders and graphs are sorted by name.
        /// </summary>
        public DSGraphFolder GetGraphTree()
        {
            EnsureDirectoryExists(_config.GraphsPath);

            // One search for the whole tree, then each folder takes its own.
            ILookup<string, DSGraphInfo> graphs = FindGraphs(_config.GraphsPath)
                .ToLookup(graph => Path.GetDirectoryName(graph.Path).Replace('\\', '/'));

            return BuildFolder(_config.GraphsPath.TrimEnd('/'), graphs);
        }

        /// <summary>
        /// Graphs of the project that are not in the graphs folder. Auto-save copies are left out.
        /// </summary>
        public List<DSGraphInfo> GetUnsortedGraphs() =>
            Sorted(FindGraphs("Assets")
                .Where(graph => !IsInside(graph.Path, _config.GraphsPath) && !IsInside(graph.Path, _config.TempPath)));

        private static DSGraphFolder BuildFolder(string path, ILookup<string, DSGraphInfo> graphs)
        {
            var folder = new DSGraphFolder
            {
                Name = Path.GetFileName(path),
                Path = path,
                Graphs = Sorted(graphs[path])
            };

            foreach (string subFolder in AssetDatabase.GetSubFolders(path)
                         .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
            {
                folder.Folders.Add(BuildFolder(subFolder, graphs));
            }

            return folder;
        }

        private static IEnumerable<DSGraphInfo> FindGraphs(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(DSDialogueGraphData)}", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var graph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(path);

                if (graph == null)
                    continue;

                yield return new DSGraphInfo
                {
                    Name = GetDisplayName(graph, path),
                    Path = path,
                    LastModified = graph.LastModifiedTimestamp
                };
            }
        }

        /// <summary>
        /// The graph's name, or its file name: a graph made with the Project window's Create menu has none.
        /// </summary>
        public static string GetDisplayName(DSDialogueGraphData graph, string path) =>
            string.IsNullOrWhiteSpace(graph.GraphName)
                ? Path.GetFileNameWithoutExtension(path)
                : graph.GraphName;

        private static List<DSGraphInfo> Sorted(IEnumerable<DSGraphInfo> graphs) =>
            graphs.OrderBy(graph => graph.Name, StringComparer.OrdinalIgnoreCase).ToList();

        private static bool IsInside(string path, string folder) =>
            path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Move a graph into another folder, keeping its file name and every reference to it.
        /// Returns the new path, or null with the reason in <paramref name="error"/>.
        /// </summary>
        public string MoveGraph(string path, string folder, out string error)
        {
            string target = $"{folder.TrimEnd('/')}/{Path.GetFileName(path)}";

            if (target == path)
            {
                error = "The graph is in that folder already.";
                return null;
            }

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(target) != null)
            {
                error = $"'{Path.GetFileName(path)}' already exists in '{folder}'.";
                return null;
            }

            error = AssetDatabase.MoveAsset(path, target);
            return string.IsNullOrEmpty(error) ? target : null;
        }

        /// <summary>
        /// Where <paramref name="path"/> is after <paramref name="from"/> (the file or a folder around it) moved to
        /// <paramref name="to"/>. Unchanged when the move does not concern it.
        /// </summary>
        public static string Relocate(string path, string from, string to)
        {
            if (path == from)
                return to;

            return path != null && path.StartsWith(from + "/", StringComparison.Ordinal)
                ? to + path.Substring(from.Length)
                : path;
        }

        /// <summary>
        /// A graph named after its file keeps being so when the file is renamed. A name of its own stays.
        /// Returns true when the name changed.
        /// </summary>
        public static bool FollowFileRename(DSDialogueGraphData graph, string from, string to)
        {
            string oldName = Path.GetFileNameWithoutExtension(from);
            string newName = Path.GetFileNameWithoutExtension(to);

            if (graph == null || oldName == newName || graph.GraphName != oldName)
                return false;

            graph.SetGraphName(newName);
            return true;
        }

        /// <summary>
        /// Load a graph
        /// </summary>
        public DSDialogueGraphData LoadGraph(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            return AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(path);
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
    /// A folder of the graph list.
    /// </summary>
    public class DSGraphFolder
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public List<DSGraphFolder> Folders { get; } = new List<DSGraphFolder>();
        public List<DSGraphInfo> Graphs { get; set; } = new List<DSGraphInfo>();
    }

    /// <summary>
    /// Information about a graph file
    /// </summary>
    public class DSGraphInfo
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public long LastModified { get; set; }
        
        public DateTime LastModifiedDateTime => 
            LastModified > 0 
                ? DateTimeOffset.FromUnixTimeSeconds(LastModified).LocalDateTime 
                : DateTime.MinValue;
    }
}