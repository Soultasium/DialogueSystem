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
    public class DialogueSettingsPanelTests
    {
        private DialogueSettingsPanel _panel;
        private DialogueViewConfig _config;
        private FakePreferences _preferences;
        private Slider _slider;
        private TMP_Text _label;
        private bool _blocked;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<DialogueSettingsPanel>("Packages/com.animaforge.dialogues.ugui/Runtime/Prefabs/DialogueSettings.prefab");
            _panel = Object.Instantiate(prefab);
            _slider = _panel.GetComponentInChildren<Slider>(true);
            _label = _panel.transform.Find("Window/Box/SpeedLabel").GetComponent<TMP_Text>();

            _config = ScriptableObject.CreateInstance<DialogueViewConfig>();
            _config.DefaultTextSpeed = 40f;
            _config.InstantTextSpeed = 120f;

            _preferences = new FakePreferences();
            _blocked = false;
            _panel.Initialize(_preferences, _config, blocked => _blocked = blocked);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_panel.gameObject);
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void Open_ShowsTheSpeedInUse_WithoutStoringIt_AndBlocksInput()
        {
            _panel.Open();

            Assert.IsTrue(_panel.IsOpen);
            Assert.IsTrue(_blocked);
            Assert.AreEqual(40f, _slider.value);
            Assert.IsNull(_preferences.TextSpeed);
        }

        [Test]
        public void MovingTheSlider_StoresTheSpeed_AndTheTopIsInstant()
        {
            _panel.Open();

            _slider.value = 60f;
            Assert.AreEqual(60f, _preferences.TextSpeed);
            StringAssert.Contains("60", _label.text);

            _slider.value = 120f;
            StringAssert.Contains("instant", _label.text);
        }

        [Test]
        public void Close_SavesOnce_AndGivesInputBack()
        {
            _panel.Open();
            _slider.value = 70f;
            Assert.AreEqual(0, _preferences.Saves, "Not on every step of a drag.");

            _panel.Close();

            Assert.IsFalse(_panel.IsOpen);
            Assert.IsFalse(_blocked);
            Assert.AreEqual(1, _preferences.Saves);

            _panel.Open();
            Assert.AreEqual(70f, _slider.value);
        }

        private class FakePreferences : IDialoguePreferences
        {
            public int Saves;
            public float? TextSpeed { get; set; }
            public void Save() => Saves++;
        }
    }
}
