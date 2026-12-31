using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Writes graphs as mod files, for modders to start from, and the speakers for tools such as a web editor.
    /// </summary>
    public static class ModFileExporter
    {
        private const string MENU = "Tools/Dialogue System/";
        private const string SPEAKERS_FILE = "speakers.json";

        [Serializable]
        private class SpeakerList
        {
            public List<Speaker> speakers = new List<Speaker>();
        }

        [Serializable]
        private class Speaker
        {
            public string id;
            public string name;
            public string color;
            public string side;
            public bool isPlayer;
        }

        /// <summary>Writes one file per graph and returns how many were written.</summary>
        public static int Export(IEnumerable<DSDialogueGraphData> graphs, string folder)
        {
            Directory.CreateDirectory(folder);
            var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (DSDialogueGraphData graph in graphs)
            {
                string fileName = string.Join("_",
                    (graph.GraphName ?? string.Empty).Split(Path.GetInvalidFileNameChars()));

                // Mods replace dialogues by name, so two graphs of one name cannot be told apart.
                if (string.IsNullOrWhiteSpace(fileName) || !written.Add(fileName))
                {
                    Debug.LogWarning($"Not exported, its graph name is empty or already used: '{graph.GraphName}'",
                        graph);
                    continue;
                }

                File.WriteAllText(Path.Combine(folder, fileName + ModFileFormat.EXTENSION),
                    ModFileFormat.Write(graph));
            }

            return written.Count;
        }

        public static void ExportSpeakers(SpeakerDatabase database, string folder)
        {
            var list = new SpeakerList
            {
                speakers = database.Speakers.Select(s => new Speaker
                {
                    id = s.Id,
                    name = string.IsNullOrEmpty(s.DisplayName) ? s.Id : s.DisplayName,
                    color = "#" + ColorUtility.ToHtmlStringRGB(s.Color.a > 0f ? s.Color : database.DefaultColor),
                    side = s.Side.ToString(),
                    isPlayer = s.IsPlayer
                }).ToList()
            };

            File.WriteAllText(Path.Combine(folder, SPEAKERS_FILE), JsonUtility.ToJson(list, true));
        }

        // The selected graphs, or all of them when none is selected.
        [MenuItem(MENU + "Export Mod Files...")]
        private static void ExportFromMenu()
        {
            List<DSDialogueGraphData> graphs = Selection.objects.OfType<DSDialogueGraphData>().ToList();

            if (graphs.Count == 0)
                graphs = Load<DSDialogueGraphData>().ToList();

            string folder = EditorUtility.SaveFolderPanel($"Export {graphs.Count} dialogue(s)", string.Empty,
                "DialogueMods");

            if (string.IsNullOrEmpty(folder))
                return;

            int count = Export(graphs, folder);
            var databases = Load<SpeakerDatabase>().ToList();

            // Every database, so no speaker is missing; the first entry of an id wins.
            if (databases.Count > 0)
            {
                var all = ScriptableObject.CreateInstance<SpeakerDatabase>();
                all.DefaultColor = databases[0].DefaultColor;
                all.Speakers = databases.SelectMany(d => d.Speakers)
                    .GroupBy(s => s.Id, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();
                ExportSpeakers(all, folder);
                UnityEngine.Object.DestroyImmediate(all);
            }

            Debug.Log($"Exported {count} mod file(s) to {folder}");
            EditorUtility.RevealInFinder(folder);
        }

        [MenuItem(MENU + "Open Mods Folder")]
        private static void OpenModsFolder()
        {
            string folder = Path.Combine(Application.persistentDataPath, ModDialogueLibrary.DEFAULT_FOLDER);
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        private static IEnumerable<T> Load<T>() where T : UnityEngine.Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
    }
}
