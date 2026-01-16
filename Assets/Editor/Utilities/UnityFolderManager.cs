using System;
using System.IO;
using Soulpace.Dialogues.Editor.Utilities.IO;
using UnityEditor;

namespace Soulpace.Dialogues.Editor.Utilities
{
    /// <summary>
    /// Unity-specific implementation of folder management
    /// </summary>
    public class UnityFolderManager : IFolderManager
    {
        private readonly ILogger _logger;

        public UnityFolderManager(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void CreateFolder(string path, string folderName)
        {
            if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(folderName))
                return;

            string fullPath = $"{path}/{folderName}";
            if (AssetDatabase.IsValidFolder(fullPath))
                return;

            AssetDatabase.CreateFolder(path, folderName);
            _logger.Log($"Created folder: {fullPath}");
        }

        public void CreateFolderPath(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                _logger.LogError("Provided path is null or empty.");
                return;
            }
            
            string[] folders = fullPath.Split('/');
            if (folders.Length == 0 || folders[0] != "Assets")
            {
                _logger.LogError("Path must start with 'Assets'.");
                return;
            }

            string currentPath = "Assets";
            for (int i = 1; i < folders.Length; i++)
            {
                string folderName = folders[i];
                string nextPath = Path.Combine(currentPath, folderName);

                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, folderName);
                    _logger.Log($"Created folder: {nextPath}");
                }

                currentPath = nextPath;
            }

            AssetDatabase.Refresh();
        }

        public void RemoveFolder(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
                return;

            try
            {
                FileUtil.DeleteFileOrDirectory($"{fullPath}.meta");
                FileUtil.DeleteFileOrDirectory($"{fullPath}/");
                _logger.Log($"Removed folder: {fullPath}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to remove folder {fullPath}: {ex.Message}");
            }
        }

        public bool FolderExists(string path)
        {
            return !string.IsNullOrWhiteSpace(path) && AssetDatabase.IsValidFolder(path);
        }

        public void CreateStaticFolders(DSIOContext context)
        {
            var config = context.Configuration;
            
            // Create main dialogue system folders in user's project
            CreateFolder("Assets", "DialogueSystem");
            CreateFolder("Assets/DialogueSystem", "Dialogues");
            CreateFolder("Assets/DialogueSystem", "EditorData");
            CreateFolder("Assets/DialogueSystem/EditorData", "Graphs");
            
            // Create specific graph folders
            CreateFolder("Assets/DialogueSystem/Dialogues", context.GraphFileName);
            CreateFolder(context.ContainerFolderPath, "Global");
            CreateFolder(context.ContainerFolderPath, "Groups");
            CreateFolder($"{context.ContainerFolderPath}/Global", "Dialogues");
        }
    }
}
