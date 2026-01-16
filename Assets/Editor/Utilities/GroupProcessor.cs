using System;
using System.Collections.Generic;
using System.Linq;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Elements;
using Soulpace.Dialogues.Editor.Utilities.IO;
using Soulpace.Dialogues.ScriptableObjects;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities
{
    /// <summary>
    /// Handles all group-related operations
    /// </summary>
    public class GroupProcessor : IGroupProcessor
    {
        private readonly IAssetManager _assetManager;
        private readonly IFolderManager _folderManager;
        private readonly ILogger _logger;

        public GroupProcessor(IAssetManager assetManager, IFolderManager folderManager, ILogger logger)
        {
            _assetManager = assetManager ?? throw new ArgumentNullException(nameof(assetManager));
            _folderManager = folderManager ?? throw new ArgumentNullException(nameof(folderManager));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SaveGroups(DSIOContext context, DSGraphSaveDataSO graphData, DSDialogueContainerSO dialogueContainer)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (graphData == null) throw new ArgumentNullException(nameof(graphData));
            if (dialogueContainer == null) throw new ArgumentNullException(nameof(dialogueContainer));

            var groupNames = new List<string>();
            
            foreach (var group in context.Groups)
            {
                SaveGroupToGraph(group, graphData);
                SaveGroupToScriptableObject(context, group, dialogueContainer);
                groupNames.Add(group.title);
            }

            UpdateOldGroups(context, groupNames, graphData);
        }

        public void LoadGroups(DSIOContext context, List<DSGroupSaveData> groups)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (groups == null) throw new ArgumentNullException(nameof(groups));

            foreach (var groupData in groups)
            {
                try
                {
                    var group = context.GraphView.CreateGroup(groupData.Name, groupData.Position);
                    group.ID = groupData.ID;
                    
                    context.LoadedGroups.Add(group.ID, group);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to load group {groupData.Name}: {ex.Message}");
                }
            }
        }

        private void SaveGroupToGraph(DSGroup group, DSGraphSaveDataSO graphData)
        {
            var groupData = new DSGroupSaveData()
            {
                ID = group.ID,
                Name = group.title,
                Position = group.GetPosition().position
            };
            
            graphData.Groups.Add(groupData);
        }

        private void SaveGroupToScriptableObject(DSIOContext context, DSGroup group, DSDialogueContainerSO dialogueContainer)
        {
            string groupName = group.title;
            
            _folderManager.CreateFolder($"{context.ContainerFolderPath}/Groups", groupName);
            _folderManager.CreateFolder($"{context.ContainerFolderPath}/Groups/{groupName}", "Dialogues");

            var dialogueGroup = _assetManager.CreateAsset<DSDialogueGroupSO>(
                $"{context.ContainerFolderPath}/Groups/{groupName}", 
                groupName);
            
            dialogueGroup.Initialize(groupName);
            
            context.CreatedDialogueGroups.Add(group.ID, dialogueGroup);
            dialogueContainer.DialogueGroups.Add(dialogueGroup, new List<DSDialogueSO>());
            
            _assetManager.SaveAsset(dialogueGroup);
        }

        private void UpdateOldGroups(DSIOContext context, List<string> currentGroupNames, DSGraphSaveDataSO graphData)
        {
            if (graphData.OldGroupNames == null || graphData.OldGroupNames.Count == 0)
            {
                graphData.OldGroupNames = new List<string>(currentGroupNames);
                return;
            }

            var groupsToRemove = graphData.OldGroupNames.Except(currentGroupNames).ToList();

            foreach (var groupToRemove in groupsToRemove)
            {
                _folderManager.RemoveFolder($"{context.ContainerFolderPath}/Groups/{groupToRemove}");
            }
            
            graphData.OldGroupNames = new List<string>(currentGroupNames);
        }
    }

}
