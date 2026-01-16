using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Utilities.IO;
using Soulpace.Dialogues.ScriptableObjects;

namespace Soulpace.Dialogues.Editor.Utilities
{
	/// <summary>
	/// Interface for dialogue group operations
	/// </summary>
	public interface IGroupProcessor
	{
		void SaveGroups(DSIOContext context, DSGraphSaveDataSO graphData, DSDialogueContainerSO dialogueContainer);
		void LoadGroups(DSIOContext context, List<DSGroupSaveData> groups);
	}
}
