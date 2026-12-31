using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class GraphOpenerTests
    {
        private const string ROOT = "Assets/__GraphOpenerTests";
        private const string GRAPHS = ROOT + "/Graphs";
        private const string TEMP = ROOT + "/Temp";

        private DSEditorConfig _config;
        private GraphSession _session;
        private FakeDialogs _dialogs;
        private GraphOpener _opener;
        private bool _saveSucceeds;
        private int _saves;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__GraphOpenerTests");
            AssetDatabase.CreateFolder(ROOT, "Graphs");
            AssetDatabase.CreateFolder(ROOT, "Temp");

            _config = ScriptableObject.CreateInstance<DSEditorConfig>();
            var serialized = new SerializedObject(_config);
            serialized.FindProperty("_graphsPath").stringValue = GRAPHS;
            serialized.FindProperty("_tempPath").stringValue = TEMP;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _session = new GraphSession(_config);
            _dialogs = new FakeDialogs();
            _saveSucceeds = true;
            _saves = 0;
            _opener = new GraphOpener(_config, _session, _dialogs, () =>
            {
                _saves++;
                return _saveSucceeds;
            });
        }

        [TearDown]
        public void TearDown()
        {
            _session.Dispose();
            Object.DestroyImmediate(_config);
            AssetDatabase.DeleteAsset(ROOT);
        }

        private static DSDialogueGraphData Graph(string folder, string name)
        {
            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize(name);
            AssetDatabase.CreateAsset(graph, $"{folder}/{name}.asset");
            return graph;
        }

        // Opens a graph and marks it as changed.
        private void OpenChanged()
        {
            _opener.Open(Graph(GRAPHS, "Current"));
            _session.MarkDirty();
        }

        [Test]
        public void Open_WithoutUnsavedChanges_AsksNothing()
        {
            Assert.IsTrue(_opener.Open(Graph(GRAPHS, "Other")));

            Assert.AreEqual(GRAPHS + "/Other.asset", _session.CurrentGraphPath);
            Assert.AreEqual(0, _dialogs.UnsavedQuestions);
        }

        [TestCase(UnsavedChoice.Save, true, true, 1)]
        [TestCase(UnsavedChoice.Save, false, false, 1)]
        [TestCase(UnsavedChoice.DontSave, true, true, 0)]
        [TestCase(UnsavedChoice.Cancel, true, false, 0)]
        public void Open_WithUnsavedChanges_LoadsOnlyWhenNothingIsLost(
            UnsavedChoice choice, bool saveSucceeds, bool opens, int saves)
        {
            OpenChanged();
            _dialogs.Unsaved = choice;
            _saveSucceeds = saveSucceeds;

            Assert.AreEqual(opens, _opener.Open(Graph(GRAPHS, "Other")));

            Assert.AreEqual(opens ? "Other" : "Current", _session.CurrentGraphName);
            Assert.AreEqual(saves, _saves);
        }

        [Test]
        public void Open_TheGraphAlreadyOpen_DoesNothing()
        {
            OpenChanged();

            var same = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(GRAPHS + "/Current.asset");

            Assert.IsFalse(_opener.Open(same));
            Assert.IsTrue(_session.IsDirty, "Unsaved work is not replaced by the saved copy.");
            Assert.AreEqual(0, _dialogs.UnsavedQuestions);
        }

        [Test]
        public void Open_AGraphOutsideTheFolder_LeavesItThere()
        {
            Assert.IsTrue(_opener.Open(Graph(ROOT, "Stray")));

            Assert.AreEqual(ROOT + "/Stray.asset", _session.CurrentGraphPath);
            Assert.AreEqual(0, _dialogs.UnsavedQuestions);
        }

        [Test]
        public void FindGraphs_TakesOnlyGraphAssets()
        {
            DSDialogueGraphData graph = Graph(GRAPHS, "Real");
            DSDialogueGraphData autoSave = Graph(TEMP, "TempGraph");
            var unsaved = ScriptableObject.CreateInstance<DSDialogueGraphData>();

            var found = _opener.FindGraphs(new Object[] { _config, graph, autoSave, unsaved, null });

            CollectionAssert.AreEqual(new[] { graph }, found);
            Object.DestroyImmediate(unsaved);
        }

        private class FakeDialogs : IGraphOpenDialogs
        {
            public UnsavedChoice Unsaved = UnsavedChoice.Cancel;
            public int UnsavedQuestions;

            public UnsavedChoice AskAboutUnsavedChanges(string graphName)
            {
                UnsavedQuestions++;
                return Unsaved;
            }
        }
    }
}
