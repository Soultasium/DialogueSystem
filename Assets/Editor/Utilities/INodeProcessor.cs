using System.Collections.Generic;
using Soulpace.Dialogues.Editor.Data.Save;
using Soulpace.Dialogues.Editor.Utilities.IO;
using Soulpace.Dialogues.ScriptableObjects;

namespace Soulpace.Dialogues.Editor.Utilities
{
	/// <summary>
	/// Interface for dialogue node operations
	/// </summary>
	public interface INodeProcessor
	{
		void SaveNodes(DSIOContext context, DSGraphSaveDataSO graphData, DSDialogueContainerSO dialogueContainer);
		void LoadNodes(DSIOContext context, List<DSNodeSaveData> nodes);
		void LoadNodesConnections(DSIOContext context);
	}
}
