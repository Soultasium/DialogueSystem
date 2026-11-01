using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Enumeration of dialogue event types (mirrors editor version)
    /// </summary>
    public enum DialogueEventType
    {
        Custom = 0,
        PlayAudio = 1,
        StopAudio = 2,
        ShowBackground = 3,
        HideBackground = 4,
        PlayAnimation = 5,
        SetVariable = 6,
        TriggerUnityEvent = 7,
        Wait = 8,
        CameraShake = 9
    }

    /// <summary>
    /// Runtime representation of a dialogue event
    /// </summary>
    [Serializable]
    public class DialogueEvent
    {
        public string Id;
        public string Name;
        public DialogueEventType EventType;
        public bool IsEnabled = true;
        public int ExecutionOrder;
        public Dictionary<string, string> Parameters = new Dictionary<string, string>();

        public string GetString(string key, string defaultValue = "")
        {
            return Parameters.TryGetValue(key, out var value) ? value : defaultValue;
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
            if (Parameters.TryGetValue(key, out var value) && float.TryParse(value, out var result))
                return result;
            return defaultValue;
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            if (Parameters.TryGetValue(key, out var value) && int.TryParse(value, out var result))
                return result;
            return defaultValue;
        }

        public bool GetBool(string key, bool defaultValue = false)
        {
            if (Parameters.TryGetValue(key, out var value) && bool.TryParse(value, out var result))
                return result;
            return defaultValue;
        }
    }

    /// <summary>
    /// Interface for custom event handlers
    /// </summary>
    public interface IDialogueEventHandler
    {
        DialogueEventType EventType { get; }
        void Execute(DialogueEvent eventData, DialogueEventContext context);
    }

    /// <summary>
    /// Context passed to event handlers
    /// </summary>
    public class DialogueEventContext
    {
        public MonoBehaviour Runner { get; set; }
        public GameObject DialogueTarget { get; set; }
        public AudioSource AudioSource { get; set; }
        public Dictionary<string, object> Variables { get; set; } = new Dictionary<string, object>();
        
        /// <summary>
        /// Start a coroutine on the runner
        /// </summary>
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            return Runner?.StartCoroutine(routine);
        }
    }

    /// <summary>
    /// Executes dialogue events at runtime
    /// </summary>
    public class DialogueEventExecutor
    {
        private readonly Dictionary<DialogueEventType, IDialogueEventHandler> _handlers = 
            new Dictionary<DialogueEventType, IDialogueEventHandler>();
        
        private readonly DialogueEventContext _context;

        public DialogueEventExecutor(DialogueEventContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            RegisterDefaultHandlers();
        }

        /// <summary>
        /// Register a custom event handler
        /// </summary>
        public void RegisterHandler(IDialogueEventHandler handler)
        {
            if (handler == null) return;
            _handlers[handler.EventType] = handler;
        }

        /// <summary>
        /// Execute a list of events
        /// </summary>
        public void ExecuteEvents(List<DialogueEvent> events)
        {
            if (events == null) return;

            // Sort by execution order
            var sortedEvents = new List<DialogueEvent>(events);
            sortedEvents.Sort((a, b) => a.ExecutionOrder.CompareTo(b.ExecutionOrder));

            foreach (var evt in sortedEvents)
            {
                if (!evt.IsEnabled) continue;
                
                if (_handlers.TryGetValue(evt.EventType, out var handler))
                {
                    try
                    {
                        handler.Execute(evt, _context);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error executing dialogue event '{evt.Name}': {ex.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning($"No handler registered for event type: {evt.EventType}");
                }
            }
        }

        /// <summary>
        /// Execute events as a coroutine (supports Wait events)
        /// </summary>
        public IEnumerator ExecuteEventsCoroutine(List<DialogueEvent> events)
        {
            if (events == null) yield break;

            var sortedEvents = new List<DialogueEvent>(events);
            sortedEvents.Sort((a, b) => a.ExecutionOrder.CompareTo(b.ExecutionOrder));

            foreach (var evt in sortedEvents)
            {
                if (!evt.IsEnabled) continue;

                if (evt.EventType == DialogueEventType.Wait)
                {
                    float duration = evt.GetFloat("duration", 1f);
                    yield return new WaitForSeconds(duration);
                }
                else if (_handlers.TryGetValue(evt.EventType, out var handler))
                {
                    try
                    {
                        handler.Execute(evt, _context);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error executing dialogue event '{evt.Name}': {ex.Message}");
                    }
                }
            }
        }

        private void RegisterDefaultHandlers()
        {
            RegisterHandler(new PlayAudioHandler());
            RegisterHandler(new StopAudioHandler());
            RegisterHandler(new SetVariableHandler());
            RegisterHandler(new CameraShakeHandler());
        }
    }

    #region Default Event Handlers

    /// <summary>
    /// Handler for PlayAudio events
    /// </summary>
    public class PlayAudioHandler : IDialogueEventHandler
    {
        public DialogueEventType EventType => DialogueEventType.PlayAudio;

        public void Execute(DialogueEvent eventData, DialogueEventContext context)
        {
            if (context.AudioSource == null)
            {
                Debug.LogWarning("PlayAudio event: No AudioSource provided in context");
                return;
            }

            string clipPath = eventData.GetString("audioClip");
            float volume = eventData.GetFloat("volume", 1f);
            bool loop = eventData.GetBool("loop", false);

            if (string.IsNullOrEmpty(clipPath))
            {
                Debug.LogWarning("PlayAudio event: No audio clip specified");
                return;
            }

            // Load clip from resources or addressables
            var clip = Resources.Load<AudioClip>(clipPath);
            if (clip != null)
            {
                context.AudioSource.clip = clip;
                context.AudioSource.volume = volume;
                context.AudioSource.loop = loop;
                context.AudioSource.Play();
            }
            else
            {
                Debug.LogWarning($"PlayAudio event: Could not load audio clip at '{clipPath}'");
            }
        }
    }

    /// <summary>
    /// Handler for StopAudio events
    /// </summary>
    public class StopAudioHandler : IDialogueEventHandler
    {
        public DialogueEventType EventType => DialogueEventType.StopAudio;

        public void Execute(DialogueEvent eventData, DialogueEventContext context)
        {
            if (context.AudioSource == null) return;

            float fadeOut = eventData.GetFloat("fadeOut", 0f);

            if (fadeOut > 0 && context.Runner != null)
            {
                context.StartCoroutine(FadeOutCoroutine(context.AudioSource, fadeOut));
            }
            else
            {
                context.AudioSource.Stop();
            }
        }

        private IEnumerator FadeOutCoroutine(AudioSource source, float duration)
        {
            float startVolume = source.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
                yield return null;
            }

            source.Stop();
            source.volume = startVolume;
        }
    }

    /// <summary>
    /// Handler for SetVariable events
    /// </summary>
    public class SetVariableHandler : IDialogueEventHandler
    {
        public DialogueEventType EventType => DialogueEventType.SetVariable;

        public void Execute(DialogueEvent eventData, DialogueEventContext context)
        {
            string varName = eventData.GetString("variableName");
            string varValue = eventData.GetString("variableValue");

            if (string.IsNullOrEmpty(varName))
            {
                Debug.LogWarning("SetVariable event: No variable name specified");
                return;
            }

            context.Variables[varName] = varValue;
        }
    }

    /// <summary>
    /// Handler for CameraShake events
    /// </summary>
    public class CameraShakeHandler : IDialogueEventHandler
    {
        public DialogueEventType EventType => DialogueEventType.CameraShake;

        public void Execute(DialogueEvent eventData, DialogueEventContext context)
        {
            float intensity = eventData.GetFloat("intensity", 0.5f);
            float duration = eventData.GetFloat("duration", 0.3f);

            if (context.Runner != null && Camera.main != null)
            {
                context.StartCoroutine(ShakeCoroutine(Camera.main.transform, intensity, duration));
            }
        }

        private IEnumerator ShakeCoroutine(Transform cameraTransform, float intensity, float duration)
        {
            Vector3 originalPosition = cameraTransform.localPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float x = UnityEngine.Random.Range(-1f, 1f) * intensity;
                float y = UnityEngine.Random.Range(-1f, 1f) * intensity;

                cameraTransform.localPosition = originalPosition + new Vector3(x, y, 0);

                elapsed += Time.deltaTime;
                yield return null;
            }

            cameraTransform.localPosition = originalPosition;
        }
    }

    #endregion
}
