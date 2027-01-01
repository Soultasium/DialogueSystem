using UnityEditor;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Utilities.Styling
{
    public static class DSStyleUtility
    {
        private const string STYLES_PATH = "Packages/com.animaforge.dialogues/Editor/Styles/";

        public static VisualElement AddClasses(this VisualElement element, params string[] classNames)
        {
            foreach (string className in classNames)
            {
                element.AddToClassList(className);
            }
            
            return element;
        }
        
        public static void AddStyleSheets(this VisualElement element, params string[] styleSheetNames)
        {
            foreach (string styleSheetName in styleSheetNames)
            {
                StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLES_PATH + styleSheetName);
                
                element.styleSheets.Add(styleSheet);
            }
        }
    }
}
