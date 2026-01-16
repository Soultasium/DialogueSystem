using Soulpace.Dialogues.Editor.Utilities.IO;

namespace Soulpace.Dialogues.Editor.Utilities
{
	/// <summary>
	/// Interface for Unity folder operations
	/// </summary>
	public interface IFolderManager
	{
		void CreateFolder(string path, string folderName);
		void CreateFolderPath(string fullPath);
		void RemoveFolder(string fullPath);
		bool FolderExists(string path);
		void CreateStaticFolders(DSIOContext context);
	}
}
