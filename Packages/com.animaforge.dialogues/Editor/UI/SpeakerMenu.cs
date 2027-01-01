using System;
using System.IO;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Runtime;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.UI
{
    /// <summary>
    /// The drop-down of a node's Speaker field.
    /// </summary>
    public static class SpeakerMenu
    {
        private const string DATABASE_PATH = "Assets/DialogueSystem/SpeakerDatabase.asset";

        public static void Show(Action<string> onPicked)
        {
            DSEditorConfig config = DSEditorConfigProvider.GetConfig();
            SpeakerDatabase database = config.SpeakerDatabase;

            if (database == null)
            {
                // The config lost its reference, but the database may still be somewhere in the project.
                database = FindExistingDatabase();

                if (database != null)
                {
                    Debug.Log($"Speaker Database found at '{AssetDatabase.GetAssetPath(database)}' and set in the editor config.",
                        database);
                    Assign(config, database);
                }
            }

            var menu = new GenericMenu();

            if (database == null)
            {
                menu.AddItem(new GUIContent("Create Speaker Database"), false, () => CreateDatabase(config));
                menu.ShowAsContext();
                return;
            }

            bool hasSpeakers = false;

            foreach (SpeakerDefinition speaker in database.Speakers)
            {
                string id = speaker?.Id?.Trim();
                if (string.IsNullOrEmpty(id))
                    continue;

                // A plain slash would open a submenu.
                menu.AddItem(new GUIContent(id.Replace('/', '\u2215')), false, () => onPicked(id));
                hasSpeakers = true;
            }

            if (!hasSpeakers)
                menu.AddDisabledItem(new GUIContent("No speakers yet"));

            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Edit Speakers..."), false, () => Select(database));
            menu.ShowAsContext();
        }

        /// <summary>
        /// The database at the default path, or else any database in the project (moved or renamed), or null.
        /// </summary>
        public static SpeakerDatabase FindExistingDatabase(string defaultPath = DATABASE_PATH)
        {
            SpeakerDatabase database = AssetDatabase.LoadAssetAtPath<SpeakerDatabase>(defaultPath);

            if (database != null)
                return database;

            string[] paths = AssetDatabase.FindAssets($"t:{nameof(SpeakerDatabase)}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            if (paths.Length > 1)
            {
                Debug.LogWarning($"Several Speaker Databases found, using '{paths[0]}'. " +
                                 "Set the one you want in the Dialogue System editor config.");
            }

            return paths.Length > 0 ? AssetDatabase.LoadAssetAtPath<SpeakerDatabase>(paths[0]) : null;
        }

        private static void CreateDatabase(DSEditorConfig config)
        {
            string folder = Path.GetDirectoryName(DATABASE_PATH).Replace('\\', '/');

            if (!AssetDatabase.IsValidFolder(folder))
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
            }

            var database = ScriptableObject.CreateInstance<SpeakerDatabase>();
            database.Speakers.Add(new SpeakerDefinition
            {
                Id = "Player",
                Side = SpeakerSide.Right,
                IsPlayer = true
            });

            // Never overwrite another asset that happens to use the name.
            AssetDatabase.CreateAsset(database, AssetDatabase.GenerateUniqueAssetPath(DATABASE_PATH));

            Assign(config, database);
            Select(database);
        }

        private static void Assign(DSEditorConfig config, SpeakerDatabase database)
        {
            config.SpeakerDatabase = database;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            SpeakerDatabase.NotifyEdited();
        }

        private static void Select(UnityEngine.Object asset)
        {
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
