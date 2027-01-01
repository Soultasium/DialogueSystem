using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.UGUI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class OnScreenTextViewTests
    {
        private OnScreenTextView _view;
        private RectTransform _box;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<OnScreenTextView>("Packages/com.animaforge.dialogues.ugui/Runtime/Prefabs/OnScreenTextView.prefab");
            _view = Object.Instantiate(prefab);
            _box = (RectTransform)_view.transform.Find("Window/Box");
            _view.Show();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private static DialogueLine Line(string name, string text) =>
            new DialogueLine(0, new SpeakerDefinition { DisplayName = name, Color = Color.cyan }, text);

        private TMP_Text Name => _box.Find("ScrollView/Content/Name").GetComponent<TMP_Text>();

        [Test]
        public void ShowLine_ShowsTheNameInTheSpeakersColor_OrNoneForNarration()
        {
            _view.ShowLine(Line("Mira", "Hi"));
            Assert.IsTrue(Name.gameObject.activeSelf);
            Assert.AreEqual("Mira", Name.text);
            Assert.AreEqual(Color.cyan, Name.color);

            _view.ShowLine(Line(string.Empty, "The door opens."));
            Assert.IsFalse(Name.gameObject.activeSelf);
        }

        [Test]
        public void Box_GrowsWithTheText_UpToALimit_AndKeepsItsBottom()
        {
            _view.ShowLine(Line("Mira", "Short."));
            float low = _box.sizeDelta.y;
            float bottom = _box.anchoredPosition.y - low * 0.5f;

            _view.ShowLine(Line("Mira", string.Join(System.Environment.NewLine, new string[3]) + "End"));
            float higher = _box.sizeDelta.y;
            Assert.Greater(higher, low);
            Assert.AreEqual(bottom, _box.anchoredPosition.y - higher * 0.5f, 0.01f);

            _view.ShowLine(Line("Mira", string.Join(System.Environment.NewLine, new string[30]) + "End"));
            Assert.AreEqual(260f, _box.sizeDelta.y);
            Assert.IsTrue(_view.TryScrollToEnd(), "The rest scrolls.");
        }

        [Test]
        public void Choices_TakeTheBoxAway_AndALineBringsItBack()
        {
            _view.ShowLine(Line("Mira", "Which?"));

            _view.ShowChoices(Line("You", string.Empty).Speaker, new[] { "This", "That" });

            Assert.IsFalse(_box.gameObject.activeSelf);
            Assert.AreEqual(2, _view.GetComponentsInChildren<DialogueChoiceItem>().Length);

            _view.HideChoices();
            _view.RemoveFrom(1, Line("Mira", "Which?"));
            Assert.IsTrue(_box.gameObject.activeSelf);

            _view.RemoveFrom(0, null);
            Assert.IsFalse(_box.gameObject.activeSelf);
        }
    }
}
