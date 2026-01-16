using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Config;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.ScriptableObjects;
using UnityEngine;

namespace Soulpace.Dialogues.Editor.Utilities
{
	/// <summary>
	/// Interface for Unity asset operations
	/// </summary>
	public interface IAssetManager
	{
		T CreateAsset<T>(string path, string assetName) where T : ScriptableObject;
		T LoadAsset<T>(string path, string assetName) where T : ScriptableObject;
		void RemoveAsset(string path, string assetName);
		void SaveAsset(UnityEngine.Object asset);
		void SaveAssets();
		void RefreshAssetDatabase();
		List<DSGraphSaveDataSO> GetAllSavedGraphSO();
		DSGraphConfig GetOrCreateGraphConfigAsset(DSIOConfiguration config);
	}
}
