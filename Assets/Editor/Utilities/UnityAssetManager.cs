using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Soulpace.Dialogues.Editor.Data.Config;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.ScriptableObjects;
using UnityEditor;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities
{
    /// <summary>
    /// Unity-specific implementation of asset management
    /// </summary>
    public class UnityAssetManager : IAssetManager
    {
        private readonly ILogger _logger;

        public UnityAssetManager(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public T CreateAsset<T>(string path, string assetName) where T : ScriptableObject
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path cannot be null or empty", nameof(path));
            
            if (string.IsNullOrWhiteSpace(assetName))
                throw new ArgumentException("Asset name cannot be null or empty", nameof(assetName));

            string fullPath = $"{path}/{assetName}.asset";
            
            T asset = LoadAsset<T>(path, assetName);

            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, fullPath);
                _logger.Log($"Created new asset: {fullPath}");
            }

            return asset;
        }

        public T LoadAsset<T>(string path, string assetName) where T : ScriptableObject
        {
            if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(assetName))
                return null;

            string fullPath = $"{path}/{assetName}.asset";
            return AssetDatabase.LoadAssetAtPath<T>(fullPath);
        }

        public void RemoveAsset(string path, string assetName)
        {
            if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(assetName))
                return;

            string fullPath = $"{path}/{assetName}.asset";
            if (AssetDatabase.DeleteAsset(fullPath))
            {
                _logger.Log($"Removed asset: {fullPath}");
            }
        }

        public void SaveAsset(UnityEngine.Object asset)
        {
            if (asset == null)
                return;

            EditorUtility.SetDirty(asset);
        }

        public void SaveAssets()
        {
            AssetDatabase.SaveAssets();
        }

        public void RefreshAssetDatabase()
        {
            AssetDatabase.Refresh();
        }

        public List<DSGraphSaveDataSO> GetAllSavedGraphSO()
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(DSGraphSaveDataSO)}");
            
            List<DSGraphSaveDataSO> graphSOs = new List<DSGraphSaveDataSO>();

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                DSGraphSaveDataSO dataSO = AssetDatabase.LoadAssetAtPath<DSGraphSaveDataSO>(path);
                
                if (dataSO != null)
                    graphSOs.Add(dataSO);
            }
            
            return graphSOs;
        }

        public DSGraphConfig GetOrCreateGraphConfigAsset(DSIOConfiguration config)
        {
            // Try to find existing config
            var existingConfig = AssetDatabase.FindAssets("t:DSGraphConfig")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<DSGraphConfig>)
                .FirstOrDefault();

            if (existingConfig != null)
                return existingConfig;

            _logger.LogWarning("No DSGraphConfig found. Creating a new one.");

            // Ensure the folder exists
            if (!AssetDatabase.IsValidFolder(config.DefaultFolderPath))
            {
                Directory.CreateDirectory(config.DefaultFolderPath);
                AssetDatabase.Refresh();
            }

            // Create and save a new DSGraphConfig
            var newConfig = ScriptableObject.CreateInstance<DSGraphConfig>();
            string assetPath = Path.Combine(config.DefaultFolderPath, config.DefaultAssetName);
            AssetDatabase.CreateAsset(newConfig, assetPath);
            AssetDatabase.SaveAssets();

            _logger.Log($"<color=cyan>Created new DSGraphConfig at: </color>{assetPath}");
            
            // Highlight the asset in the Project window
            Selection.activeObject = newConfig;

            return newConfig;
        }
    }
}
