using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// Knows every node type tagged with <see cref="DialogueNodeAttribute"/> and creates nodes from their type id.
    /// Discovery uses <see cref="TypeCache"/>, which is refreshed on every script recompile.
    /// </summary>
    public static class NodeRegistry
    {
        public sealed class Entry
        {
            public string TypeId { get; }
            public string MenuPath { get; }
            public Type NodeType { get; }
            public bool Hidden { get; }

            public Entry(string typeId, string menuPath, Type nodeType, bool hidden = false)
            {
                TypeId = typeId;
                MenuPath = menuPath;
                NodeType = nodeType;
                Hidden = hidden;
            }
        }

        private static Dictionary<string, Entry> _entries;

        /// <summary>
        /// All discovered node types, ordered by menu path.
        /// </summary>
        public static IReadOnlyList<Entry> Entries
        {
            get
            {
                EnsureLoaded();
                return _entries.Values.OrderBy(entry => entry.MenuPath, StringComparer.OrdinalIgnoreCase).ToList();
            }
        }

        public static bool TryGetEntry(string typeId, out Entry entry)
        {
            EnsureLoaded();
            entry = null;
            return typeId != null && _entries.TryGetValue(typeId, out entry);
        }

        /// <summary>
        /// Creates a new, uninitialized node of the given type id. Returns null for an unknown id.
        /// </summary>
        public static NodeBase Create(string typeId)
        {
            if (!TryGetEntry(typeId, out Entry entry))
                return null;

            return (NodeBase)Activator.CreateInstance(entry.NodeType, true);
        }

        /// <summary>
        /// Type id declared by the <see cref="DialogueNodeAttribute"/> on <paramref name="nodeType"/>,
        /// or the class name if the class is not tagged.
        /// </summary>
        public static string GetTypeId(Type nodeType)
        {
            DialogueNodeAttribute attribute = (DialogueNodeAttribute)Attribute.GetCustomAttribute(
                nodeType, typeof(DialogueNodeAttribute), false);

            return attribute != null && !string.IsNullOrWhiteSpace(attribute.TypeId)
                ? attribute.TypeId
                : nodeType.Name;
        }

        /// <summary>
        /// Forgets the cache so the next call scans again.
        /// </summary>
        public static void Refresh() => _entries = null;

        private static void EnsureLoaded()
        {
            if (_entries != null)
                return;

            _entries = new Dictionary<string, Entry>();

            foreach (Type type in TypeCache.GetTypesWithAttribute<DialogueNodeAttribute>())
            {
                if (!IsValidNodeType(type))
                    continue;

                DialogueNodeAttribute attribute = (DialogueNodeAttribute)Attribute.GetCustomAttribute(
                    type, typeof(DialogueNodeAttribute), false);

                if (attribute == null || string.IsNullOrWhiteSpace(attribute.TypeId))
                {
                    Debug.LogError($"[DialogueGraph] {type.FullName} has a [DialogueNode] attribute without a type id.");
                    continue;
                }

                if (_entries.TryGetValue(attribute.TypeId, out Entry existing))
                {
                    Debug.LogError(
                        $"[DialogueGraph] Node type id '{attribute.TypeId}' is used by both {existing.NodeType.FullName} " +
                        $"and {type.FullName}. {type.FullName} is ignored.");
                    continue;
                }

                string menuPath = string.IsNullOrWhiteSpace(attribute.MenuPath) ? attribute.TypeId : attribute.MenuPath;
                _entries.Add(attribute.TypeId, new Entry(attribute.TypeId, menuPath, type, attribute.Hidden));
            }
        }

        private static bool IsValidNodeType(Type type)
        {
            if (type.IsAbstract || !typeof(NodeBase).IsAssignableFrom(type))
            {
                Debug.LogError($"[DialogueGraph] {type.FullName} has [DialogueNode] but is not a concrete NodeBase subclass.");
                return false;
            }

            if (type.GetConstructor(
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null) == null)
            {
                Debug.LogError($"[DialogueGraph] {type.FullName} needs a parameterless constructor to be used as a dialogue node.");
                return false;
            }

            return true;
        }
    }
}
