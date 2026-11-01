using System;
using AnimaForge.Dialogues.Editor.Data.Save;
using UnityEditor;

namespace AnimaForge.Dialogues.Editor.Utilities.UndoRedo
{
    /// <summary>
    /// Thin wrapper around Unity's built-in Undo system for dialogue graph operations.
    /// Provides a clean API and handles undo/redo event propagation.
    /// </summary>
    public class UndoBus : IDisposable
    {
        private DSDialogueGraphData _graphData;
        private bool _disposed;

        /// <summary>
        /// Fired when Unity performs an undo or redo operation.
        /// Listeners should reload the visual graph from the (now reverted) data.
        /// </summary>
        public event Action OnUndoRedoPerformed;

        /// <summary>
        /// Initialize with the graph data to track.
        /// </summary>
        public void Initialize(DSDialogueGraphData graphData)
        {
            _graphData = graphData;
            Undo.undoRedoPerformed += HandleUndoRedo;
        }

        /// <summary>
        /// Record the current state before making changes.
        /// Call this BEFORE modifying the graph data.
        /// </summary>
        /// <param name="description">Description shown in Edit menu (e.g., "Add Node")</param>
        public void RecordUndo(string description)
        {
            if (_graphData == null)
                return;

            Undo.RegisterCompleteObjectUndo(_graphData, description);
            EditorUtility.SetDirty(_graphData);
        }

        /// <summary>
        /// Begin a grouped undo operation. Multiple RecordUndo calls within
        /// the scope will be collapsed into a single undo step.
        /// Usage: using (_undoBus.BeginGroup("Complex Operation")) { ... }
        /// </summary>
        public UndoGroupScope BeginGroup(string name)
        {
            return new UndoGroupScope(name);
        }

        /// <summary>
        /// Clear the undo history for the current graph data.
        /// Call this after saving to prevent undoing past the save point.
        /// </summary>
        public void ClearHistory()
        {
            if (_graphData != null)
            {
                Undo.ClearUndo(_graphData);
            }
        }

        private void HandleUndoRedo()
        {
            OnUndoRedoPerformed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Undo.undoRedoPerformed -= HandleUndoRedo;
            _graphData = null;
        }
    }

    /// <summary>
    /// Scope for grouping multiple undo operations into a single undo step.
    /// </summary>
    public readonly struct UndoGroupScope : IDisposable
    {
        private readonly int _group;

        public UndoGroupScope(string name)
        {
            Undo.IncrementCurrentGroup();
            _group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(name);
        }

        public void Dispose()
        {
            Undo.CollapseUndoOperations(_group);
        }
    }
}