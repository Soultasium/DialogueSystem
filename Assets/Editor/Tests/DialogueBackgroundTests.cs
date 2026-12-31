using AnimaForge.Dialogues.UGUI.Samples;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class DialogueBackgroundTests
    {
        private GameObject _host;
        private DialogueBackground _background;
        private Texture2D _texture;
        private Sprite _forge;
        private Sprite _street;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(2, 2);
            _forge = Sprite.Create(_texture, new Rect(0, 0, 2, 2), Vector2.zero);
            _street = Sprite.Create(_texture, new Rect(0, 0, 1, 1), Vector2.zero);

            _host = new GameObject("Background", typeof(Image));
            _background = _host.AddComponent<DialogueBackground>();

            var serialized = new SerializedObject(_background);
            serialized.FindProperty("_image").objectReferenceValue = _host.GetComponent<Image>();
            SerializedProperty list = serialized.FindProperty("_backgrounds");
            list.arraySize = 2;
            Set(list.GetArrayElementAtIndex(0), "Bg_Forge", _forge);
            Set(list.GetArrayElementAtIndex(1), "Bg_Street", _street);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _host.GetComponent<Image>().enabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_forge);
            Object.DestroyImmediate(_street);
            Object.DestroyImmediate(_texture);
        }

        private static void Set(SerializedProperty entry, string id, Sprite sprite)
        {
            entry.FindPropertyRelative("EventId").stringValue = id;
            entry.FindPropertyRelative("Sprite").objectReferenceValue = sprite;
        }

        [Test]
        public void Revert_BringsBackThePreviousBackground()
        {
            _background.Apply("Bg_Forge");
            _background.Apply("Bg_Street");
            Assert.AreSame(_street, _background.Current);

            _background.Revert("Bg_Street");
            Assert.AreSame(_forge, _background.Current);

            _background.Revert("Bg_Forge");
            Assert.IsNull(_background.Current);
        }

        [Test]
        public void OtherEvents_ChangeNothing()
        {
            _background.Apply("Bg_Forge");

            _background.Apply("Give_Reward");
            _background.Revert("Give_Reward");
            _background.Revert("Bg_Street");

            Assert.AreSame(_forge, _background.Current);
        }
    }
}
