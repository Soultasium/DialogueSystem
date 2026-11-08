using AnimaForge.Dialogues.Runtime.Data;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Drawers
{
    /// <summary>
    /// Draws a <see cref="DialogueReadOnlyAttribute"/> string as a read-only multi-line text block.
    /// </summary>
    [CustomPropertyDrawer(typeof(DialogueReadOnlyAttribute))]
    public class DialogueReadOnlyDrawer : PropertyDrawer
    {
        private const float MIN_HEIGHT = 60f;
        private const float MAX_HEIGHT = 400f;
        private const float WIDTH_MARGIN = 40f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
                return EditorGUI.GetPropertyHeight(property, label);

            float width = Mathf.Max(100f, EditorGUIUtility.currentViewWidth - WIDTH_MARGIN);
            float textHeight = EditorStyles.textArea.CalcHeight(new GUIContent(property.stringValue), width);

            // Label line + text block
            return EditorGUIUtility.singleLineHeight + Mathf.Clamp(textHeight, MIN_HEIGHT, MAX_HEIGHT);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            Rect labelRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            Rect textRect = new Rect(position.x, labelRect.yMax, position.width,
                position.height - EditorGUIUtility.singleLineHeight);

            EditorGUI.LabelField(labelRect, label);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.TextArea(textRect, property.stringValue, EditorStyles.textArea);
            }
        }
    }
}
