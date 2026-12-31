using AnimaForge.Dialogues.Editor.Data.Config;
using AnimaForge.Dialogues.Editor.Elements.Nodes;
using AnimaForge.Dialogues.Editor.UI;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class SpeakerTests
    {
        private SpeakerDatabase _database;

        [SetUp]
        public void SetUp()
        {
            _database = ScriptableObject.CreateInstance<SpeakerDatabase>();
            _database.DefaultColor = Color.gray;
            _database.Speakers.Add(new SpeakerDefinition { Id = "Mira", Color = Color.cyan });
            _database.Speakers.Add(new SpeakerDefinition
                { Id = "Hero", DisplayName = "You", Color = Color.clear, Side = SpeakerSide.Right, IsPlayer = true });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_database);

        [Test]
        public void Resolve_KnownSpeaker_IgnoresCaseAndSpaces()
        {
            SpeakerDefinition speaker = new SpeakerRegistry(_database).Resolve("  mira ");

            Assert.AreEqual("Mira", speaker.DisplayName);
            Assert.AreEqual(Color.cyan, speaker.Color);
        }

        [Test]
        public void Resolve_UnknownSpeaker_GetsDefaultColorOnTheLeft()
        {
            SpeakerDefinition speaker = new SpeakerRegistry(_database).Resolve("Stranger");

            Assert.AreEqual("Stranger", speaker.DisplayName);
            Assert.AreEqual(Color.gray, speaker.Color);
            Assert.AreEqual(SpeakerSide.Left, speaker.Side);
            Assert.IsFalse(speaker.IsPlayer);
        }

        [Test]
        public void Player_IsTheMarkedSpeaker_AndTransparentColorMeansDefault()
        {
            SpeakerDefinition player = new SpeakerRegistry(_database).Player;

            Assert.AreEqual("You", player.DisplayName);
            Assert.AreEqual(SpeakerSide.Right, player.Side);
            Assert.AreEqual(Color.gray, player.Color);
        }

        [Test]
        public void Registry_WithoutDatabase_StillResolves()
        {
            var registry = new SpeakerRegistry();

            Assert.IsNull(registry.Player);
            Assert.IsEmpty(registry.Resolve(null).DisplayName);
            Assert.AreEqual(Color.white, registry.Resolve("Mira").Color);
        }

        [TestCase("Mira", true)]
        [TestCase(" mira ", true)]
        [TestCase("Stranger", false)]
        [TestCase("", false)]
        public void SpeakerField_IsMarkedOnlyForPresetNames(string name, bool isPreset)
        {
            NodeBase node = NodeRegistry.Create(NodeTypeIds.TEXT);
            node.Initialize(null, Vector2.zero);
            node.Draw();

            var data = new NodeData("N", NodeTypeIds.TEXT, Vector2.zero);
            data.SetSpeaker(name);
            node.ApplyData(data);
            node.RefreshSpeakerPreset(_database);

            TextField field = node.Q<TextField>(className: "ds-node__speaker-textfield");

            Assert.AreEqual(isPreset, field.ClassListContains("ds-node__speaker-textfield--preset"));

            Button arrow = node.Q<Button>(className: "ds-node__speaker-button");
            if (isPreset)
                Assert.AreEqual(Color.cyan, arrow.style.color.value);
            else
                Assert.AreEqual(StyleKeyword.Null, arrow.style.color.keyword);

            StringAssert.Contains(isPreset ? "is a preset speaker" : "Type any name", field.tooltip);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SpeakerField_WithoutDatabase_LooksUnmarked(bool databaseWasDeleted)
        {
            NodeBase node = NodeRegistry.Create(NodeTypeIds.TEXT);
            node.Initialize(null, Vector2.zero);
            node.Draw();

            var data = new NodeData("N", NodeTypeIds.TEXT, Vector2.zero);
            data.SetSpeaker("Mira");
            node.ApplyData(data);
            node.RefreshSpeakerPreset(_database);

            SpeakerDatabase missing = null;

            if (databaseWasDeleted)
            {
                // Unity keeps a destroyed object as a "fake null" reference, like the config after a delete.
                missing = ScriptableObject.CreateInstance<SpeakerDatabase>();
                Object.DestroyImmediate(missing);
            }

            node.RefreshSpeakerPreset(missing);

            TextField field = node.Q<TextField>(className: "ds-node__speaker-textfield");
            Button arrow = node.Q<Button>(className: "ds-node__speaker-button");

            Assert.IsFalse(field.ClassListContains("ds-node__speaker-textfield--preset"));
            Assert.AreEqual(StyleKeyword.Null, arrow.style.color.keyword);
            StringAssert.Contains("create a Speaker Database", field.tooltip);
            Assert.AreEqual("Mira", node.ToData().Speaker, "The name itself is kept.");
        }

        [Test]
        public void SpeakerField_FollowsDatabaseEdits_WhileOnScreen()
        {
            DSEditorConfig config = DSEditorConfigProvider.GetConfig();
            SpeakerDatabase previous = config.SpeakerDatabase;
            config.SpeakerDatabase = _database; // in memory only, restored below

            var window = ScriptableObject.CreateInstance<EditorWindow>();

            try
            {
                window.Show();

                NodeBase node = NodeRegistry.Create(NodeTypeIds.TEXT);
                node.Initialize(null, Vector2.zero);
                node.Draw();

                var data = new NodeData("N", NodeTypeIds.TEXT, Vector2.zero);
                data.SetSpeaker("Newcomer");
                node.ApplyData(data);
                window.rootVisualElement.Add(node);

                TextField field = node.Q<TextField>(className: "ds-node__speaker-textfield");
                Assert.IsFalse(field.ClassListContains("ds-node__speaker-textfield--preset"));

                _database.Speakers.Add(new SpeakerDefinition { Id = "Newcomer" });
                SpeakerDatabase.NotifyEdited();
                Assert.IsTrue(field.ClassListContains("ds-node__speaker-textfield--preset"));

                node.RemoveFromHierarchy();
                _database.Speakers.RemoveAll(s => s.Id == "Newcomer");
                SpeakerDatabase.NotifyEdited();
                Assert.IsTrue(field.ClassListContains("ds-node__speaker-textfield--preset"), "No longer listening.");
            }
            finally
            {
                window.Close();
                config.SpeakerDatabase = previous;
            }
        }

        [Test]
        public void FindExistingDatabase_FindsADatabaseOutsideTheDefaultPath()
        {
            const string folder = "Assets/__SpeakerDatabaseTests";

            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets", "__SpeakerDatabaseTests");

            try
            {
                var moved = ScriptableObject.CreateInstance<SpeakerDatabase>();
                AssetDatabase.CreateAsset(moved, folder + "/Renamed.asset");

                // The project may hold other databases, which also count as found.
                LogAssert.ignoreFailingMessages = true;

                Assert.IsNotNull(SpeakerMenu.FindExistingDatabase(folder + "/NothingHere.asset"));
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void ChoiceNode_HasNoSpeaker_AndDropsASavedOne()
        {
            var data = new NodeData("N", NodeTypeIds.CHOICE, Vector2.zero);
            data.SetSpeaker("Mira");

            NodeBase node = NodeRegistry.Create(NodeTypeIds.CHOICE);
            node.Initialize(null, Vector2.zero);
            node.Draw();
            node.ApplyData(data);

            Assert.IsNull(node.Q<TextField>(className: "ds-node__speaker-textfield"));
            Assert.IsEmpty(node.ToData().Speaker);

            // A graph saved earlier is compiled the same way without opening it.
            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize("ChoiceGraph");
            graph.AddNode(data);

            DialogueGraphAsset compiled = new DialogueGraphCompiler().Compile(graph);

            Assert.IsEmpty(compiled.Nodes[0].Speaker);

            Object.DestroyImmediate(compiled);
            Object.DestroyImmediate(graph);
        }

        [Test]
        public void Resolve_KeepsThePortrait()
        {
            var texture = new Texture2D(2, 2);
            var portrait = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            _database.Speakers[0].Portrait = portrait;

            Assert.AreSame(portrait, new SpeakerRegistry(_database).Resolve("Mira").Portrait);
            Assert.IsNull(new SpeakerRegistry(_database).Resolve("Stranger").Portrait);

            Object.DestroyImmediate(portrait);
            Object.DestroyImmediate(texture);
        }

        [TestCase(NodeTypeIds.TEXT)]
        public void Speaker_SurvivesNodeRoundTripCloneAndCompile(string typeId)
        {
            var data = new NodeData("N", typeId, Vector2.zero);
            data.SetSpeaker("Mira");

            NodeBase node = NodeRegistry.Create(typeId);
            node.Initialize(null, Vector2.zero);
            node.Draw();
            node.ApplyData(data);

            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize("SpeakerGraph");
            NodeData saved = node.ToData().Clone();
            saved.SetId("N"); // the graph view assigns ids, and there is none here
            graph.AddNode(saved);

            DialogueGraphAsset compiled = new DialogueGraphCompiler().Compile(graph);

            Assert.AreEqual("Mira", compiled.Nodes[0].Speaker);

            Object.DestroyImmediate(compiled);
            Object.DestroyImmediate(graph);
        }
    }
}
