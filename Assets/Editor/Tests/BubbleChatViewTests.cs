using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.UGUI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class BubbleChatViewTests
    {
        private BubbleChatView _view;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<BubbleChatView>("Packages/com.animaforge.dialogues.ugui/Runtime/Prefabs/BubbleChatView.prefab");
            _view = Object.Instantiate(prefab);
            _view.Show();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private static DialogueLine Line(int step, string name, string text, SpeakerSide side = SpeakerSide.Left,
            bool isPlayer = false) =>
            new DialogueLine(step,
                new SpeakerDefinition { DisplayName = name, Side = side, Color = Color.cyan, IsPlayer = isPlayer }, text);

        private static TextAnchor Side(DialogueBubble bubble) =>
            bubble.GetComponent<VerticalLayoutGroup>().childAlignment;

        private static bool ShowsName(DialogueBubble bubble) => bubble.transform.Find("Name").gameObject.activeSelf;

        [Test]
        public void Lines_StackAsBubbles_OnTheSpeakersSide()
        {
            _view.ShowLine(Line(0, "Mira", "Hi"));
            _view.ShowLine(Line(1, "You", "Hello", SpeakerSide.Right, true));
            _view.ShowLine(Line(2, "", "A door opens."));

            Assert.AreEqual(3, _view.Bubbles.Count);
            Assert.AreEqual(TextAnchor.UpperLeft, Side(_view.Bubbles[0]));
            Assert.AreEqual(TextAnchor.UpperRight, Side(_view.Bubbles[1]));
            Assert.AreEqual(TextAnchor.UpperCenter, Side(_view.Bubbles[2]));
            Assert.IsTrue(ShowsName(_view.Bubbles[0]));
            Assert.IsFalse(ShowsName(_view.Bubbles[1]), "Own messages carry no name.");
            Assert.AreEqual(Color.cyan, _view.Bubbles[0].transform.Find("Bubble").GetComponent<Graphic>().color);
        }

        [Test]
        public void SetVisibleCharacters_TypesOnlyTheLatestLine()
        {
            _view.SetVisibleCharacters(_view.ShowLine(Line(0, "Mira", "Hi")));
            int count = _view.ShowLine(Line(1, "Mira", "<b>Hello</b>"));
            _view.SetVisibleCharacters(2);

            Assert.AreEqual(5, count);
            Assert.AreEqual(2, _view.Bubbles[1].transform.Find("Bubble/Message").GetComponent<TMP_Text>().maxVisibleCharacters);
            Assert.AreEqual(2, _view.Bubbles[0].transform.Find("Bubble/Message").GetComponent<TMP_Text>().maxVisibleCharacters);
        }

        [Test]
        public void Bubble_KeepsItsWidth_AndGrowsDownWithTheText()
        {
            string text = string.Join(" ", System.Linq.Enumerable.Repeat("word", 40));
            int count = _view.ShowLine(Line(0, "Mira", text));
            var size = _view.Bubbles[0].transform.Find("Bubble").GetComponent<LayoutElement>();
            var message = (RectTransform)_view.Bubbles[0].transform.Find("Bubble/Message");
            Vector2 textSize = message.sizeDelta;

            float width = size.preferredWidth;
            float oneLine = size.preferredHeight;
            Assert.Greater(width, textSize.x, "The text and the space around it.");

            _view.SetVisibleCharacters(4);
            Assert.AreEqual(width, size.preferredWidth);
            Assert.AreEqual(oneLine, size.preferredHeight);

            _view.SetVisibleCharacters(count);
            Assert.AreEqual(width, size.preferredWidth);
            Assert.Greater(size.preferredHeight, oneLine);
            Assert.AreEqual(textSize, message.sizeDelta);
        }

        [Test]
        public void RemoveFrom_DropsTheBubblesOfThatStepOnward()
        {
            _view.ShowLine(Line(0, "Mira", "One"));
            _view.ShowAnswer(Line(1, "You", "Two", SpeakerSide.Right, true));
            _view.ShowLine(Line(2, "Mira", "Three"));

            _view.RemoveFrom(1, null);

            Assert.AreEqual(1, _view.Bubbles.Count);
            Assert.AreEqual(0, _view.Bubbles[0].StepIndex);
        }

        [Test]
        public void Show_StartsAnEmptyChat()
        {
            _view.ShowLine(Line(0, "Mira", "Old"));
            _view.Hide();

            _view.Show();

            Assert.IsEmpty(_view.Bubbles);
        }

        [Test]
        public void Wheel_ScrollsTheHistoryOnlyWithoutRewind()
        {
            ScrollRect scroll = _view.GetComponentInChildren<ScrollRect>(true);

            _view.SetRewindAvailable(true);
            Assert.AreEqual(0f, scroll.scrollSensitivity);
            Assert.IsFalse(_view.CanScrollText(false));
        }

        [Test]
        public void Choices_AreListedAndReportTheirIndex()
        {
            int selected = -1;
            _view.ChoiceSelected += index => selected = index;

            _view.ShowChoices(Line(0, "You", string.Empty).Speaker, new[] { "Yes", "No" });
            var items = _view.GetComponentsInChildren<DialogueChoiceItem>();
            items[1].Click();

            Assert.AreEqual("2. No", items[1].Label);
            Assert.AreEqual(1, selected);
        }
    }
}
