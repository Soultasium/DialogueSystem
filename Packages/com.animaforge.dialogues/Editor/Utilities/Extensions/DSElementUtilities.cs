using System;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Utilities.Extensions
{
    public static class DSElementUtilities
    {
        public static TextField CreateTextField(string value = null, string label = null,
            EventCallback<ChangeEvent<string>> onValueChange = null)
        {
            TextField textField = new TextField()
            {
                value = value,
                label = label
            };

            if (onValueChange != null)
            {
                textField.RegisterValueChangedCallback(onValueChange);
            }

            return textField;
        }

        public static TextField CreateTextArea(string value = null, string label = null,
            EventCallback<ChangeEvent<string>> onValueChange = null)
        {
            TextField textArea = CreateTextField(value, label, onValueChange);

            textArea.multiline = true;

            return textArea;
        }

        public static void ExecuteOnceOnLayout(this VisualElement el, Action action)
        {
            void Handler(GeometryChangedEvent evt)
            {
                el.UnregisterCallback<GeometryChangedEvent>(Handler);
                action();
            }

            el.RegisterCallback<GeometryChangedEvent>(Handler);
        }
    }
}
