using AnimaForge.Dialogues.Editor.Windows;
using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Drawers
{
    /// <summary>
    /// Inspector of a dialogue graph asset, with a button that shows it in the graph editor.
    /// </summary>
    [CustomEditor(typeof(DSDialogueGraphData), true)]
    public class DialogueGraphDataEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            using (new EditorGUI.DisabledScope(targets.Length > 1))
            {
                if (GUILayout.Button("Open in Graph Editor", GUILayout.Height(30)))
                {
                    var graph = (DSDialogueGraphData)target;

                    // Loading may ask questions, which must not happen while the Inspector is being drawn.
                    EditorApplication.delayCall += () => DialogueGraphEditorWindow.Show(graph);
                }
            }

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
