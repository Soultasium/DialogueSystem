using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.UI.Toolbar;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class GraphFolderTests
    {
        private const string ROOT = "Assets/__GraphFolderTests";
        private const string GRAPHS = ROOT + "/Graphs";

        private DSEditorConfig _config;
        private GraphRepository _repository;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__GraphFolderTests");
            AssetDatabase.CreateFolder(ROOT, "Graphs");
            AssetDatabase.CreateFolder(ROOT, "Temp");
            AssetDatabase.CreateFolder(GRAPHS, "B-Act");
            AssetDatabase.CreateFolder(GRAPHS, "A-Act");
            AssetDatabase.CreateFolder(GRAPHS + "/A-Act", "Scene");

            _config = ScriptableObject.CreateInstance<DSEditorConfig>();
            var serialized = new SerializedObject(_config);
            serialized.FindProperty("_graphsPath").stringValue = GRAPHS;
            serialized.FindProperty("_tempPath").stringValue = ROOT + "/Temp";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _repository = new GraphRepository(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            AssetDatabase.DeleteAsset(ROOT);
        }

        private static void Graph(string folder, string file, string name = null)
        {
            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();

            if (name != null)
                graph.Initialize(name);

            AssetDatabase.CreateAsset(graph, $"{folder}/{file}.asset");
        }

        [Test]
        public void Tree_PutsEveryGraphInItsOwnFolder_SortedByName()
        {
            Graph(GRAPHS, "Root", "Root");
            Graph(GRAPHS + "/A-Act", "Intro", "Intro");
            Graph(GRAPHS + "/A-Act/Scene", "Deep", "Deep");

            DSGraphFolder tree = _repository.GetGraphTree();

            CollectionAssert.AreEqual(new[] { "Root" }, tree.Graphs.Select(g => g.Name));
            CollectionAssert.AreEqual(new[] { "A-Act", "B-Act" }, tree.Folders.Select(f => f.Name));
            CollectionAssert.AreEqual(new[] { "Intro" }, tree.Folders[0].Graphs.Select(g => g.Name));
            CollectionAssert.AreEqual(new[] { "Deep" }, tree.Folders[0].Folders[0].Graphs.Select(g => g.Name));
            Assert.IsEmpty(tree.Folders[1].Graphs);
        }

        [Test]
        public void GraphWithoutAName_IsListedUnderItsFileName()
        {
            Graph(GRAPHS, "0.0-beginning");

            Assert.AreEqual("0.0-beginning", _repository.GetGraphTree().Graphs.Single().Name);
        }

        [Test]
        public void Unsorted_HoldsGraphsOutsideTheGraphsFolder_ButNoAutoSaves()
        {
            Graph(GRAPHS + "/A-Act", "Inside", "Inside");
            Graph(ROOT, "Stray", "Stray");
            Graph(ROOT + "/Temp", "TempGraph", "TempGraph");

            // The project's own graphs are unsorted too, seen from this test's folder.
            var paths = _repository.GetUnsortedGraphs().Select(g => g.Path).Where(p => p.StartsWith(ROOT)).ToList();

            CollectionAssert.AreEqual(new[] { ROOT + "/Stray.asset" }, paths);
        }

        [Test]
        public void MoveGraph_ChangesTheFolder_AndKeepsReferences()
        {
            Graph(GRAPHS, "Intro", "Intro");
            string guid = AssetDatabase.AssetPathToGUID(GRAPHS + "/Intro.asset");

            string moved = _repository.MoveGraph(GRAPHS + "/Intro.asset", GRAPHS + "/A-Act", out _);

            Assert.AreEqual(GRAPHS + "/A-Act/Intro.asset", moved);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(moved));
        }

        [Test]
        public void MoveGraph_NeverOverwrites()
        {
            Graph(GRAPHS, "Intro", "Intro");
            Graph(GRAPHS + "/A-Act", "Intro", "Other");

            Assert.IsNull(_repository.MoveGraph(GRAPHS + "/Intro.asset", GRAPHS + "/A-Act", out string error));

            StringAssert.Contains("already exists", error);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(GRAPHS + "/Intro.asset"));
        }

        [Test]
        public void OpenGraph_ThatWasMoved_IsSavedToItsNewPlace()
        {
            Graph(GRAPHS, "Intro", "Intro");
            var session = new GraphSession(_config);
            session.LoadGraph(GRAPHS + "/Intro.asset");

            string moved = _repository.MoveGraph(GRAPHS + "/Intro.asset", GRAPHS + "/A-Act", out _);
            session.OnGraphMoved(GRAPHS + "/Intro.asset", moved);
            session.MarkDirty();

            Assert.IsTrue(session.Save());
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(GRAPHS + "/Intro.asset"));

            session.Dispose();
        }

        [Test]
        public void ActiveGraph_ColoursItsFolders_AndFocusOpensThem()
        {
            Graph(GRAPHS + "/A-Act/Scene", "Deep", "Deep");
            var bar = new SideToolbar(_config, _repository, _ => { }, () => { }, () => false, () => null);

            bar.SetActiveGraph(GRAPHS + "/A-Act/Scene/Deep.asset");

            var folders = bar.Query<GraphFolderView>().ToList();
            var onPath = folders.Where(f => f.ClassListContains("ds-graph-folder--active-path")).Select(f => f.Key);
            CollectionAssert.AreEquivalent(new[] { GRAPHS + "/A-Act", GRAPHS + "/A-Act/Scene" }, onPath);

            folders.ForEach(folder => folder.SetExpanded(false));
            bar.FocusActiveGraph();

            foreach (GraphFolderView folder in folders)
                Assert.AreEqual(folder.ClassListContains("ds-graph-folder--active-path"), folder.IsExpanded, folder.Key);
        }

        [TestCase("A/B.asset", "A/B.asset", "C/B.asset", "C/B.asset")]
        [TestCase("A/Sub/B.asset", "A", "C", "C/Sub/B.asset")]
        [TestCase("AB/B.asset", "A", "C", "AB/B.asset")]
        public void Relocate_FollowsTheFileAndItsFolders(string path, string from, string to, string expected)
        {
            Assert.AreEqual(expected, GraphRepository.Relocate(path, from, to));
        }

        [TestCase("Intro", "Outro")]
        [TestCase("A name of its own", "A name of its own")]
        public void OpenGraph_Renamed_IsFollowed_AndKeepsANameOfItsOwn(string name, string expected)
        {
            Graph(GRAPHS, "Intro", name);
            var session = new GraphSession(_config);
            session.LoadGraph(GRAPHS + "/Intro.asset");

            AssetDatabase.RenameAsset(GRAPHS + "/Intro.asset", "Outro");
            session.OnGraphMoved(GRAPHS + "/Intro.asset", GRAPHS + "/Outro.asset");

            Assert.AreEqual(GRAPHS + "/Outro.asset", session.CurrentGraphPath);
            Assert.AreEqual(expected, session.CurrentGraphName);
            session.Dispose();
        }

        [Test]
        public void Watcher_ReportsNewAndMovedFiles()
        {
            var changed = new System.Collections.Generic.List<string>();
            var moved = new System.Collections.Generic.List<(string, string)>();
            void OnChanged(System.Collections.Generic.IReadOnlyList<string> paths) => changed.AddRange(paths);
            void OnMoved(System.Collections.Generic.IReadOnlyList<(string from, string to)> moves) => moved.AddRange(moves);

            GraphAssetWatcher.Changed += OnChanged;
            GraphAssetWatcher.Moved += OnMoved;

            try
            {
                Graph(GRAPHS, "New", "New");
                _repository.MoveGraph(GRAPHS + "/New.asset", GRAPHS + "/A-Act", out _);
            }
            finally
            {
                GraphAssetWatcher.Changed -= OnChanged;
                GraphAssetWatcher.Moved -= OnMoved;
            }

            CollectionAssert.Contains(changed, GRAPHS + "/New.asset");
            CollectionAssert.Contains(moved, (GRAPHS + "/New.asset", GRAPHS + "/A-Act/New.asset"));
        }

        [Test]
        public void Search_ShowsOnlyMatches_AndLeavesFoldersAsTheyWere()
        {
            Graph(GRAPHS + "/A-Act/Scene", "Zyxwelcome", "Zyxwelcome");
            Graph(GRAPHS + "/B-Act", "Zyxfarewell", "Zyxfarewell");
            var bar = new SideToolbar(_config, _repository, _ => { }, () => { }, () => false, () => null);

            var folders = bar.Query<GraphFolderView>().ToList();
            folders.ForEach(folder => folder.SetExpanded(false));
            GraphFolderView act = folders.First(f => f.Title == "A-Act");
            GraphFolderView other = folders.First(f => f.Title == "B-Act");

            bar.Search("zyxWEL");

            Assert.IsFalse(act.ClassListContains("ds-graph-list--filtered-out"));
            Assert.IsTrue(other.ClassListContains("ds-graph-list--filtered-out"));
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.Flex, act.Content.style.display.value);
            Assert.IsFalse(act.IsExpanded, "Searching is not remembered.");

            bar.Search("B-Act");
            Assert.IsFalse(other.ClassListContains("ds-graph-list--filtered-out"), "A folder name shows its graphs.");

            bar.Search("");
            Assert.IsFalse(folders.Any(f => f.ClassListContains("ds-graph-list--filtered-out")));
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.None, act.Content.style.display.value);
        }

        [Test]
        public void Toggle_WithChildren_OpensAndClosesEverythingBelow()
        {
            var top = new GraphFolderView("top", "top", "top", null);
            var child = new GraphFolderView("child", "child", "child", null);
            var grandchild = new GraphFolderView("grand", "grand", "grand", null);
            top.Content.Add(child);
            child.Content.Add(grandchild);

            top.Toggle(false);
            Assert.IsTrue(top.IsExpanded);
            Assert.IsFalse(child.IsExpanded || grandchild.IsExpanded);

            top.Toggle(false);
            top.Toggle(true);
            Assert.IsTrue(top.IsExpanded && child.IsExpanded && grandchild.IsExpanded);

            top.Toggle(true);
            Assert.IsFalse(top.IsExpanded || child.IsExpanded || grandchild.IsExpanded);
        }
    }
}
