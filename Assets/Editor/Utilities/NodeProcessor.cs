using System;
using System.Collections.Generic;
using System.Linq;
using Soulpace.Dialogues.Data;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Elements;
using Soulpace.Dialogues.Editor.Utilities.Collections;
using Soulpace.Dialogues.Editor.Utilities.IO;
using Soulpace.Dialogues.ScriptableObjects;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities
{
    /// <summary>
    /// Handles all node-related operations
    /// </summary>
    public class NodeProcessor : INodeProcessor
    {
        private readonly IAssetManager _assetManager;
        private readonly IFolderManager _folderManager;
        private readonly ILogger _logger;

        public NodeProcessor(IAssetManager assetManager, IFolderManager folderManager, ILogger logger)
        {
            _assetManager = assetManager ?? throw new ArgumentNullException(nameof(assetManager));
            _folderManager = folderManager ?? throw new ArgumentNullException(nameof(folderManager));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SaveNodes(DSIOContext context, DSGraphSaveDataSO graphData, DSDialogueContainerSO dialogueContainer)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (graphData == null) throw new ArgumentNullException(nameof(graphData));
            if (dialogueContainer == null) throw new ArgumentNullException(nameof(dialogueContainer));

            var groupedNodeNames = new SerializableDictionary<string, List<string>>();
            var ungroupedNodeNames = new List<string>();
            
            foreach (var node in context.Nodes)
            {
                SaveNodeToGraph(node, graphData);
                SaveNodeToScriptableObject(context, node, dialogueContainer);

                if (node.Group != null)
                {
                    groupedNodeNames.AddItem(node.Group.title, node.DialogueName);
                }
                else
                {
                    ungroupedNodeNames.Add(node.DialogueName);
                }
            }

            UpdateDialogueChoicesConnections(context);
            UpdateOldGroupedNodes(context, groupedNodeNames, graphData);
            UpdateOldUngroupedNodes(context, ungroupedNodeNames, graphData);
        }

        public void LoadNodes(DSIOContext context, List<DSNodeSaveData> nodes)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (nodes == null) throw new ArgumentNullException(nameof(nodes));

            foreach (var nodeData in nodes)
            {
                try
                {
                    var choices = CloneNodeChoices(nodeData.Choices);
                    var node = context.GraphView.CreateNode(nodeData.Name, nodeData.DialogueType, nodeData.Position, false);
                    
                    node.ID = nodeData.ID;
                    node.Choices = choices;
                    node.Text = nodeData.Text;
                    
                    node.Draw();
                    
                    context.GraphView.AddElement(node);
                    context.LoadedNodes.Add(node.ID, node);

                    if (!string.IsNullOrEmpty(nodeData.GroupID) && context.LoadedGroups.ContainsKey(nodeData.GroupID))
                    {
                        var group = context.LoadedGroups[nodeData.GroupID];
                        node.Group = group;
                        group.AddElement(node);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to load node {nodeData.Name}: {ex.Message}");
                }
            }
        }

        public void LoadNodesConnections(DSIOContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            foreach (var loadedNode in context.LoadedNodes)
            {
                try
                {
                    foreach (var visualElement in loadedNode.Value.outputContainer.Children())
                    {
                        if (!(visualElement is Port choicePort))
                            continue;

                        var choiceData = choicePort.userData as DSChoiceSaveData;
                        
                        if (choiceData == null || string.IsNullOrEmpty(choiceData.NodeID))
                            continue;

                        if (!context.LoadedNodes.ContainsKey(choiceData.NodeID))
                            continue;
                        
                        var nextNode = context.LoadedNodes[choiceData.NodeID];
                        var nextNodeInputPort = nextNode.inputContainer.Children().FirstOrDefault() as Port;
                        
                        if (nextNodeInputPort == null)
                            continue;

                        var edge = choicePort.ConnectTo(nextNodeInputPort);
                        context.GraphView.AddElement(edge);
                    }
                    
                    loadedNode.Value.RefreshPorts();
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to load connections for node {loadedNode.Key}: {ex.Message}");
                }
            }
        }

        private void SaveNodeToGraph(DSNode node, DSGraphSaveDataSO graphData)
        {
            var choices = CloneNodeChoices(node.Choices);
            
            var nodeData = new DSNodeSaveData()
            {
                ID = node.ID,
                Name = node.DialogueName,
                Choices = choices,
                Text = node.Text,
                GroupID = node.Group?.ID,
                DialogueType = node.DialogueType,
                Position = node.GetPosition().position
            };
            
            graphData.Nodes.Add(nodeData);
        }

        private void SaveNodeToScriptableObject(DSIOContext context, DSNode node, DSDialogueContainerSO dialogueContainer)
        {
            DSDialogueSO dialogue;

            if (node.Group != null)
            {
                dialogue = _assetManager.CreateAsset<DSDialogueSO>(
                    $"{context.ContainerFolderPath}/Groups/{node.Group.title}/Dialogues",
                    node.DialogueName);

                if (context.CreatedDialogueGroups.ContainsKey(node.Group.ID))
                {
                    dialogueContainer.DialogueGroups.AddItem(context.CreatedDialogueGroups[node.Group.ID], dialogue);
                }
            }
            else
            {
                dialogue = _assetManager.CreateAsset<DSDialogueSO>(
                    $"{context.ContainerFolderPath}/Global/Dialogues", 
                    node.DialogueName);
                
                dialogueContainer.UngroupedDialogue.Add(dialogue);
            }

            dialogue.Initialize(
                node.DialogueName,
                node.Text,
                ConvertNodeChoicesToDialogueChoices(node.Choices),
                node.DialogueType,
                node.IsStartingNode()
            );

            context.CreatedDialogues.Add(node.ID, dialogue);
            _assetManager.SaveAsset(dialogue);
        }

        private List<DSDialogueChoiceData> ConvertNodeChoicesToDialogueChoices(List<DSChoiceSaveData> nodeChoices)
        {
            var dialogueChoices = new List<DSDialogueChoiceData>();

            foreach (var nodeChoice in nodeChoices)
            {
                var choiceData = new DSDialogueChoiceData()
                {
                    Text = nodeChoice.Text
                };

                dialogueChoices.Add(choiceData);
            }
            
            return dialogueChoices;
        }

        private void UpdateDialogueChoicesConnections(DSIOContext context)
        {
            foreach (var node in context.Nodes)
            {
                if (!context.CreatedDialogues.ContainsKey(node.ID))
                    continue;

                var dialogue = context.CreatedDialogues[node.ID];

                for (int i = 0; i < node.Choices.Count; ++i)
                {
                    var nodeChoice = node.Choices[i];
                    
                    if (string.IsNullOrEmpty(nodeChoice.NodeID) || !context.CreatedDialogues.ContainsKey(nodeChoice.NodeID))
                        continue;
                    
                    dialogue.Choices[i].NextDialogue = context.CreatedDialogues[nodeChoice.NodeID];
                    _assetManager.SaveAsset(dialogue);
                }
            }
        }

        private void UpdateOldGroupedNodes(DSIOContext context, SerializableDictionary<string, List<string>> currentGroupedNodeNames, DSGraphSaveDataSO graphData)
        {
            if (graphData.OldGroupedNodeNames == null || graphData.OldGroupedNodeNames.Count == 0)
            {
                graphData.OldGroupedNodeNames = new SerializableDictionary<string, List<string>>(currentGroupedNodeNames);
                return;
            }

            foreach (var oldGroupedNode in graphData.OldGroupedNodeNames)
            {
                var nodesToRemove = new List<string>();
                
                if (currentGroupedNodeNames.ContainsKey(oldGroupedNode.Key))
                {
                    nodesToRemove = oldGroupedNode.Value.Except(currentGroupedNodeNames[oldGroupedNode.Key]).ToList();
                }
                else
                {
                    nodesToRemove = oldGroupedNode.Value;
                }

                foreach (var nodeToRemove in nodesToRemove)
                {
                    _assetManager.RemoveAsset($"{context.ContainerFolderPath}/Groups/{oldGroupedNode.Key}/Dialogues", nodeToRemove);
                }
            }
            
            graphData.OldGroupedNodeNames = new SerializableDictionary<string, List<string>>(currentGroupedNodeNames);
        }

        private void UpdateOldUngroupedNodes(DSIOContext context, List<string> currentUngroupedNodeNames, DSGraphSaveDataSO graphData)
        {
            if (graphData.OldUngroupedNodeNames == null || graphData.OldUngroupedNodeNames.Count == 0)
            {
                graphData.OldUngroupedNodeNames = new List<string>(currentUngroupedNodeNames);
                return;
            }

            var nodesToRemove = graphData.OldUngroupedNodeNames.Except(currentUngroupedNodeNames).ToList();

            foreach (var nodeToRemove in nodesToRemove)
            {
                _assetManager.RemoveAsset($"{context.ContainerFolderPath}/Global/Dialogues", nodeToRemove);
            }

            graphData.OldUngroupedNodeNames = new List<string>(currentUngroupedNodeNames);
        }

        private List<DSChoiceSaveData> CloneNodeChoices(List<DSChoiceSaveData> nodeChoices)
        {
            var choices = new List<DSChoiceSaveData>();

            foreach (var choice in nodeChoices)
            {
                var choiceData = new DSChoiceSaveData()
                {
                    Text = choice.Text,
                    NodeID = choice.NodeID
                };
                
                choices.Add(choiceData);
            }

            return choices;
        }
    }
}
