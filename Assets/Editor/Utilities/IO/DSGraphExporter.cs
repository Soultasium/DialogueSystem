using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Editor.Utilities.IO
{
    /// <summary>
    /// Exports a saved dialogue graph as one readable <see cref="DialogueGraphAsset"/>.
    /// The graph is compiled by <see cref="DialogueGraphCompiler"/>.
    /// </summary>
    public static class DSGraphExporter
    {
        private const string ASSET_EXTENSION = ".asset";

        /// <summary>
        /// Exports the graph to <c>&lt;RuntimeDialoguesPath&gt;/&lt;GraphName&gt;.asset</c>. An existing asset is
        /// updated in place, so its GUID (and every reference to it) is kept. Returns null on failure.
        /// </summary>
        public static DialogueGraphAsset Export(DSDialogueGraphData graphData, DSEditorConfig config)
        {
            if (graphData == null || config == null)
                return null;

            string path = GetAssetPath(graphData, config);

            try
            {
                EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));

                DialogueGraphAsset built = Build(graphData);
                DialogueGraphAsset existing = AssetDatabase.LoadAssetAtPath<DialogueGraphAsset>(path);
                DialogueGraphAsset result;

                if (existing != null)
                {
                    EditorUtility.CopySerialized(built, existing);
                    existing.InvalidateCache();
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(built);
                    result = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(built, path);
                    result = built;
                }

                AssetDatabase.SaveAssets();
                return result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to export graph '{graphData.GraphName}' to '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Path of the asset an export of this graph writes to.
        /// </summary>
        public static string GetAssetPath(DSDialogueGraphData graphData, DSEditorConfig config)
        {
            string fileName = string.IsNullOrWhiteSpace(graphData.GraphName) ? "Dialogue" : graphData.GraphName;

            foreach (char invalid in Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(invalid.ToString(), string.Empty);

            return $"{config.RuntimeDialoguesPath}/{fileName}{ASSET_EXTENSION}";
        }

        /// <summary>
        /// Compiles the graph as the game does and adds the readable overview. Nothing is written to disk.
        /// The caller owns the returned object.
        /// </summary>
        public static DialogueGraphAsset Build(DSDialogueGraphData graphData)
        {
            var compiler = new DialogueGraphCompiler(FindNodeCompilers());
            DialogueGraphAsset asset = compiler.Compile(graphData);
            asset.Overview = DialogueOverviewBuilder.Build(asset);

            return asset;
        }

        // The game passes its node compilers to the compiler itself; the editor finds them.
        private static IEnumerable<IDialogueNodeCompiler> FindNodeCompilers() =>
            TypeCache.GetTypesDerivedFrom<IDialogueNodeCompiler>()
                .Where(type => !type.IsAbstract && !type.ContainsGenericParameters &&
                               type.GetConstructor(Type.EmptyTypes) != null)
                .Select(type => (IDialogueNodeCompiler)Activator.CreateInstance(type));

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);

            if (!string.IsNullOrEmpty(parent))
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
