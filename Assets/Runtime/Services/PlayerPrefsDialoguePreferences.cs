using UnityEngine;

namespace AnimaForge.Dialogues.Runtime
{
    public class PlayerPrefsDialoguePreferences : IDialoguePreferences
    {
        private const string TEXT_SPEED_KEY = "AnimaForge.Dialogues.TextSpeed";

        public float? TextSpeed
        {
            get => PlayerPrefs.HasKey(TEXT_SPEED_KEY) ? PlayerPrefs.GetFloat(TEXT_SPEED_KEY) : (float?)null;
            set
            {
                if (value.HasValue)
                    PlayerPrefs.SetFloat(TEXT_SPEED_KEY, value.Value);
                else
                    PlayerPrefs.DeleteKey(TEXT_SPEED_KEY);
            }
        }

        public void Save() => PlayerPrefs.Save();
    }
}
