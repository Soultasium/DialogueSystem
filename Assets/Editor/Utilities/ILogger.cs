using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities
{
	/// <summary>
	/// Interface for logging operations
	/// </summary>
	public interface ILogger
	{
		void Log(string message);
		void LogWarning(string message);
		void LogError(string message);
	}
}
