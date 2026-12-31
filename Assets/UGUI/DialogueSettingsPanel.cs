using System;
using AnimaForge.Dialogues.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnimaForge.Dialogues.UGUI
{
    /// <summary>
    /// A settings button and the panel it opens, with the player's text speed. While the panel is open the
    /// dialogue takes no input, but text keeps appearing, so a new speed is seen at once.
    /// </summary>
    public class DialogueSettingsPanel : MonoBehaviour
    {
        [Tooltip("Where the settings are stored comes from here. Leave empty to call Initialize yourself.")]
        [SerializeField] private DialogueBootstrap _bootstrap;

        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _window;
        [SerializeField] private Slider _speedSlider;
        [SerializeField] private TMP_Text _speedLabel;

        [Tooltip("The slowest speed offered, in characters per second.")]
        [SerializeField, Min(1f)] private float _slowestSpeed = 5f;

        private IDialoguePreferences _preferences;
        private DialogueViewConfig _config;
        private Action<bool> _blockInput;

        public bool IsOpen => _window.activeSelf;

        // In Start: the bootstrap creates the system in its Awake.
        private void Start()
        {
            if (_preferences == null && _bootstrap != null && _bootstrap.Dialogues != null)
            {
                Initialize(_bootstrap.Preferences, _bootstrap.ViewConfig,
                    blocked => _bootstrap.Dialogues.InputBlocked = blocked);
            }
        }

        /// <param name="blockInput">Told true when the panel opens and false when it closes.</param>
        public void Initialize(IDialoguePreferences preferences, DialogueViewConfig config, Action<bool> blockInput)
        {
            _preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _blockInput = blockInput;

            _window.SetActive(false);

            // The top of the slider is where text appears at once.
            _speedSlider.wholeNumbers = true;
            _speedSlider.minValue = _slowestSpeed;
            _speedSlider.maxValue = Mathf.Max(_slowestSpeed, _config.InstantTextSpeed);

            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _speedSlider.onValueChanged.AddListener(OnSpeedChanged);
        }

        public void Open()
        {
            // Shown without writing: a player who changes nothing keeps following the default.
            _speedSlider.SetValueWithoutNotify(_preferences.TextSpeed ?? _config.DefaultTextSpeed);
            ShowSpeed(_speedSlider.value);

            _window.SetActive(true);
            _blockInput?.Invoke(true);
            Deselect();
        }

        public void Close()
        {
            _window.SetActive(false);
            _preferences.Save();
            _blockInput?.Invoke(false);
            Deselect();
        }

        private void OnSpeedChanged(float speed)
        {
            _preferences.TextSpeed = speed;
            ShowSpeed(speed);
        }

        private void ShowSpeed(float speed) =>
            _speedLabel.text = speed >= _config.InstantTextSpeed
                ? "Text speed: instant"
                : $"Text speed: {speed:0} characters per second";

        // A clicked button stays selected, and Space or Enter would press it again.
        private static void Deselect()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
