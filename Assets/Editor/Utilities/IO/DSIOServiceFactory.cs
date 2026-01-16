using Soulpace.Dialogues.Editor.Data.Config;

namespace Soulpace.Dialogues.Editor.Utilities.IO
{
	/// <summary>
	/// Factory class for creating DSIOService instances with default Unity implementations
	/// </summary>
	public static class DSIOServiceFactory
	{
		/// <summary>
		/// Create a DSIOService with default Unity implementations
		/// </summary>
		public static DSIOService CreateDefault(DSIOConfiguration configuration = null)
		{
			var logger = new UnityDebugLogger();
			var assetManager = new UnityAssetManager(logger);
			var folderManager = new UnityFolderManager(logger);
			var nodeProcessor = new NodeProcessor(assetManager, folderManager, logger);
			var groupProcessor = new GroupProcessor(assetManager, folderManager, logger);

			return new DSIOService(
				assetManager,
				folderManager,
				nodeProcessor,
				groupProcessor,
				logger,
				configuration);
		}

		/// <summary>
		/// Create a DSIOService with custom implementations (useful for testing)
		/// </summary>
		public static DSIOService CreateCustom(
			IAssetManager assetManager,
			IFolderManager folderManager,
			INodeProcessor nodeProcessor,
			IGroupProcessor groupProcessor,
			ILogger logger,
			DSIOConfiguration configuration = null)
		{
			return new DSIOService(
				assetManager,
				folderManager,
				nodeProcessor,
				groupProcessor,
				logger,
				configuration);
		}
	}
}
