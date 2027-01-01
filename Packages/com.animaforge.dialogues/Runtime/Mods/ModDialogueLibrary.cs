using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// The mod dialogues in use, by name. What is added later replaces what was added earlier, so add them in
    /// load order. A broken file is reported and left out.
    /// </summary>
    public class ModDialogueLibrary : IDisposable
    {
        public const string DEFAULT_FOLDER = "Mods/Dialogues";

        private const long MAX_FILE_BYTES = 1024 * 1024;

        private readonly Dictionary<string, ModDialogue> _dialogues =
            new Dictionary<string, ModDialogue>(StringComparer.OrdinalIgnoreCase);

        private readonly SpeakerDatabase _speakers;

        public IReadOnlyCollection<string> Names => _dialogues.Keys;

        /// <param name="speakers">The game's speakers, to report when a mod changes one.</param>
        public ModDialogueLibrary(SpeakerDatabase speakers = null)
        {
            _speakers = speakers;
        }

        /// <summary>
        /// Add every mod file of a folder and its sub-folders, ordered by path. A missing folder is fine.
        /// </summary>
        public void LoadFolder(string folder)
        {
            string[] paths;

            try
            {
                if (!Directory.Exists(folder))
                    return;

                paths = Directory.GetFiles(folder, "*" + ModFileFormat.EXTENSION, SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Dialogue mods] Cannot read '{folder}': {ex.Message}");
                return;
            }

            Array.Sort(paths, StringComparer.OrdinalIgnoreCase);

            foreach (string path in paths)
                LoadFile(path);
        }

        public bool LoadFile(string path)
        {
            string json;

            try
            {
                if (new FileInfo(path).Length > MAX_FILE_BYTES)
                {
                    Debug.LogWarning($"[Dialogue mods] Skipped '{path}': larger than 1 MB.");
                    return false;
                }

                json = File.ReadAllText(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Dialogue mods] Cannot read '{path}': {ex.Message}");
                return false;
            }

            return Add(json, path);
        }

        /// <summary>
        /// Add the content of a mod file. <paramref name="source"/> names it in messages.
        /// </summary>
        public bool Add(string json, string source)
        {
            var errors = new List<string>();
            ModDialogue dialogue = ModFileFormat.Read(json, source, errors);

            if (dialogue == null)
            {
                Debug.LogWarning($"[Dialogue mods] Skipped '{source}':{Environment.NewLine}" +
                                 string.Join(Environment.NewLine, errors));
                return false;
            }

            if (_dialogues.TryGetValue(dialogue.Name, out ModDialogue earlier))
            {
                Debug.LogWarning($"[Dialogue mods] '{source}' overrides '{earlier.Source}': both have the " +
                                 $"dialogue '{dialogue.Name}'.");
                Destroy(earlier);
            }

            _dialogues[dialogue.Name] = dialogue;
            ReportSpeakers(dialogue);

            return true;
        }

        public bool TryGet(string name, out ModDialogue dialogue) =>
            _dialogues.TryGetValue(name?.Trim() ?? string.Empty, out dialogue);

        public void Dispose()
        {
            foreach (ModDialogue dialogue in _dialogues.Values)
                Destroy(dialogue);

            _dialogues.Clear();
        }

        private void ReportSpeakers(ModDialogue dialogue)
        {
            if (_speakers == null)
                return;

            foreach (SpeakerOverride speaker in dialogue.Speakers)
            {
                if (_speakers.Find(speaker.Id) != null)
                    Debug.Log($"[Dialogue mods] '{dialogue.Source}' overrides the speaker '{speaker.Id}' in the " +
                              $"dialogue '{dialogue.Name}'.");
            }
        }

        private static void Destroy(ModDialogue dialogue)
        {
            if (Application.isPlaying)
                Object.Destroy(dialogue.Graph);
            else
                Object.DestroyImmediate(dialogue.Graph);
        }
    }
}
