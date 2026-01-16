using System;
using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Config;
using Soulpace.Dialogues.ScriptableObjects;

namespace Soulpace.Dialogues.Editor.Utilities.IO
{
    using Elements;
    
    /// <summary>
    /// Context object that holds the current state of IO operations
    /// </summary>
    public class DSIOContext
    {
        public DSGraphConfig GraphConfig { get; private set; }
        public DSGraphView GraphView { get; private set; }
        public string GraphFileName { get; private set; }
        public string ContainerFolderPath { get; private set; }
        public DSIOConfiguration Configuration { get; private set; }
        
        // Collections for current operation
        public List<DSGroup> Groups { get; private set; } = new List<DSGroup>();
        public List<DSNode> Nodes { get; private set; } = new List<DSNode>();
        
        // Tracking created assets
        public Dictionary<string, DSDialogueGroupSO> CreatedDialogueGroups { get; private set; } = new Dictionary<string, DSDialogueGroupSO>();
        public Dictionary<string, DSDialogueSO> CreatedDialogues { get; private set; } = new Dictionary<string, DSDialogueSO>();
        
        // Tracking loaded elements
        public Dictionary<string, DSGroup> LoadedGroups { get; private set; } = new Dictionary<string, DSGroup>();
        public Dictionary<string, DSNode> LoadedNodes { get; private set; } = new Dictionary<string, DSNode>();

        public string DialoguesPath => GraphConfig?.SaveDialoguesPath ?? string.Empty;

        public DSIOContext(DSGraphConfig graphConfig, DSGraphView graphView, string graphFileName, DSIOConfiguration configuration)
        {
            GraphConfig = graphConfig ?? throw new ArgumentNullException(nameof(graphConfig));
            GraphView = graphView ?? throw new ArgumentNullException(nameof(graphView));
            GraphFileName = graphFileName ?? throw new ArgumentNullException(nameof(graphFileName));
            Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            
            ContainerFolderPath = $"{configuration.DialogueSystemPath}/{graphFileName}";
        }

        public void Reset()
        {
            Groups.Clear();
            Nodes.Clear();
            CreatedDialogueGroups.Clear();
            CreatedDialogues.Clear();
            LoadedGroups.Clear();
            LoadedNodes.Clear();
        }

        public void ExtractElementsFromGraphView()
        {
            Groups.Clear();
            Nodes.Clear();
            
            GraphView.graphElements.ForEach(element =>
            {
                switch (element)
                {
                    case DSNode node:
                        Nodes.Add(node);
                        break;
                    case DSGroup group:
                        Groups.Add(group);
                        break;
                }
            });
        }
    }
}
