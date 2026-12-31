using System.IO;
using AnimaForge.Dialogues.Runtime.Data;
using AnimaForge.Dialogues.Runtime.Samples;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Composition root: creates the dialogue system and connects its parts. If your game has its own
    /// initialization script, copy <see cref="CreateSystem"/> there.
    /// </summary>
    public class DialogueBootstrap : MonoBehaviour
    {
        [Tooltip("A component that implements IDialogueView.")]
        [SerializeField] private MonoBehaviour _view;

        [SerializeField] private DialogueViewConfig _viewConfig;

        [Tooltip("Keyboard and wheel shortcuts. Without it only clicking works.")]
        [SerializeField] private DialogueInputConfig _inputConfig;

        [SerializeField] private SpeakerDatabase _speakerDatabase;
        [SerializeField] private AudioSource _audioSource;

        [Header("Mods")]
        [Tooltip("Load mod dialogue files, which may replace the game's own dialogues.")]
        [SerializeField] private bool _loadMods = true;

        [Tooltip("Where mod files are. A relative path is inside Application.persistentDataPath.")]
        [SerializeField] private string _modFolder = ModDialogueLibrary.DEFAULT_FOLDER;

        [Header("Play on start")]
        [SerializeField] private DSDialogueGraphData _graph;

        private InputSystemDialogueInput _input;

        /// <summary>The loaded mod dialogues, empty when mods are off.</summary>
        public ModDialogueLibrary Mods { get; private set; }

        /// <summary>
        /// The running dialogue system, or null when it could not be created.
        /// </summary>
        public DialogueSystem Dialogues { get; private set; }

        /// <summary>The player's settings, for a settings screen.</summary>
        public IDialoguePreferences Preferences { get; private set; }

        /// <summary>The view config in use.</summary>
        public DialogueViewConfig ViewConfig { get; private set; }

        protected virtual void Awake()
        {
            if (!(_view is IDialogueView view))
            {
                Debug.LogError("Assign a component that implements IDialogueView.", this);
                return;
            }

            Dialogues = CreateSystem(view);
        }

        protected virtual DialogueSystem CreateSystem(IDialogueView view)
        {
            if (_inputConfig == null)
                Debug.LogWarning("No Dialogue Input Config assigned: there are no keyboard or wheel shortcuts.", this);

            _input = new InputSystemDialogueInput(_inputConfig);
            Preferences = new PlayerPrefsDialoguePreferences();
            ViewConfig = _viewConfig != null ? _viewConfig : ScriptableObject.CreateInstance<DialogueViewConfig>();

            Mods = new ModDialogueLibrary(_speakerDatabase);

            if (_loadMods)
                Mods.LoadFolder(Path.Combine(Application.persistentDataPath, _modFolder));

            return new DialogueSystem(
                view,
                _input,
                new SpeakerRegistry(_speakerDatabase),
                ViewConfig,
                Preferences,
                new AudioSourceDialogueAudio(_audioSource),
                new DialogueGraphCompiler(new IDialogueNodeCompiler[] { new ExampleNodeCompiler() }),
                Mods);
        }

        protected virtual void Start()
        {
            if (_graph != null)
                Dialogues?.Play(_graph);
        }

        protected virtual void Update() => Dialogues?.Tick(Time.deltaTime);

        protected virtual void OnDestroy()
        {
            Dialogues?.Dispose();
            _input?.Dispose();
            Mods?.Dispose();
        }
    }
}
