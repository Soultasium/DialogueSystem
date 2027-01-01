using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    public enum UnsavedChoice
    {
        Save,
        DontSave,
        Cancel
    }

    /// <summary>
    /// The questions asked while switching graphs.
    /// </summary>
    public interface IGraphOpenDialogs
    {
        UnsavedChoice AskAboutUnsavedChanges(string graphName);
    }

    public class EditorGraphOpenDialogs : IGraphOpenDialogs
    {
        public UnsavedChoice AskAboutUnsavedChanges(string graphName)
        {
            int option = EditorUtility.DisplayDialogComplex(
                "Unsaved Changes",
                $"The graph '{graphName}' has unsaved changes. What would you like to do?",
                "Save", "Cancel", "Don't Save");

            return option == 0 ? UnsavedChoice.Save : option == 2 ? UnsavedChoice.DontSave : UnsavedChoice.Cancel;
        }
    }

    /// <summary>
    /// Decides whether the editor may leave the graph it shows, and opens graphs dropped onto it.
    /// </summary>
    public class GraphOpener
    {
        private readonly DSEditorConfig _config;
        private readonly GraphSession _session;
        private readonly IGraphOpenDialogs _dialogs;
        private readonly Func<bool> _save;

        /// <param name="save">Saves the current graph; false when it failed or was cancelled.</param>
        public GraphOpener(DSEditorConfig config, GraphSession session, IGraphOpenDialogs dialogs, Func<bool> save)
        {
            _config = config;
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
            _save = save ?? throw new ArgumentNullException(nameof(save));
        }

        /// <summary>
        /// The graphs among dragged objects. Auto-save copies are not offered.
        /// </summary>
        public List<DSDialogueGraphData> FindGraphs(IEnumerable<Object> dragged) =>
            dragged == null
                ? new List<DSDialogueGraphData>()
                : dragged.OfType<DSDialogueGraphData>()
                    .Where(graph =>
                    {
                        string path = AssetDatabase.GetAssetPath(graph);
                        return !string.IsNullOrEmpty(path) && !IsInside(path, _config.TempPath);
                    })
                    .ToList();

        /// <summary>
        /// True when the current graph may be replaced: it has no unsaved changes, they were saved, or the user
        /// gave them up.
        /// </summary>
        public bool TryLeaveCurrent()
        {
            if (!_session.IsDirty)
                return true;

            switch (_dialogs.AskAboutUnsavedChanges(_session.CurrentGraphName))
            {
                case UnsavedChoice.Save:
                    return _save();
                case UnsavedChoice.DontSave:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Open a graph asset where it is. Returns false when nothing was opened.
        /// </summary>
        public bool Open(DSDialogueGraphData graph)
        {
            string path = AssetDatabase.GetAssetPath(graph);

            if (string.IsNullOrEmpty(path) || IsOpen(path))
                return false;

            return TryLeaveCurrent() && _session.LoadGraph(path);
        }

        private bool IsOpen(string path) => !_session.IsNewGraph && _session.CurrentGraphPath == path;

        private static bool IsInside(string path, string folder) =>
            path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);
    }
}
