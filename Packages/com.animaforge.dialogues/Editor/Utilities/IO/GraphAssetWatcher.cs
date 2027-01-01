using System;
using System.Collections.Generic;
using UnityEditor;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Tells open editor windows that files of the project changed. The events are raised while Unity is still
    /// importing, so listeners that write assets do it later.
    /// </summary>
    public class GraphAssetWatcher : AssetPostprocessor
    {
        /// <summary>Old and new path of everything that was moved or renamed.</summary>
        public static event Action<IReadOnlyList<(string from, string to)>> Moved;

        /// <summary>Paths that were created, changed, deleted or moved.</summary>
        public static event Action<IReadOnlyList<string>> Changed;

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (moved.Length > 0)
            {
                var moves = new (string, string)[moved.Length];

                for (int i = 0; i < moved.Length; i++)
                    moves[i] = (movedFrom[i], moved[i]);

                Moved?.Invoke(moves);
            }

            var changed = new List<string>(imported);
            changed.AddRange(deleted);
            changed.AddRange(moved);

            if (changed.Count > 0)
                Changed?.Invoke(changed);
        }
    }
}
