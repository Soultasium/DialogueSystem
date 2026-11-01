using System;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Data.Save
{
    /// <summary>
    /// Metadata for temporary/auto-saved graph data.
    /// This is saved alongside the temp graph to track recovery information.
    /// </summary>
    [Serializable]
    public class DSTempGraphMetadata
    {
        [SerializeField] private string _originalGraphName;
        [SerializeField] private string _originalGraphPath;
        [SerializeField] private long _lastSaveTimestamp;
        [SerializeField] private bool _wasNewGraph;
        [SerializeField] private string _sessionId;

        public string OriginalGraphName => _originalGraphName;
        public string OriginalGraphPath => _originalGraphPath;
        public long LastSaveTimestamp => _lastSaveTimestamp;
        public bool WasNewGraph => _wasNewGraph;
        public string SessionId => _sessionId;

        public DateTime LastSaveDateTime => DateTimeOffset.FromUnixTimeSeconds(_lastSaveTimestamp).LocalDateTime;

        public DSTempGraphMetadata()
        {
            _sessionId = Guid.NewGuid().ToString();
            _lastSaveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public DSTempGraphMetadata(string originalGraphName, string originalGraphPath, bool wasNewGraph)
        {
            _originalGraphName = originalGraphName;
            _originalGraphPath = originalGraphPath;
            _wasNewGraph = wasNewGraph;
            _sessionId = Guid.NewGuid().ToString();
            _lastSaveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public void UpdateTimestamp()
        {
            _lastSaveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public void SetOriginalGraphInfo(string graphName, string graphPath)
        {
            _originalGraphName = graphName;
            _originalGraphPath = graphPath;
        }

        public void SetWasNewGraph(bool wasNew)
        {
            _wasNewGraph = wasNew;
        }

        /// <summary>
        /// Serialize to JSON string
        /// </summary>
        public string ToJson()
        {
            return JsonUtility.ToJson(this, true);
        }

        /// <summary>
        /// Deserialize from JSON string
        /// </summary>
        public static DSTempGraphMetadata FromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
                
            try
            {
                return JsonUtility.FromJson<DSTempGraphMetadata>(json);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Get a human-readable description for the recovery dialog
        /// </summary>
        public string GetRecoveryDescription()
        {
            string graphInfo = _wasNewGraph 
                ? "an unsaved new graph" 
                : $"graph '{_originalGraphName}'";
                
            string timeAgo = GetTimeAgoString();
            
            return $"Found auto-saved data for {graphInfo} from {timeAgo}.";
        }

        private string GetTimeAgoString()
        {
            var timeSpan = DateTime.Now - LastSaveDateTime;
            
            if (timeSpan.TotalMinutes < 1)
                return "less than a minute ago";
            if (timeSpan.TotalMinutes < 60)
                return $"{(int)timeSpan.TotalMinutes} minute(s) ago";
            if (timeSpan.TotalHours < 24)
                return $"{(int)timeSpan.TotalHours} hour(s) ago";
            if (timeSpan.TotalDays < 7)
                return $"{(int)timeSpan.TotalDays} day(s) ago";
                
            return LastSaveDateTime.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
