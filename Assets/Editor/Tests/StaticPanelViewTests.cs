using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.UGUI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class StaticPanelViewTests
    {
        private const string PREFAB_PATH = "Packages/com.animaforge.dialogues.ugui/Runtime/Prefabs/StaticPanelView.prefab";

        private StaticPanelView _view;
        private Transform _nameBox;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<StaticPanelView>(PREFAB_PATH);
            _view = Object.Instantiate(prefab);
            _nameBox = _view.transform.Find("Window/Panel/NameBox");
            _view.Show();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private static DialogueLine Line(string name, string text, SpeakerSide side = SpeakerSide.Left) =>
            new DialogueLine(0, new SpeakerDefinition { DisplayName = name, Side = side, Color = Color.cyan }, text);

        [Test]
        public void ShowLine_CountsOnlyVisibleCharacters()
        {
            Assert.AreEqual(5, _view.ShowLine(Line("Mira", "<b>Hello</b>")));
        }

        [TestCase(SpeakerSide.Left, 0f)]
        [TestCase(SpeakerSide.Right, 1f)]
        public void NameBox_FollowsTheSpeakersSideAndColour(SpeakerSide side, float anchor)
        {
            _view.ShowLine(Line("Mira", "Hi", SpeakerSide.Right));
            _view.ShowLine(Line("Mira", "Hi", side));

            var rect = (RectTransform)_nameBox;
            Assert.AreEqual(anchor, rect.anchorMin.x);
            Assert.AreEqual(anchor, rect.pivot.x);
            Assert.AreEqual(side == SpeakerSide.Right, rect.anchoredPosition.x < 0f, "Inset from its own side.");
            Assert.AreEqual(Color.cyan, _nameBox.Find("Frame").GetComponent<UnityEngine.UI.Graphic>().color);
        }

        [Test]
        public void NameBox_IsHiddenWithoutASpeaker()
        {
            _view.ShowLine(Line(string.Empty, "The door opens."));

            Assert.IsFalse(_nameBox.gameObject.activeSelf);
        }

        [Test]
        public void Choices_AreNumbered_AndReportTheirIndex()
        {
            int selected = -1;
            _view.ChoiceSelected += index => selected = index;

            _view.ShowChoices(Line("Player", string.Empty).Speaker, new[] { "Yes", "No" });
            var items = _view.GetComponentsInChildren<DialogueChoiceItem>();

            Assert.AreEqual("1. Yes", items[0].Label);
            Assert.AreEqual("2. No", items[1].Label);

            items[1].Click();
            Assert.AreEqual(1, selected);

            _view.HideChoices();
            Assert.IsEmpty(_view.GetComponentsInChildren<DialogueChoiceItem>());
        }

        [Test]
        public void Choices_ReplaceThePreviousLine_UnderTheAnsweringSpeakersName()
        {
            var text = _view.transform.Find("Window/Panel/ScrollView/Content/LineText").GetComponent<TextMeshProUGUI>();
            _view.ShowLine(Line("Mira", "A question?"));

            _view.ShowChoices(Line("Player", string.Empty, SpeakerSide.Right).Speaker, new[] { "Yes" });

            Assert.IsFalse(text.gameObject.activeSelf);
            Assert.AreEqual("Player", _nameBox.Find("Name").GetComponent<TextMeshProUGUI>().text);
            Assert.AreEqual(1f, ((RectTransform)_nameBox).anchorMin.x);

            _view.ShowLine(Line("Mira", "Good."));
            Assert.IsTrue(text.gameObject.activeSelf);
        }

        [Test]
        public void ScrollMarks_ShowOnlyWhereTextIsHidden()
        {
            Transform panel = _view.transform.Find("Window/Panel");
            var scroll = panel.Find("ScrollView").GetComponent<DialogueScrollArea>();
            GameObject above = panel.Find("MoreAbove").gameObject;
            GameObject below = panel.Find("MoreBelow").gameObject;

            void Measure()
            {
                Canvas.ForceUpdateCanvases();
                scroll.Refresh();
            }

            _view.ShowLine(Line("Mira", "Short."));
            Measure();
            Assert.IsFalse(above.activeSelf || below.activeSelf);

            _view.ShowLine(Line("Mira", string.Join(System.Environment.NewLine, new string[30]) + "End"));
            Measure();
            Assert.IsTrue(below.activeSelf);
            Assert.IsFalse(above.activeSelf);

            Assert.IsTrue(_view.TryScrollToEnd());
            scroll.Step(10f);
            Assert.IsFalse(_view.TryScrollToEnd(), "Already at the end.");
            Measure();
            Assert.IsTrue(above.activeSelf);
            Assert.IsFalse(below.activeSelf);
        }

        [Test]
        public void TryScrollToEnd_ScrollsOverTime_UnlessPressedAgainOrTheViewerScrolls()
        {
            var scroll = _view.transform.Find("Window/Panel/ScrollView").GetComponent<DialogueScrollArea>();
            UnityEngine.UI.ScrollRect rect = scroll.ScrollRect;
            _view.ShowLine(Line("Mira", string.Join(System.Environment.NewLine, new string[30]) + "End"));

            Assert.IsTrue(_view.TryScrollToEnd());
            Assert.AreEqual(1f, rect.verticalNormalizedPosition, 0.001f, "Nothing jumps.");

            scroll.Step(0.1f);
            float onTheWay = rect.verticalNormalizedPosition;
            Assert.That(onTheWay, Is.GreaterThan(0f).And.LessThan(1f));

            Assert.IsTrue(_view.TryScrollToEnd(), "A second press arrives at once.");
            Assert.AreEqual(0f, rect.verticalNormalizedPosition, 0.001f);

            scroll.ScrollToTop();
            _view.TryScrollToEnd();
            rect.verticalNormalizedPosition = 0.8f; // scrolled by hand
            scroll.Step(1f);
            Assert.AreEqual(0.8f, rect.verticalNormalizedPosition, 0.001f);
        }

        [Test]
        public void Portrait_FollowsTheSpeaker_AndHidesForOneWithoutAPicture()
        {
            var texture = new Texture2D(2, 2);
            var picture = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            var portrait = (RectTransform)_view.transform.Find("Window/Panel/Portrait");

            DialogueLine withPicture = Line("Mira", "Hi", SpeakerSide.Right);
            withPicture.Speaker.Portrait = picture;
            _view.ShowLine(withPicture);

            Assert.IsTrue(portrait.gameObject.activeSelf);
            Assert.AreSame(picture, portrait.GetComponent<UnityEngine.UI.Image>().sprite);
            Assert.AreEqual(1f, portrait.anchorMin.x);

            _view.ShowChoices(Line("Player", string.Empty).Speaker, new[] { "Yes" });
            Assert.IsFalse(portrait.gameObject.activeSelf);

            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void RemoveFrom_ShowsTheRemainingLineInFull_OrNothing()
        {
            var text = _view.transform.Find("Window/Panel/ScrollView/Content/LineText").GetComponent<TextMeshProUGUI>();

            _view.RemoveFrom(1, Line("Mira", "Before"));
            Assert.AreEqual("Before", text.text);
            Assert.AreEqual(6, text.maxVisibleCharacters);

            _view.RemoveFrom(0, null);
            Assert.IsEmpty(text.text);
            Assert.IsFalse(_nameBox.gameObject.activeSelf);
        }
    }
}
