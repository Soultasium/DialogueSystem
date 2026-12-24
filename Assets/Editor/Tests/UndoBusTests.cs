using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Utilities.UndoRedo;
using NUnit.Framework;
using UnityEngine;
using AnimaForge.Dialogues.Runtime.Data;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class UndoBusTests
    {
        private DSDialogueGraphData _data;
        private UndoBus _bus;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            _data.Initialize("Graph");

            _bus = new UndoBus();
            _bus.Initialize(_data);
        }

        [TearDown]
        public void TearDown()
        {
            _bus.Dispose();
            Object.DestroyImmediate(_data);
        }

        private void AddNode(string id)
        {
            _bus.RecordUndo("Add");
            _data.AddNode(new NodeData(id, "Text", Vector2.zero));
        }

        [Test]
        public void Undo_RestoresTheStateBeforeTheChange()
        {
            AddNode("A");
            AddNode("B");

            Assert.IsTrue(_bus.PerformUndo());

            Assert.AreEqual(1, _data.Nodes.Count);
            Assert.AreEqual("A", _data.Nodes[0].Id);
        }

        [Test]
        public void Redo_ReappliesTheUndoneChange()
        {
            AddNode("A");
            _bus.PerformUndo();

            Assert.IsTrue(_bus.PerformRedo());

            Assert.AreEqual(1, _data.Nodes.Count);
        }

        [Test]
        public void NewChange_DropsTheRedoHistory()
        {
            AddNode("A");
            _bus.PerformUndo();

            AddNode("B");

            Assert.IsFalse(_bus.CanRedo);
        }

        [Test]
        public void UndoWithoutHistory_DoesNothing()
        {
            Assert.IsFalse(_bus.PerformUndo());
            Assert.IsFalse(_bus.PerformRedo());
        }

        [Test]
        public void Undo_KeepsTheGraphName()
        {
            AddNode("A");
            _data.SetGraphName("Renamed");

            _bus.PerformUndo();

            Assert.AreEqual("Renamed", _data.GraphName);
        }

        [Test]
        public void Undo_RaisesTheEventAndClearHistoryEmptiesTheStacks()
        {
            int raised = 0;
            _bus.OnUndoRedoPerformed += () => raised++;

            AddNode("A");
            _bus.PerformUndo();
            Assert.AreEqual(1, raised);

            AddNode("B");
            _bus.ClearHistory();

            Assert.IsFalse(_bus.CanUndo);
            Assert.IsFalse(_bus.CanRedo);
        }
    }
}
