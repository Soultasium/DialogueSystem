using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Reads and writes mod dialogue files, see MODDING.md. A file becomes the same graph data the editor saves.
    /// Files come from players, so everything is checked before it is used.
    /// </summary>
    public static class ModFileFormat
    {
        public const int VERSION = 1;
        public const string EXTENSION = ".dialogue.json";

        public const int MAX_NODES = 2000;
        public const int MAX_CONNECTIONS = 10000;
        public const int MAX_CHOICES = 50;
        public const int MAX_TEXT_LENGTH = 10000;

        private const string CHOICE_PREFIX = "choice:";
        private const string CONDITION_PREFIX = "condition:";

        /// <summary>
        /// Returns null when the text is not a usable mod dialogue; <paramref name="errors"/> then says why.
        /// </summary>
        public static ModDialogue Read(string json, string source, List<string> errors)
        {
            ModFile file;

            try
            {
                file = JsonUtility.FromJson<ModFile>(json);
            }
            catch (Exception ex)
            {
                errors.Add($"Not valid JSON: {ex.Message}");
                return null;
            }

            if (file == null)
            {
                errors.Add("The file is empty.");
                return null;
            }

            int errorsBefore = errors.Count;
            Check(file, errors);
            List<SpeakerOverride> speakers = ReadSpeakers(file, errors);

            return errors.Count > errorsBefore
                ? null
                : new ModDialogue(file.name.Trim(), source, BuildGraph(file), speakers);
        }

        public static string Write(DSDialogueGraphData graph)
        {
            var file = new ModFile { formatVersion = VERSION, name = graph.GraphName };
            Dictionary<string, NodeData> nodes = graph.Nodes.ToDictionary(n => n.Id);

            foreach (NodeData node in graph.Nodes)
            {
                file.nodes.Add(new ModFileNode
                {
                    id = node.Id,
                    type = node.TypeId,
                    speaker = node.Speaker,
                    text = node.Text,
                    choices = node.TypeId == NodeTypeIds.CHOICE && node.Choices != null
                        ? node.Choices.Select(c => new ModFileChoice { id = c.Id, text = c.Text }).ToList()
                        : new List<ModFileChoice>(),
                    undoOnRewind = node.IsUndoneOnRewind,
                    group = graph.Groups.FirstOrDefault(g => g.Id == node.GroupId)?.Title,
                    x = node.Position.x,
                    y = node.Position.y
                });
            }

            foreach (DSConnectionData connection in graph.Connections)
            {
                string from = connection.SourceNodeId;
                string port = connection.SourcePortId;
                string to = connection.TargetNodeId;

                // Events and conditions are saved from either end; in a file they start at the node that has them.
                if (connection.Kind != PortKind.Flow && nodes.TryGetValue(from, out NodeData source) &&
                    IsAttachment(source.TypeId))
                {
                    from = connection.TargetNodeId;
                    port = connection.TargetPortId;
                    to = connection.SourceNodeId;
                }

                file.connections.Add(new ModFileConnection { from = from, port = ToFilePort(port), to = to });
            }

            return JsonUtility.ToJson(file, true);
        }

        private static bool IsAttachment(string type) =>
            type == NodeTypeIds.EVENT || type == NodeTypeIds.CONDITION;

        // "choice:<id>:exit" is written "choice:<id>", "choice:<id>:condition" is written "condition:<id>".
        private static string ToFilePort(string portId)
        {
            if (!portId.StartsWith(CHOICE_PREFIX, StringComparison.Ordinal))
                return portId;

            string choiceId = portId.Substring(CHOICE_PREFIX.Length, portId.LastIndexOf(':') - CHOICE_PREFIX.Length);

            return portId == PortIds.ChoiceCondition(choiceId)
                ? CONDITION_PREFIX + choiceId
                : CHOICE_PREFIX + choiceId;
        }

        private static string PortOf(ModFileConnection connection) =>
            string.IsNullOrEmpty(connection.port) ? PortIds.EXIT : connection.port;

        private static PortKind KindOf(string port)
        {
            if (port == PortIds.ON_START || port == PortIds.ON_END)
                return PortKind.Event;

            return port.StartsWith(CONDITION_PREFIX, StringComparison.Ordinal) ? PortKind.Condition : PortKind.Flow;
        }

        private static void Check(ModFile file, List<string> errors)
        {
            if (file.formatVersion != VERSION)
                errors.Add($"\"formatVersion\" must be {VERSION}.");

            if (string.IsNullOrWhiteSpace(file.name))
                errors.Add("\"name\" is missing.");

            if (file.nodes == null || file.nodes.Count == 0)
            {
                errors.Add("There are no nodes.");
                return;
            }

            if (file.nodes.Count > MAX_NODES || file.connections?.Count > MAX_CONNECTIONS)
            {
                errors.Add($"Too large: at most {MAX_NODES} nodes and {MAX_CONNECTIONS} connections.");
                return;
            }

            var nodes = new Dictionary<string, ModFileNode>();

            foreach (ModFileNode node in file.nodes)
            {
                if (string.IsNullOrWhiteSpace(node.id))
                    errors.Add("A node has no \"id\".");
                else if (nodes.ContainsKey(node.id))
                    errors.Add($"Two nodes have the id '{node.id}'.");
                else
                    nodes.Add(node.id, node);

                CheckNode(node, errors);
            }

            if (nodes.Values.All(n => IsAttachment(n.type) || n.type == NodeTypeIds.BRIDGE))
                errors.Add("No node can be played.");

            foreach (ModFileConnection connection in file.connections ?? new List<ModFileConnection>())
                CheckConnection(connection, nodes, errors);
        }

        private static void CheckNode(ModFileNode node, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(node.type))
                errors.Add($"Node '{node.id}' has no \"type\".");

            if (node.text?.Length > MAX_TEXT_LENGTH)
                errors.Add($"The text of node '{node.id}' is longer than {MAX_TEXT_LENGTH}.");

            if (node.type != NodeTypeIds.CHOICE)
                return;

            // A choice without options goes straight on, which could loop forever.
            if (node.choices == null || node.choices.Count == 0 || node.choices.Count > MAX_CHOICES)
            {
                errors.Add($"Choice node '{node.id}' needs 1 to {MAX_CHOICES} choices.");
                return;
            }

            var ids = new HashSet<string>();

            for (int i = 0; i < node.choices.Count; i++)
            {
                ModFileChoice choice = node.choices[i];

                // Ids are only needed to connect a choice; its number will do.
                if (string.IsNullOrEmpty(choice.id))
                    choice.id = (i + 1).ToString();

                if (!ids.Add(choice.id))
                    errors.Add($"Two choices of node '{node.id}' have the id '{choice.id}'.");

                if (choice.text?.Length > MAX_TEXT_LENGTH)
                    errors.Add($"A choice of node '{node.id}' is longer than {MAX_TEXT_LENGTH}.");
            }
        }

        private static void CheckConnection(ModFileConnection connection, Dictionary<string, ModFileNode> nodes,
            List<string> errors)
        {
            string port = PortOf(connection);
            string label = $"Connection '{connection.from}' ({port}) to '{connection.to}'";

            if (!nodes.TryGetValue(connection.from ?? string.Empty, out ModFileNode from) ||
                !nodes.TryGetValue(connection.to ?? string.Empty, out ModFileNode to))
            {
                errors.Add($"{label}: there is no such node.");
                return;
            }

            if (port.StartsWith(CHOICE_PREFIX, StringComparison.Ordinal) ||
                port.StartsWith(CONDITION_PREFIX, StringComparison.Ordinal))
            {
                string choiceId = port.Substring(port.IndexOf(':') + 1);

                if (from.type != NodeTypeIds.CHOICE || from.choices?.Any(c => c.id == choiceId) != true)
                    errors.Add($"{label}: the node has no choice '{choiceId}'.");
            }

            // Bridges pass any kind on.
            if (to.type == NodeTypeIds.BRIDGE)
                return;

            PortKind kind = KindOf(port);

            bool fits = kind == PortKind.Event ? to.type == NodeTypeIds.EVENT
                : kind == PortKind.Condition ? to.type == NodeTypeIds.CONDITION
                : !IsAttachment(to.type) || from.type == NodeTypeIds.BRIDGE;

            if (!fits)
                errors.Add($"{label}: the port cannot connect to a {to.type} node.");
        }

        private static List<SpeakerOverride> ReadSpeakers(ModFile file, List<string> errors)
        {
            var speakers = new List<SpeakerOverride>();

            foreach (ModFileSpeaker entry in file.speakers ?? new List<ModFileSpeaker>())
            {
                if (string.IsNullOrWhiteSpace(entry.id))
                {
                    errors.Add("A speaker has no \"id\".");
                    continue;
                }

                var speaker = new SpeakerOverride
                {
                    Id = entry.id.Trim(),
                    DisplayName = string.IsNullOrWhiteSpace(entry.name) ? null : entry.name,
                    IsPlayer = entry.isPlayer
                };

                if (!string.IsNullOrEmpty(entry.color))
                {
                    if (ColorUtility.TryParseHtmlString(entry.color, out Color color))
                        speaker.Color = color;
                    else
                        errors.Add($"Speaker '{entry.id}': '{entry.color}' is not a colour such as #4FC3F7.");
                }

                if (!string.IsNullOrEmpty(entry.side))
                {
                    if (string.Equals(entry.side, nameof(SpeakerSide.Left), StringComparison.OrdinalIgnoreCase))
                        speaker.Side = SpeakerSide.Left;
                    else if (string.Equals(entry.side, nameof(SpeakerSide.Right), StringComparison.OrdinalIgnoreCase))
                        speaker.Side = SpeakerSide.Right;
                    else
                        errors.Add($"Speaker '{entry.id}': \"side\" must be Left or Right.");
                }

                speakers.Add(speaker);
            }

            return speakers;
        }

        private static DSDialogueGraphData BuildGraph(ModFile file)
        {
            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize(file.name.Trim());
            graph.name = graph.GraphName;

            var groups = new Dictionary<string, DSGroupData>();

            foreach (ModFileNode entry in file.nodes)
            {
                var node = new NodeData(entry.id, entry.type, new Vector2(entry.x, entry.y));
                node.SetText(entry.text ?? string.Empty);
                node.SetSpeaker(entry.speaker ?? string.Empty);
                node.SetUndoOnRewind(entry.undoOnRewind);

                if (entry.choices != null)
                {
                    foreach (ModFileChoice choice in entry.choices)
                    {
                        var data = new ChoiceData(choice.text ?? string.Empty);
                        data.SetId(choice.id);
                        node.AddChoice(data);
                    }
                }

                if (!string.IsNullOrEmpty(entry.group))
                {
                    if (!groups.TryGetValue(entry.group, out DSGroupData group))
                    {
                        group = new DSGroupData(entry.group, node.Position);
                        groups.Add(entry.group, group);
                        graph.AddGroup(group);
                    }

                    group.AddNodeId(node.Id);
                    node.SetGroupId(group.Id);
                }

                graph.AddNode(node);
            }

            foreach (ModFileConnection connection in file.connections ?? new List<ModFileConnection>())
            {
                string port = PortOf(connection);
                PortKind kind = KindOf(port);
                string portId = port;

                if (port.StartsWith(CHOICE_PREFIX, StringComparison.Ordinal))
                    portId = PortIds.ChoiceExit(port.Substring(CHOICE_PREFIX.Length));
                else if (kind == PortKind.Condition)
                    portId = PortIds.ChoiceCondition(port.Substring(CONDITION_PREFIX.Length));

                graph.AddConnection(new DSConnectionData(connection.from, portId, connection.to,
                    kind == PortKind.Flow ? PortIds.ENTER : PortIds.ATTACH, kind));
            }

            return graph;
        }
    }
}
