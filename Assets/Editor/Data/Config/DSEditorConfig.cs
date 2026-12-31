using AnimaForge.Dialogues.Runtime;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Config
{
    /// <summary>
    /// Central configuration ScriptableObject for the Dialogue System Editor.
    /// All paths and settings are configured here.
    /// </summary>
    [CreateAssetMenu(fileName = "DSEditorConfig", menuName = "Dialogue System/Editor Config", order = 20)]
    public class DSEditorConfig : ScriptableObject
    {
        private const string DEFAULT_EDITOR_DATA_PATH = "Assets/DialogueSystem/EditorData";
        private const string DEFAULT_RUNTIME_DATA_PATH = "Assets/DialogueSystem/Dialogues";
        private const string DEFAULT_TEMP_PATH = "Assets/DialogueSystem/Temp";
        
        [Header("Editor Paths")]
        [Tooltip("Path where dialogue graph files are saved (editor-only data)")]
        [SerializeField] private string _graphsPath = DEFAULT_EDITOR_DATA_PATH + "/Graphs";
        
        [Tooltip("Path for temporary/auto-save files for crash recovery")]
        [SerializeField] private string _tempPath = DEFAULT_TEMP_PATH;
        
        [Header("Runtime Paths")]
        [Tooltip("Path where runtime dialogue data is exported")]
        [SerializeField] private string _runtimeDialoguesPath = DEFAULT_RUNTIME_DATA_PATH;
        
        [Header("Speakers")]
        [Tooltip("Speakers offered by the Speaker drop-down of dialogue nodes")]
        [SerializeField] private SpeakerDatabase _speakerDatabase;
        
        [Header("Auto-Save Settings")]
        [Tooltip("Enable auto-save to temp file")]
        [SerializeField] private bool _autoSaveEnabled = true;
        
        [Tooltip("Auto-save interval in seconds")]
        [Range(30f, 300f)]
        [SerializeField] private float _autoSaveInterval = 60f;
        
        [Header("UI Settings")]
        [Tooltip("Color for unsaved/dirty graph buttons")]
        [SerializeField] private Color _dirtyIndicatorColor = new Color(1f, 0.7f, 0.2f, 1f);
        
        [Tooltip("Color for active/selected graph button")]
        [SerializeField] private Color _activeGraphColor = new Color(0.3f, 0.6f, 0.9f, 1f);

        // Path Properties
        public string GraphsPath => _graphsPath;
        public string TempPath => _tempPath;
        public string RuntimeDialoguesPath => _runtimeDialoguesPath;
        
        public SpeakerDatabase SpeakerDatabase
        {
            get => _speakerDatabase;
            set => _speakerDatabase = value;
        }
        
        // Computed paths
        public string TempGraphPath => $"{_tempPath}/TempGraph.asset";
        public string TempMetaPath => $"{_tempPath}/TempMeta.json";
        
        // Auto-save Properties
        public bool AutoSaveEnabled => _autoSaveEnabled;
        public float AutoSaveInterval => _autoSaveInterval;
        
        // UI Properties
        public Color DirtyIndicatorColor => _dirtyIndicatorColor;
        public Color ActiveGraphColor => _activeGraphColor;

        /// <summary>
        /// Gets the full path for a specific graph file
        /// </summary>
        public string GetGraphFilePath(string graphName)
        {
            return $"{_graphsPath}/{graphName}.asset";
        }
        
        /// <summary>
        /// Gets the runtime export path for a specific dialogue
        /// </summary>
        public string GetRuntimeDialoguePath(string dialogueName)
        {
            return $"{_runtimeDialoguesPath}/{dialogueName}";
        }

        private void OnValidate()
        {
            // Ensure paths don't end with slashes
            _graphsPath = _graphsPath.TrimEnd('/');
            _tempPath = _tempPath.TrimEnd('/');
            _runtimeDialoguesPath = _runtimeDialoguesPath.TrimEnd('/');

            // Another database may have been assigned.
            SpeakerDatabase.NotifyEdited();
        }

        /// <summary>
        /// Creates a default configuration instance (for use when no config exists)
        /// </summary>
        public static DSEditorConfig CreateDefault()
        {
            var config = CreateInstance<DSEditorConfig>();
            return config;
        }
    }
}
