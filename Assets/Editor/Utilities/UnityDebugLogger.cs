using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities
{
	/// <summary>
	/// Unity Debug logger implementation
	/// </summary>
	public class UnityDebugLogger : ILogger
	{
		public void Log(string message)
		{
			Debug.Log($"[DialogueSystem] {message}");
		}

		public void LogWarning(string message)
		{
			Debug.LogWarning($"[DialogueSystem] {message}");
		}

		public void LogError(string message)
		{
			Debug.LogError($"[DialogueSystem] {message}");
		}
	}
}
