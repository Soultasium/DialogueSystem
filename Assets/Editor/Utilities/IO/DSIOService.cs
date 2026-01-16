using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Config;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Elements;
using Soulpace.Dialogues.Editor.Utilities;
using Soulpace.Dialogues.Editor.Utilities.IO;
using Soulpace.Dialogues.Editor.Windows;
using Soulpace.Dialogues.ScriptableObjects;
using UnityEditor;

namespace Soulpace.Dialogues
{
    /// <summary>
    /// Main service class that orchestrates all dialogue system IO operations
    /// This replaces the static DSIOUtility class with a proper dependency-injected service
    /// </summary>
    public class DSIOService
    {
        private readonly IAssetManager _assetManager;
        private readonly IFolderManager _folderManager;
        private readonly INodeProcessor _nodeProcessor;
        private readonly IGroupProcessor _groupProcessor;
        private readonly ILogger _logger;
        private readonly DSIOConfiguration _configuration;

        private DSIOContext _currentContext;

        public DSIOService(
            IAssetManager assetManager,
            IFolderManager folderManager,
            INodeProcessor nodeProcessor,
            IGroupProcessor groupProcessor,
            ILogger logger,
            DSIOConfiguration configuration = null)
        {
            _assetManager = assetManager ?? throw new System.ArgumentNullException(nameof(assetManager));
            _folderManager = folderManager ?? throw new System.ArgumentNullException(nameof(folderManager));
            _nodeProcessor = nodeProcessor ?? throw new System.ArgumentNullException(nameof(nodeProcessor));
            _groupProcessor = groupProcessor ?? throw new System.ArgumentNullException(nameof(groupProcessor));
            _logger = logger ?? throw new System.ArgumentNullException(nameof(logger));
            _configuration = configuration ?? new DSIOConfiguration();
        }

        /// <summary>
        /// Initialize the service with a graph view and graph name
        /// </summary>
        public void Initialize(DSGraphView graphView, string graphName)
        {
            if (graphView == null) throw new System.ArgumentNullException(nameof(graphView));
            if (string.IsNullOrWhiteSpace(graphName)) throw new System.ArgumentException("Graph name cannot be null or empty", nameof(graphName));

            var graphConfig = _assetManager.GetOrCreateGraphConfigAsset(_configuration);
            _currentContext = new DSIOContext(graphConfig, graphView, graphName, _configuration);
            
            _logger.Log($"DSIOService initialized for graph: {graphName}");
        }

        /// <summary>
        /// Save the current dialogue graph
        /// </summary>
        public void Save()
        {
            if (_currentContext == null)
                throw new System.InvalidOperationException("DSIOService must be initialized before saving");

            try
            {
                _logger.Log($"Starting save operation for graph: {_currentContext.GraphFileName}");

                // Create necessary folders
                _folderManager.CreateStaticFolders(_currentContext);

                // Extract elements from graph view
                _currentContext.ExtractElementsFromGraphView();

                // Create main save data assets
                var graphData = _assetManager.CreateAsset<DSGraphSaveDataSO>(
                    _configuration.EditorGraphsPath,
                    $"{_currentContext.GraphFileName}Graph");

                var dialogueContainer = _assetManager.CreateAsset<DSDialogueContainerSO>(
                    _currentContext.ContainerFolderPath,
                    _currentContext.GraphFileName);

                // Initialize the assets
                graphData.Initialize(_currentContext.GraphFileName);
                dialogueContainer.Initialize(_currentContext.GraphFileName);

                // Save groups and nodes
                _groupProcessor.SaveGroups(_currentContext, graphData, dialogueContainer);
                _nodeProcessor.SaveNodes(_currentContext, graphData, dialogueContainer);

                // Save all assets to disk
                _assetManager.SaveAsset(graphData);
                _assetManager.SaveAsset(dialogueContainer);
                _assetManager.SaveAssets();
                _assetManager.RefreshAssetDatabase();

                _logger.Log($"Successfully saved graph: {_currentContext.GraphFileName}");
            }
            catch (System.Exception ex)
            {
                _logger.LogError($"Failed to save graph {_currentContext.GraphFileName}: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Load a dialogue graph from saved data
        /// </summary>
        public void Load()
        {
            if (_currentContext == null)
                throw new System.InvalidOperationException("DSIOService must be initialized before loading");

            try
            {
                _logger.Log($"Starting load operation for graph: {_currentContext.GraphFileName}");

                var graphData = _assetManager.LoadAsset<DSGraphSaveDataSO>(
                    _configuration.EditorGraphsPath,
                    $"{_currentContext.GraphFileName}Graph");

                if (graphData == null)
                {
                    string errorMessage = 
                        "Couldn't load the File!\n" +
                        $"The file at the following path could not be found:\n" +
                        $"{_configuration.EditorGraphsPath}/{_currentContext.GraphFileName}Graph.asset\n\n" +
                        "Make sure you chose the right file and it's placed at the folder path mentioned above";

                    EditorUtility.DisplayDialog("Load Error", errorMessage, "OK");
                    return;
                }

                // Update the editor window with the loaded file name
                DSEditorWindow.UpdateFileName(graphData.FileName);

                // Reset context and load data
                _currentContext.Reset();
                _groupProcessor.LoadGroups(_currentContext, graphData.Groups);
                _nodeProcessor.LoadNodes(_currentContext, graphData.Nodes);
                _nodeProcessor.LoadNodesConnections(_currentContext);

                _logger.Log($"Successfully loaded graph: {_currentContext.GraphFileName}");
            }
            catch (System.Exception ex)
            {
                _logger.LogError($"Failed to load graph {_currentContext.GraphFileName}: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Get all saved graph ScriptableObjects
        /// </summary>
        public List<DSGraphSaveDataSO> GetAllSavedGraphs()
        {
            return _assetManager.GetAllSavedGraphSO();
        }

        /// <summary>
        /// Get the current context (for advanced operations)
        /// </summary>
        public DSIOContext GetCurrentContext()
        {
            return _currentContext;
        }

        /// <summary>
        /// Dispose of the current context
        /// </summary>
        public void Dispose()
        {
            _currentContext?.Reset();
            _currentContext = null;
        }
    }
}
