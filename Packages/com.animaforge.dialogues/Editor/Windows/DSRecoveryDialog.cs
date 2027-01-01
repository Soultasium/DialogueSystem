using AnimaForge.Dialogues.Editor.Data.Save;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Editor.Windows
{
    /// <summary>
    /// Dialog shown when unsaved work is detected from a previous session.
    /// </summary>
    public static class DSRecoveryDialog
    {
        public enum RecoveryChoice
        {
            Recover,
            Discard,
            Cancel
        }

        /// <summary>
        /// Show the recovery dialog and return the user's choice
        /// </summary>
        public static RecoveryChoice Show(DSTempGraphMetadata metadata)
        {
            string title = "Recover Unsaved Work?";
            string message = metadata != null 
                ? metadata.GetRecoveryDescription() + "\n\nWould you like to recover this data?"
                : "Found unsaved work from a previous session.\n\nWould you like to recover this data?";

            int choice = EditorUtility.DisplayDialogComplex(
                title,
                message,
                "Recover",      // Option 0
                "Cancel",       // Option 1
                "Discard");     // Option 2

            return choice switch
            {
                0 => RecoveryChoice.Recover,
                1 => RecoveryChoice.Cancel,
                2 => RecoveryChoice.Discard,
                _ => RecoveryChoice.Cancel
            };
        }

        /// <summary>
        /// Show confirmation before discarding recovered data
        /// </summary>
        public static bool ConfirmDiscard()
        {
            return EditorUtility.DisplayDialog(
                "Discard Unsaved Work?",
                "Are you sure you want to discard the recovered data?\n\nThis action cannot be undone.",
                "Discard",
                "Cancel");
        }
    }
}
