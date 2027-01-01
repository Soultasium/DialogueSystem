using System.IO;
using AnimaForge.Dialogues.Editor.Data.Config;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Provides access to the DSEditorConfig ScriptableObject.
    /// Handles finding, creating, and caching the config asset.
    /// </summary>
    public static class DSEditorConfigProvider
    {
        private const string DEFAULT_CONFIG_PATH = "Assets/DialogueSystem/EditorData/DSEditorConfig.asset";
        private const string CONFIG_SEARCH_FILTER = "t:DSEditorConfig";
        
        private static DSEditorConfig _cachedConfig;

        /// <summary>
        /// Get the editor config, creating one if it doesn't exist
        /// </summary>
        public static DSEditorConfig GetConfig()
        {
            if (_cachedConfig != null)
                return _cachedConfig;

            // Try to find existing config
            _cachedConfig = FindExistingConfig();
            
            if (_cachedConfig == null)
            {
                // Create new config
                _cachedConfig = CreateDefaultConfig();
            }

            return _cachedConfig;
        }

        /// <summary>
        /// Find an existing config asset in the project
        /// </summary>
        private static DSEditorConfig FindExistingConfig()
        {
            // Search for existing config
            string[] guids = AssetDatabase.FindAssets(CONFIG_SEARCH_FILTER);
            
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var config = AssetDatabase.LoadAssetAtPath<DSEditorConfig>(path);
                
                if (config != null)
                {
                    if (guids.Length > 1)
                    {
                        Debug.LogWarning($"Multiple DSEditorConfig assets found. Using: {path}");
                    }
                    return config;
                }
            }

            return null;
        }

        /// <summary>
        /// Create a new default config asset
        /// </summary>
        private static DSEditorConfig CreateDefaultConfig()
        {
            // Ensure directory exists
            string directory = Path.GetDirectoryName(DEFAULT_CONFIG_PATH);
            EnsureDirectoryExists(directory);

            // Create config
            var config = ScriptableObject.CreateInstance<DSEditorConfig>();
            AssetDatabase.CreateAsset(config, DEFAULT_CONFIG_PATH);
            AssetDatabase.SaveAssets();
            
            Debug.Log($"Created new DSEditorConfig at: {DEFAULT_CONFIG_PATH}");
            
            return config;
        }

        /// <summary>
        /// Clear the cached config (useful for testing or when config is deleted)
        /// </summary>
        public static void ClearCache()
        {
            _cachedConfig = null;
        }

        /// <summary>
        /// Select the config asset in the Project window
        /// </summary>
        public static void SelectConfigInProject()
        {
            var config = GetConfig();
            if (config != null)
            {
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
        }

        private static void EnsureDirectoryExists(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] folders = path.Split('\\', '/');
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
}
