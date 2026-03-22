using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Save;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Converts between old DSGraphSaveDataSO format and new DSDialogueGraphData format.
    /// Used for migration and backward compatibility.
    /// </summary>
    public static class DSGraphDataConverter
    {
        /// <summary>
        /// Convert old format to new format
        /// </summary>
        public static DSDialogueGraphData ConvertFromLegacy(DSGraphSaveDataSO legacyData)
        {
            if (legacyData == null)
                return null;

            var newData = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            newData.Initialize(legacyData.FileName);

            // Convert groups
            var groupIdMap = new Dictionary<string, string>(); // old ID -> new ID (same in this case)
            
            if (legacyData.Groups != null)
            {
                foreach (var legacyGroup in legacyData.Groups)
                {
                    var newGroup = new DSGroupData(legacyGroup.Name, legacyGroup.Position);
                    newGroup.SetId(legacyGroup.ID);
                    newData.AddGroup(newGroup);
                    groupIdMap[legacyGroup.ID] = legacyGroup.ID;
                }
            }

            // Convert nodes
            if (legacyData.Nodes != null)
            {
                foreach (var legacyNode in legacyData.Nodes)
                {
                    var newNode = new DSNodeData(legacyNode.Name, legacyNode.DialogueType, legacyNode.Position);
                    newNode.SetId(legacyNode.ID);
                    newNode.SetText(legacyNode.Text);
                    
                    if (!string.IsNullOrEmpty(legacyNode.GroupID))
                    {
                        newNode.SetGroupId(legacyNode.GroupID);
                        
                        // Also add node to group's node list
                        var group = newData.GetGroup(legacyNode.GroupID);
                        group?.AddNodeId(legacyNode.ID);
                    }

                    // Convert choices
                    if (legacyNode.Choices != null)
                    {
                        for (int i = 0; i < legacyNode.Choices.Count; i++)
                        {
                            var legacyChoice = legacyNode.Choices[i];
                            var newChoice = new DSChoiceData(legacyChoice.Text, i);
                            newNode.AddChoice(newChoice);

                            // Create connection if choice has a target
                            if (!string.IsNullOrEmpty(legacyChoice.NodeID))
                            {
                                var connection = new DSConnectionData(
                                    legacyNode.ID,
                                    i,
                                    legacyChoice.NodeID,
                                    0); // Input port is always 0
                                newData.AddConnection(connection);
                            }
                        }
                    }

                    newData.AddNode(newNode);
                }
            }

            return newData;
        }

        /// <summary>
        /// Convert new format back to old format (for backward compatibility)
        /// </summary>
        public static DSGraphSaveDataSO ConvertToLegacy(DSDialogueGraphData newData)
        {
            if (newData == null)
                return null;

            var legacyData = ScriptableObject.CreateInstance<DSGraphSaveDataSO>();
            legacyData.Initialize(newData.GraphName);

            // Build connection lookup: sourceNodeId:portIndex -> targetNodeId
            var connectionLookup = new Dictionary<string, string>();
            foreach (var connection in newData.Connections)
            {
                string key = $"{connection.SourceNodeId}:{connection.SourcePortIndex}";
                connectionLookup[key] = connection.TargetNodeId;
            }

            // Convert groups
            legacyData.Groups = new List<DSGroupSaveData>();
            foreach (var group in newData.Groups)
            {
                var legacyGroup = new DSGroupSaveData
                {
                    ID = group.Id,
                    Name = group.Title,
                    Position = group.Position
                };
                legacyData.Groups.Add(legacyGroup);
            }

            // Convert nodes
            legacyData.Nodes = new List<DSNodeSaveData>();
            foreach (var node in newData.Nodes)
            {
                var legacyNode = new DSNodeSaveData
                {
                    ID = node.Id,
                    Name = node.Name,
                    Text = node.Text,
                    GroupID = node.GroupId,
                    DialogueType = node.DialogueType,
                    Position = node.Position,
                    Choices = new List<DSChoiceSaveData>()
                };

                // Convert choices with connections
                for (int i = 0; i < node.Choices.Count; i++)
                {
                    var choice = node.Choices[i];
                    string connectionKey = $"{node.Id}:{i}";
                    
                    var legacyChoice = new DSChoiceSaveData
                    {
                        Text = choice.Text,
                        NodeID = connectionLookup.ContainsKey(connectionKey) 
                            ? connectionLookup[connectionKey] 
                            : null
                    };
                    legacyNode.Choices.Add(legacyChoice);
                }

                legacyData.Nodes.Add(legacyNode);
            }

            return legacyData;
        }

        /// <summary>
        /// Check if a graph file is in legacy format
        /// </summary>
        public static bool IsLegacyFormat(string assetPath)
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
            return asset is DSGraphSaveDataSO;
        }

        /// <summary>
        /// Check if a graph file is in new format
        /// </summary>
        public static bool IsNewFormat(string assetPath)
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
            return asset is DSDialogueGraphData;
        }
    }
}
