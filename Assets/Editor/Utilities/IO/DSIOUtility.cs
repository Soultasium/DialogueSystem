using System;
using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Config;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Elements;
using Soulpace.Dialogues.ScriptableObjects;

namespace Soulpace.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Static facade that maintains backward compatibility with existing code
    /// while using the new service-based architecture internally
    /// </summary>
    public static class DSIOUtility
    {
        private static DSIOService s_service;
        private static DSIOConfiguration s_defaultConfiguration = new DSIOConfiguration();

        /// <summary>
        /// Initialize the utility with a graph view and name
        /// </summary>
        public static void Initialize(DSGraphView graphView, string graphName)
        {
            s_service = DSIOServiceFactory.CreateDefault(s_defaultConfiguration);
            s_service.Initialize(graphView, graphName);
        }

        /// <summary>
        /// Save the current dialogue graph
        /// </summary>
        public static void Save()
        {
            if (s_service == null)
                throw new InvalidOperationException("DSIOUtility must be initialized before use");

            s_service.Save();
        }

        /// <summary>
        /// Load a dialogue graph from saved data
        /// </summary>
        public static void Load()
        {
            if (s_service == null)
                throw new InvalidOperationException("DSIOUtility must be initialized before use");

            s_service.Load();
        }

        /// <summary>
        /// Get all saved graph ScriptableObjects
        /// </summary>
        public static List<DSGraphSaveDataSO> GetAllSavedGraphSO()
        {
            if (s_service == null)
            {
                // For backward compatibility, create a temporary service just for this call
                var tempService = DSIOServiceFactory.CreateDefault(s_defaultConfiguration);
                return tempService.GetAllSavedGraphs();
            }

            return s_service.GetAllSavedGraphs();
        }

        /// <summary>
        /// Get or create the graph config asset
        /// </summary>
        public static DSGraphConfig GetOrCreateGraphConfigAsset()
        {
            var logger = new UnityDebugLogger();
            var assetManager = new UnityAssetManager(logger);
            return assetManager.GetOrCreateGraphConfigAsset(s_defaultConfiguration);
        }

        /// <summary>
        /// Set custom configuration for the utility
        /// </summary>
        public static void SetConfiguration(DSIOConfiguration configuration)
        {
            s_defaultConfiguration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <summary>
        /// Get the current service instance (for advanced operations)
        /// </summary>
        public static DSIOService GetService()
        {
            return s_service;
        }

        /// <summary>
        /// Dispose of the current service
        /// </summary>
        public static void Dispose()
        {
            s_service?.Dispose();
            s_service = null;
        }
    }
}
