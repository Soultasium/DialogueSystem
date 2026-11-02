using System;
using System.Collections.Generic;
using System.IO;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Exports dialogue graph data to JSON format for runtime use
    /// </summary>
    public static class DSGraphExporter
    {
        /// <summary>
        /// Export a graph to JSON file
        /// </summary>
        public static bool ExportToJson(DSDialogueGraphData graphData, string outputPath)
        {
            if (graphData == null || string.IsNullOrEmpty(outputPath))
                return false;

            var runtimeData = ConvertToRuntime(graphData);
            string json = JsonUtility.ToJson(runtimeData, true);

            try
            {
                // Ensure directory exists
                string directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(outputPath, json);
                
                // Refresh asset database if within Assets folder
                if (outputPath.StartsWith("Assets/"))
                {
                    AssetDatabase.Refresh();
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to export graph to JSON: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Export graph to the configured runtime path
        /// </summary>
        public static bool ExportToRuntimePath(DSDialogueGraphData graphData, DSEditorConfig config)
        {
            if (graphData == null || config == null)
                return false;

            string outputPath = $"{config.RuntimeDialoguesPath}/{graphData.GraphName}.json";
            return ExportToJson(graphData, outputPath);
        }

        /// <summary>
        /// Convert editor graph data to runtime format
        /// </summary>
        public static DialogueGraphRuntime ConvertToRuntime(DSDialogueGraphData graphData)
        {
            var runtime = new DialogueGraphRuntime
            {
                GraphId = graphData.GraphId,
                GraphName = graphData.GraphName,
                Version = graphData.Version
            };

            // Build flow connection lookup: sourceNodeId:sourcePortId -> targetNodeId
            // Temporary: the readable asset export replaces this JSON path.
            var connectionLookup = new Dictionary<string, string>();
            foreach (var connection in graphData.Connections)
            {
                if (connection.Kind != PortKind.Flow)
                    continue;

                string key = $"{connection.SourceNodeId}:{connection.SourcePortId}";
                connectionLookup[key] = connection.TargetNodeId;
            }

            // Convert groups
            foreach (var group in graphData.Groups)
            {
                var runtimeGroup = new DialogueGroupRuntime
                {
                    Id = group.Id,
                    Title = group.Title,
                    NodeIds = new List<string>(group.NodeIds)
                };
                runtime.Groups.Add(runtimeGroup);
            }

            // Convert nodes
            foreach (var node in graphData.Nodes)
            {
                var runtimeNode = new DialogueNodeRuntime
                {
                    Id = node.Id,
                    Name = node.Id,
                    Text = node.Text,
                    DialogueType = 0,
                    GroupId = node.GroupId
                };

                if (node.Choices.Count == 0)
                {
                    // A text node has one Exit port, exported as a single choice without text.
                    connectionLookup.TryGetValue($"{node.Id}:{PortIds.EXIT}", out string nextNodeId);

                    runtimeNode.Choices.Add(new DialogueChoiceRuntime
                    {
                        Id = $"{node.Id}:{PortIds.EXIT}",
                        Text = string.Empty,
                        NextNodeId = nextNodeId
                    });
                }

                foreach (var choice in node.Choices)
                {
                    connectionLookup.TryGetValue($"{node.Id}:{PortIds.ChoiceExit(choice.Id)}", out string nextNodeId);

                    runtimeNode.Choices.Add(new DialogueChoiceRuntime
                    {
                        Id = choice.Id,
                        Text = choice.Text,
                        NextNodeId = nextNodeId
                    });
                }

                runtime.Nodes.Add(runtimeNode);
            }

            return runtime;
        }


        /// <summary>
        /// Get JSON string without writing to file
        /// </summary>
        public static string ToJsonString(DSDialogueGraphData graphData, bool prettyPrint = true)
        {
            var runtimeData = ConvertToRuntime(graphData);
            return JsonUtility.ToJson(runtimeData, prettyPrint);
        }
    }
}
