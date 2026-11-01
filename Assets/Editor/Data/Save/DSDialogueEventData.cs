using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Enumeration of available dialogue event types
    /// </summary>
    public enum DSDialogueEventType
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
    /// Serializable data for a dialogue event.
    /// Events can be attached to nodes and triggered at dialogue start or end.
    /// </summary>
    [Serializable]
    public class DSDialogueEventData
    {
        [SerializeField] private string _id;
        [SerializeField] private string _name;
        [SerializeField] private DSDialogueEventType _eventType;
        [SerializeField] private bool _isEnabled = true;
        [SerializeField] private int _executionOrder;
        
        // Generic parameter storage (serialized as JSON-compatible key-value pairs)
        [SerializeField] private List<DSEventParameter> _parameters = new List<DSEventParameter>();

        public string Id => _id;
        public string Name => _name;
        public DSDialogueEventType EventType => _eventType;
        public bool IsEnabled => _isEnabled;
        public int ExecutionOrder => _executionOrder;
        public IReadOnlyList<DSEventParameter> Parameters => _parameters;

        public DSDialogueEventData()
        {
            _id = Guid.NewGuid().ToString();
            _name = "New Event";
            _eventType = DSDialogueEventType.Custom;
            _isEnabled = true;
            _executionOrder = 0;
            _parameters = new List<DSEventParameter>();
        }

        public DSDialogueEventData(string name, DSDialogueEventType eventType)
        {
            _id = Guid.NewGuid().ToString();
            _name = name;
            _eventType = eventType;
            _isEnabled = true;
            _executionOrder = 0;
            _parameters = new List<DSEventParameter>();
            
            // Initialize default parameters based on event type
            InitializeDefaultParameters();
        }

        // Setters
        public void SetId(string id) => _id = id;
        public void SetName(string name) => _name = name;
        public void SetEventType(DSDialogueEventType type) => _eventType = type;
        public void SetEnabled(bool enabled) => _isEnabled = enabled;
        public void SetExecutionOrder(int order) => _executionOrder = order;

        #region Parameter Operations

        public void SetParameter(string key, string value)
        {
            var existing = _parameters.Find(p => p.Key == key);
            if (existing != null)
            {
                existing.SetValue(value);
            }
            else
            {
                _parameters.Add(new DSEventParameter(key, value, DSEventParameterType.String));
            }
        }

        public void SetParameter(string key, float value)
        {
            var existing = _parameters.Find(p => p.Key == key);
            if (existing != null)
            {
                existing.SetValue(value.ToString());
                existing.SetType(DSEventParameterType.Float);
            }
            else
            {
                _parameters.Add(new DSEventParameter(key, value.ToString(), DSEventParameterType.Float));
            }
        }

        public void SetParameter(string key, int value)
        {
            var existing = _parameters.Find(p => p.Key == key);
            if (existing != null)
            {
                existing.SetValue(value.ToString());
                existing.SetType(DSEventParameterType.Int);
            }
            else
            {
                _parameters.Add(new DSEventParameter(key, value.ToString(), DSEventParameterType.Int));
            }
        }

        public void SetParameter(string key, bool value)
        {
            var existing = _parameters.Find(p => p.Key == key);
            if (existing != null)
            {
                existing.SetValue(value.ToString());
                existing.SetType(DSEventParameterType.Bool);
            }
            else
            {
                _parameters.Add(new DSEventParameter(key, value.ToString(), DSEventParameterType.Bool));
            }
        }

        public void SetAssetReference(string key, string assetGuid, string assetPath)
        {
            var existing = _parameters.Find(p => p.Key == key);
            if (existing != null)
            {
                existing.SetValue(assetGuid);
                existing.SetAssetPath(assetPath);
                existing.SetType(DSEventParameterType.AssetReference);
            }
            else
            {
                var param = new DSEventParameter(key, assetGuid, DSEventParameterType.AssetReference);
                param.SetAssetPath(assetPath);
                _parameters.Add(param);
            }
        }

        public string GetStringParameter(string key, string defaultValue = "")
        {
            var param = _parameters.Find(p => p.Key == key);
            return param?.Value ?? defaultValue;
        }

        public float GetFloatParameter(string key, float defaultValue = 0f)
        {
            var param = _parameters.Find(p => p.Key == key);
            if (param != null && float.TryParse(param.Value, out float result))
            {
                return result;
            }
            return defaultValue;
        }

        public int GetIntParameter(string key, int defaultValue = 0)
        {
            var param = _parameters.Find(p => p.Key == key);
            if (param != null && int.TryParse(param.Value, out int result))
            {
                return result;
            }
            return defaultValue;
        }

        public bool GetBoolParameter(string key, bool defaultValue = false)
        {
            var param = _parameters.Find(p => p.Key == key);
            if (param != null && bool.TryParse(param.Value, out bool result))
            {
                return result;
            }
            return defaultValue;
        }

        public (string guid, string path) GetAssetReference(string key)
        {
            var param = _parameters.Find(p => p.Key == key);
            if (param != null && param.Type == DSEventParameterType.AssetReference)
            {
                return (param.Value, param.AssetPath);
            }
            return (null, null);
        }

        public void RemoveParameter(string key)
        {
            _parameters.RemoveAll(p => p.Key == key);
        }

        public void ClearParameters()
        {
            _parameters.Clear();
        }

        #endregion

        private void InitializeDefaultParameters()
        {
            switch (_eventType)
            {
                case DSDialogueEventType.PlayAudio:
                    SetParameter("audioClip", "");
                    SetParameter("volume", 1f);
                    SetParameter("loop", false);
                    break;
                    
                case DSDialogueEventType.StopAudio:
                    SetParameter("fadeOut", 0.5f);
                    break;
                    
                case DSDialogueEventType.ShowBackground:
                    SetParameter("sprite", "");
                    SetParameter("fadeIn", 0.5f);
                    break;
                    
                case DSDialogueEventType.HideBackground:
                    SetParameter("fadeOut", 0.5f);
                    break;
                    
                case DSDialogueEventType.PlayAnimation:
                    SetParameter("animationName", "");
                    SetParameter("targetObject", "");
                    break;
                    
                case DSDialogueEventType.SetVariable:
                    SetParameter("variableName", "");
                    SetParameter("variableValue", "");
                    break;
                    
                case DSDialogueEventType.TriggerUnityEvent:
                    SetParameter("eventName", "");
                    break;
                    
                case DSDialogueEventType.Wait:
                    SetParameter("duration", 1f);
                    break;
                    
                case DSDialogueEventType.CameraShake:
                    SetParameter("intensity", 0.5f);
                    SetParameter("duration", 0.3f);
                    break;
            }
        }

        public DSDialogueEventData Clone()
        {
            var clone = new DSDialogueEventData
            {
                _id = _id,
                _name = _name,
                _eventType = _eventType,
                _isEnabled = _isEnabled,
                _executionOrder = _executionOrder,
                _parameters = new List<DSEventParameter>()
            };

            foreach (var param in _parameters)
            {
                clone._parameters.Add(param.Clone());
            }

            return clone;
        }
    }

    /// <summary>
    /// Parameter type enumeration for event parameters
    /// </summary>
    public enum DSEventParameterType
    {
        String = 0,
        Int = 1,
        Float = 2,
        Bool = 3,
        AssetReference = 4,
        Vector2 = 5,
        Vector3 = 6,
        Color = 7
    }

    /// <summary>
    /// Serializable key-value parameter for events
    /// </summary>
    [Serializable]
    public class DSEventParameter
    {
        [SerializeField] private string _key;
        [SerializeField] private string _value;
        [SerializeField] private DSEventParameterType _type;
        [SerializeField] private string _assetPath; // For asset references

        public string Key => _key;
        public string Value => _value;
        public DSEventParameterType Type => _type;
        public string AssetPath => _assetPath;

        public DSEventParameter()
        {
            _key = string.Empty;
            _value = string.Empty;
            _type = DSEventParameterType.String;
            _assetPath = string.Empty;
        }

        public DSEventParameter(string key, string value, DSEventParameterType type)
        {
            _key = key;
            _value = value;
            _type = type;
            _assetPath = string.Empty;
        }

        public void SetKey(string key) => _key = key;
        public void SetValue(string value) => _value = value;
        public void SetType(DSEventParameterType type) => _type = type;
        public void SetAssetPath(string path) => _assetPath = path;

        public DSEventParameter Clone()
        {
            return new DSEventParameter
            {
                _key = _key,
                _value = _value,
                _type = _type,
                _assetPath = _assetPath
            };
        }
    }
}
