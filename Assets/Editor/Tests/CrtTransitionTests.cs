using AnimaForge.Dialogues.UGUI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class CrtTransitionTests
    {
        private StaticPanelView _view;
        private CrtTransition _transition;
        private Transform _window;
        private Transform _root;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<StaticPanelView>("Packages/com.animaforge.dialogues.ugui/Runtime/Prefabs/StaticPanelView.prefab");
            _view = Object.Instantiate(prefab);
            _transition = _view.GetComponent<CrtTransition>();
            _root = _view.transform.Find("Window");
            _window = _view.transform.Find("Window/Panel");
            _root.gameObject.SetActive(false);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        [Test]
        public void Show_StartsAsAThinLine_AndUnfolds()
        {
            _view.Show();
            Assert.IsTrue(_view.IsOpening);
            Assert.Less(_window.localScale.y, 0.05f);

            _transition.Step(10f);
            Assert.IsFalse(_view.IsOpening);
            Assert.AreEqual(Vector3.one, _window.localScale);
        }

        [Test]
        public void Hide_KeepsTheWindowUntilItHasClosed()
        {
            _view.Show();
            _transition.Step(10f);

            _view.Hide();
            Assert.IsTrue(_root.gameObject.activeSelf);

            _transition.Step(10f);
            Assert.IsFalse(_root.gameObject.activeSelf);
        }

        [Test]
        public void Show_WhileClosing_OpensAgainAndStaysVisible()
        {
            _view.Show();
            _transition.Step(10f);
            _view.Hide();
            _transition.Step(0.1f);

            _view.Show();
            _transition.Step(10f);

            Assert.IsTrue(_root.gameObject.activeSelf);
            Assert.AreEqual(Vector3.one, _window.localScale);
        }
    }
}
