using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime.Data
{
    /// <summary>
    /// Runtime dialogue graph data structure.
    /// This is what gets exported from the editor and loaded at runtime.
    /// </summary>
    [Serializable]
    public class DialogueGraphRuntime
    {
        public string GraphId;
        public string GraphName;
        public int Version;
        public List<DialogueNodeRuntime> Nodes = new List<DialogueNodeRuntime>();
        public List<DialogueGroupRuntime> Groups = new List<DialogueGroupRuntime>();

        private Dictionary<string, DialogueNodeRuntime> _nodeMap;

        /// <summary>
        /// Build internal lookup structures after loading
        /// </summary>
        public void Initialize()
        {
            _nodeMap = new Dictionary<string, DialogueNodeRuntime>();
            foreach (var node in Nodes)
            {
                _nodeMap[node.Id] = node;
            }
        }

        /// <summary>
        /// Get a node by ID
        /// </summary>
        public DialogueNodeRuntime GetNode(string nodeId)
        {
            if (_nodeMap == null)
                Initialize();
            return _nodeMap.TryGetValue(nodeId, out var node) ? node : null;
        }

        /// <summary>
        /// Find the starting node (no incoming connections)
        /// </summary>
        public DialogueNodeRuntime GetStartingNode()
        {
            // Build set of nodes that have incoming connections
            var hasIncoming = new HashSet<string>();
            foreach (var node in Nodes)
            {
                foreach (var choice in node.Choices)
                {
                    if (!string.IsNullOrEmpty(choice.NextNodeId))
                    {
                        hasIncoming.Add(choice.NextNodeId);
                    }
                }
            }

            // Find first node without incoming connections
            foreach (var node in Nodes)
            {
                if (!hasIncoming.Contains(node.Id))
                {
                    return node;
                }
            }

            // Fallback to first node
            return Nodes.Count > 0 ? Nodes[0] : null;
        }

        /// <summary>
        /// Get all starting nodes (useful for dialogues with multiple entry points)
        /// </summary>
        public List<DialogueNodeRuntime> GetStartingNodes()
        {
            var hasIncoming = new HashSet<string>();
            foreach (var node in Nodes)
            {
                foreach (var choice in node.Choices)
                {
                    if (!string.IsNullOrEmpty(choice.NextNodeId))
                    {
                        hasIncoming.Add(choice.NextNodeId);
                    }
                }
            }

            var startingNodes = new List<DialogueNodeRuntime>();
            foreach (var node in Nodes)
            {
                if (!hasIncoming.Contains(node.Id))
                {
                    startingNodes.Add(node);
                }
            }

            return startingNodes;
        }
    }

    /// <summary>
    /// Runtime dialogue node data
    /// </summary>
    [Serializable]
    public class DialogueNodeRuntime
    {
        public string Id;
        public string Name;
        public string Text;
        public int DialogueType; // 0 = SingleChoice, 1 = MultipleChoice
        public string GroupId;
        
        public List<DialogueChoiceRuntime> Choices = new List<DialogueChoiceRuntime>();
        public List<DialogueEventRuntime> OnStartEvents = new List<DialogueEventRuntime>();
        public List<DialogueEventRuntime> OnEndEvents = new List<DialogueEventRuntime>();

        public bool IsSingleChoice => DialogueType == 0;
        public bool IsMultipleChoice => DialogueType == 1;

        /// <summary>
        /// Get the next node for single choice dialogues
        /// </summary>
        public string GetNextNodeId()
        {
            if (Choices.Count > 0)
            {
                return Choices[0].NextNodeId;
            }
            return null;
        }
    }

    /// <summary>
    /// Runtime dialogue choice data
    /// </summary>
    [Serializable]
    public class DialogueChoiceRuntime
    {
        public string Id;
        public string Text;
        public string NextNodeId;
    }

    /// <summary>
    /// Runtime dialogue event data
    /// </summary>
    [Serializable]
    public class DialogueEventRuntime
    {
        public string Id;
        public string Name;
        public int EventType;
        public bool IsEnabled = true;
        public int ExecutionOrder;
        public List<EventParameterRuntime> Parameters = new List<EventParameterRuntime>();

        private Dictionary<string, string> _parameterMap;

        public string GetParameter(string key, string defaultValue = "")
        {
            if (_parameterMap == null)
            {
                _parameterMap = new Dictionary<string, string>();
                foreach (var param in Parameters)
                {
                    _parameterMap[param.Key] = param.Value;
                }
            }
            return _parameterMap.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public float GetFloatParameter(string key, float defaultValue = 0f)
        {
            var str = GetParameter(key);
            if (float.TryParse(str, out var result))
                return result;
            return defaultValue;
        }

        public int GetIntParameter(string key, int defaultValue = 0)
        {
            var str = GetParameter(key);
            if (int.TryParse(str, out var result))
                return result;
            return defaultValue;
        }

        public bool GetBoolParameter(string key, bool defaultValue = false)
        {
            var str = GetParameter(key);
            if (bool.TryParse(str, out var result))
                return result;
            return defaultValue;
        }

        /// <summary>
        /// Convert to DialogueEvent for executor
        /// </summary>
        public DialogueEvent ToDialogueEvent()
        {
            var evt = new DialogueEvent
            {
                Id = Id,
                Name = Name,
                EventType = (DialogueEventType)EventType,
                IsEnabled = IsEnabled,
                ExecutionOrder = ExecutionOrder
            };

            foreach (var param in Parameters)
            {
                evt.Parameters[param.Key] = param.Value;
            }

            return evt;
        }
    }

    /// <summary>
    /// Runtime event parameter
    /// </summary>
    [Serializable]
    public class EventParameterRuntime
    {
        public string Key;
        public string Value;
    }

    /// <summary>
    /// Runtime dialogue group data
    /// </summary>
    [Serializable]
    public class DialogueGroupRuntime
    {
        public string Id;
        public string Title;
        public List<string> NodeIds = new List<string>();
    }
}
