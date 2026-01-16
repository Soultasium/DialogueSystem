using UnityEngine;

namespace Soulpace.Dialogues.Editor.Data.Config
{
	/// <summary>
	/// Configuration settings for the Dialogue System IO operations
	/// </summary>
	[System.Serializable]
	public class DSIOConfiguration
	{
		[SerializeField] private string _defaultAssetName = "GSGraphConfig.asset";
		[SerializeField] private string _defaultFolderPath = "Assets/DialogueSystem/Generated";
		[SerializeField] private string _dialogueSystemPath = "Assets/DialogueSystem/Dialogues";
		[SerializeField] private string _editorGraphsPath = "Assets/DialogueSystem/EditorData/Graphs";

		public string DefaultAssetName => _defaultAssetName;
		public string DefaultFolderPath => _defaultFolderPath;
		public string DialogueSystemPath => _dialogueSystemPath;
		public string EditorGraphsPath => _editorGraphsPath;

		public DSIOConfiguration() { }

		public DSIOConfiguration(string defaultAssetName, string defaultFolderPath, string dialogueSystemPath, string editorGraphsPath)
		{
			_defaultAssetName = defaultAssetName;
			_defaultFolderPath = defaultFolderPath;
			_dialogueSystemPath = dialogueSystemPath;
			_editorGraphsPath = editorGraphsPath;
		}
	}
}
