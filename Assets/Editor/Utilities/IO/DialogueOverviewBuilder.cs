using System;
using System.Collections.Generic;
using System.Text;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Builds the human-readable outline stored in <see cref="DialogueGraphAsset.Overview"/>:
    /// one line per node, choices indented below their node.
    /// <code>
    /// Text_a3f9c2 "Welcome, traveller" -> Choice_1   [OnStart: Event_door]
    /// Choice_1
    ///   1. "Buy sword" (if Cond_gold) -> Text_b21
    ///   2. "Leave" -> Text_end
    ///   fallback -> Text_end
    /// </code>
    /// </summary>
    public static class DialogueOverviewBuilder
    {
        private const int MAX_TEXT_LENGTH = 60;
        private const string END_MARK = "(end)";

        public static string Build(DialogueGraphAsset asset)
        {
            if (asset == null)
                return string.Empty;

            var builder = new StringBuilder();

            foreach (DialogueNodeEntry node in asset.Nodes)
            {
                AppendNode(builder, node, node.Id == asset.Start);
            }

            if (asset.Events.Count > 0)
                builder.AppendLine().Append("Events: ").Append(JoinIds(asset.Events, e => e != null && e.UndoOnRewind ? e.Id + " (undo on rewind)" : e?.Id));

            if (asset.Conditions.Count > 0)
                builder.AppendLine().Append("Conditions: ").Append(JoinIds(asset.Conditions, c => c?.Id));

            return builder.ToString().TrimEnd();
        }

        private static void AppendNode(StringBuilder builder, DialogueNodeEntry node, bool isStart)
        {
            builder.Append(node.Id);

            if (node.Type == "Choice")
            {
                // Choice nodes list their choices below; the header only carries the events.
            }
            else if (node.Type != "Text")
            {
                builder.Append(" (").Append(node.Type).Append(')');
            }

            if (!string.IsNullOrEmpty(node.Speaker))
                builder.Append(" [").Append(node.Speaker).Append(']');

            if (!string.IsNullOrEmpty(node.Text) && node.Type != "Choice")
                builder.Append(" \"").Append(Shorten(node.Text)).Append('"');

            if (node.Type == "Text")
            {
                builder.Append(" -> ").Append(Target(node.Next));
            }
            else if (node.Type != "Choice")
            {
                AppendLinks(builder, node);
            }

            AppendEvents(builder, node);

            if (isStart)
                builder.Append("   [start]");

            builder.AppendLine();

            if (node.Type != "Choice")
                return;

            for (int i = 0; i < node.Choices.Count; i++)
            {
                DialogueChoiceEntry choice = node.Choices[i];

                builder.Append("  ").Append(i + 1).Append(". \"").Append(Shorten(choice.Text)).Append('"');

                if (!string.IsNullOrEmpty(choice.Condition))
                    builder.Append(" (if ").Append(choice.Condition).Append(')');

                builder.Append(" -> ").AppendLine(Target(choice.Next));
            }

            builder.Append("  fallback -> ").AppendLine(Target(node.Fallback));
        }

        private static void AppendLinks(StringBuilder builder, DialogueNodeEntry node)
        {
            if (node.Links.Count == 0)
            {
                builder.Append(" -> ").Append(END_MARK);
                return;
            }

            builder.Append(" -> ");

            for (int i = 0; i < node.Links.Count; i++)
            {
                if (i > 0)
                    builder.Append(", ");

                builder.Append(node.Links[i].Target).Append(" (").Append(node.Links[i].Port).Append(')');
            }
        }

        private static void AppendEvents(StringBuilder builder, DialogueNodeEntry node)
        {
            if (node.OnStart.Count == 0 && node.OnEnd.Count == 0)
                return;

            builder.Append("   [");

            if (node.OnStart.Count > 0)
                builder.Append("OnStart: ").Append(string.Join(", ", node.OnStart));

            if (node.OnStart.Count > 0 && node.OnEnd.Count > 0)
                builder.Append("; ");

            if (node.OnEnd.Count > 0)
                builder.Append("OnEnd: ").Append(string.Join(", ", node.OnEnd));

            builder.Append(']');
        }

        private static string Target(string id) => string.IsNullOrEmpty(id) ? END_MARK : id;

        private static string Shorten(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            string flat = text.Replace("\r", string.Empty).Replace("\n", " ").Trim();
            return flat.Length <= MAX_TEXT_LENGTH ? flat : flat.Substring(0, MAX_TEXT_LENGTH - 1) + "…";
        }

        private static string JoinIds<T>(IEnumerable<T> items, Func<T, string> getId)
        {
            var ids = new List<string>();

            foreach (T item in items)
            {
                string id = getId(item);
                if (!string.IsNullOrEmpty(id))
                    ids.Add(id);
            }

            return string.Join(", ", ids);
        }
    }
}
