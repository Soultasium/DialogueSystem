using System;
using System.Collections.Generic;
using AnimaForge.Dialogues.Editor.Data.Save;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Editor.Utilities.UndoRedo
{
    /// <summary>
    /// Undo/redo history for one dialogue graph, kept as snapshots of the graph data.
    /// It deliberately does not use Unity's global Undo system: that system marks the open scene as
    /// modified and ties the graph data to the scene's undo state, so discarding scene changes would
    /// revert or destroy the graph being edited.
    /// </summary>
    public class UndoBus : IDisposable
    {
        private const int MAX_HISTORY = 100;

        private readonly List<DSDialogueGraphData> _undoStack = new List<DSDialogueGraphData>();
        private readonly List<DSDialogueGraphData> _redoStack = new List<DSDialogueGraphData>();

        private DSDialogueGraphData _graphData;
        private bool _disposed;

        /// <summary>
        /// Fired after an undo or redo changed the graph data.
        /// Listeners should reload the visual graph from the (now reverted) data.
        /// </summary>
        public event Action OnUndoRedoPerformed;

        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;

        /// <summary>
        /// Initialize with the graph data to track.
        /// </summary>
        public void Initialize(DSDialogueGraphData graphData)
        {
            ClearHistory();
            _graphData = graphData;
        }

        /// <summary>
        /// Remembers the current state of the graph data. Call this BEFORE modifying the graph data.
        /// A new change drops the redo history.
        /// </summary>
        /// <param name="description">Kept for readability at the call site.</param>
        public void RecordUndo(string description)
        {
            if (_graphData == null)
                return;

            Push(_undoStack, Snapshot(_graphData));
            DiscardAll(_redoStack);
        }

        /// <summary>
        /// Restores the state before the last recorded change.
        /// </summary>
        public bool PerformUndo() => Step(_undoStack, _redoStack);

        /// <summary>
        /// Re-applies the last undone change.
        /// </summary>
        public bool PerformRedo() => Step(_redoStack, _undoStack);

        /// <summary>
        /// Forget the history. Call this after saving to prevent undoing past the save point.
        /// </summary>
        public void ClearHistory()
        {
            DiscardAll(_undoStack);
            DiscardAll(_redoStack);
        }

        private bool Step(List<DSDialogueGraphData> from, List<DSDialogueGraphData> to)
        {
            if (_graphData == null || from.Count == 0)
                return false;

            DSDialogueGraphData target = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);

            // The opposite stack gets the state we are leaving.
            Push(to, Snapshot(_graphData));

            // The graph name belongs to the file, so history never changes it.
            string name = _graphData.GraphName;
            _graphData.CopyFrom(target);
            _graphData.SetGraphName(name);
            Discard(target);

            OnUndoRedoPerformed?.Invoke();
            return true;
        }

        private static DSDialogueGraphData Snapshot(DSDialogueGraphData source)
        {
            DSDialogueGraphData copy = source.Clone();
            copy.hideFlags = HideFlags.HideAndDontSave;
            return copy;
        }

        private static void Push(List<DSDialogueGraphData> stack, DSDialogueGraphData snapshot)
        {
            stack.Add(snapshot);

            if (stack.Count > MAX_HISTORY)
            {
                Discard(stack[0]);
                stack.RemoveAt(0);
            }
        }

        private static void DiscardAll(List<DSDialogueGraphData> stack)
        {
            foreach (DSDialogueGraphData snapshot in stack)
                Discard(snapshot);

            stack.Clear();
        }

        private static void Discard(DSDialogueGraphData snapshot)
        {
            if (snapshot != null)
                UnityEngine.Object.DestroyImmediate(snapshot);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            ClearHistory();
            _graphData = null;
        }
    }
}
