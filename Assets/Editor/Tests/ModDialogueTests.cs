using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AnimaForge.Dialogues.Editor.Utilities.IO;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class ModDialogueTests
    {
        private const string SAMPLE = "Assets/DialogueSystem/Demo/Mods/PanelDemo.dialogue.json";

        private readonly List<Object> _created = new List<Object>();
        private ModDialogueLibrary _library;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _library = new ModDialogueLibrary();
            _folder = Path.Combine(Application.temporaryCachePath, "ModDialogueTests");
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            _library.Dispose();
            _created.ForEach(Object.DestroyImmediate);
            _created.Clear();
            Directory.Delete(_folder, true);
        }

        private static string Json(string name, string text) =>
            "{\"formatVersion\":1,\"name\":\"" + name + "\",\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"," +
            "\"speaker\":\"Situla\",\"text\":\"" + text + "\"}]}";

        private DialogueGraphAsset Compile(DSDialogueGraphData graph)
        {
            DialogueGraphAsset compiled = new DialogueGraphCompiler().Compile(graph);
            _created.Add(compiled);
            return compiled;
        }

        private static string Describe(DialogueGraphAsset dialogue) =>
            dialogue.Start + " | " + string.Join(" ; ", dialogue.Nodes.Select(n =>
                $"{n.Id},{n.Type},{n.Speaker},{n.Text},{n.Next},{n.Fallback},{n.Group}," +
                string.Join("/", n.OnStart) + "," + string.Join("/", n.OnEnd) + "," +
                string.Join("/", n.Choices.Select(c => $"{c.Text}>{c.Next}?{c.Condition}")))) +
            " | " + string.Join(",", dialogue.Events.Select(e => e.Id + e.UndoOnRewind));

        [Test]
        public void ExportedGraphs_ReadBackTheSame()
        {
            int checkedGraphs = 0;

            foreach (string guid in AssetDatabase.FindAssets("t:DSDialogueGraphData"))
            {
                var graph = AssetDatabase.LoadAssetAtPath<DSDialogueGraphData>(AssetDatabase.GUIDToAssetPath(guid));

                // Unfinished graphs, such as a choice without options, are not valid mods.
                if (graph.Nodes.Count == 0 ||
                    graph.Nodes.Any(n => n.TypeId == NodeTypeIds.CHOICE && n.Choices.Count == 0))
                    continue;

                var errors = new List<string>();
                ModDialogue mod = ModFileFormat.Read(ModFileFormat.Write(graph), "test", errors);

                Assert.IsNotNull(mod, $"{graph.name}: {string.Join(" ", errors)}");
                _created.Add(mod.Graph);
                Assert.AreEqual(Describe(Compile(graph)), Describe(Compile(mod.Graph)), graph.name);
                checkedGraphs++;
            }

            Assert.Greater(checkedGraphs, 10);
        }

        [Test]
        public void SampleMod_IsValid()
        {
            Assert.IsTrue(_library.LoadFile(Path.GetFullPath(SAMPLE)));
            Assert.IsTrue(_library.TryGet("paneldemo", out ModDialogue mod), "Names ignore case.");
            Assert.AreEqual("Greeting", Compile(mod.Graph).Start);
        }

        [TestCase("not json")]
        [TestCase("")]
        [TestCase("{\"formatVersion\":2,\"name\":\"X\",\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"}]}")]
        [TestCase("{\"formatVersion\":1,\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"}]}")]
        [TestCase("{\"formatVersion\":1,\"name\":\"X\",\"nodes\":[]}")]
        [TestCase("{\"formatVersion\":1,\"name\":\"X\",\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"},{\"id\":\"A\",\"type\":\"Text\"}]}")]
        [TestCase("{\"formatVersion\":1,\"name\":\"X\",\"nodes\":[{\"id\":\"A\",\"type\":\"Choice\"}]}")]
        [TestCase("{\"formatVersion\":1,\"name\":\"X\",\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"}],\"connections\":[{\"from\":\"A\",\"to\":\"B\"}]}")]
        [TestCase("{\"formatVersion\":1,\"name\":\"X\",\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"},{\"id\":\"B\",\"type\":\"Text\"}],\"connections\":[{\"from\":\"A\",\"port\":\"onEnd\",\"to\":\"B\"}]}")]
        [TestCase("{\"formatVersion\":1,\"name\":\"X\",\"speakers\":[{\"id\":\"A\",\"color\":\"blue-ish\"}],\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"}]}")]
        public void BrokenFile_IsSkippedWithAWarning(string json)
        {
            LogAssert.Expect(LogType.Warning, new Regex("Skipped 'broken'"));

            Assert.IsFalse(_library.Add(json, "broken"));
            Assert.IsEmpty(_library.Names);
        }

        [Test]
        public void Folder_LoadsInPathOrder_AndTheLaterModWins()
        {
            File.WriteAllText(Path.Combine(_folder, "b_second.dialogue.json"), Json("Quest", "second"));
            File.WriteAllText(Path.Combine(_folder, "a_first.dialogue.json"), Json("Quest", "first"));
            File.WriteAllText(Path.Combine(_folder, "speakers.json"), "{}");
            LogAssert.Expect(LogType.Warning, new Regex("b_second.*overrides.*a_first"));

            _library.LoadFolder(_folder);

            Assert.IsTrue(_library.TryGet("Quest", out ModDialogue mod));
            Assert.AreEqual("second", mod.Graph.Nodes[0].Text);
        }

        [Test]
        public void Play_UsesTheModAndItsSpeakers_OnlyForThatDialogue_AndReportsIt()
        {
            var database = ScriptableObject.CreateInstance<SpeakerDatabase>();
            database.Speakers.Add(new SpeakerDefinition { Id = "Situla", Color = Color.red });
            var config = ScriptableObject.CreateInstance<DialogueViewConfig>();
            _created.Add(database);
            _created.Add(config);

            ModDialogue original = ModFileFormat.Read(
                "{\"formatVersion\":1,\"name\":\"Quest\",\"nodes\":[{\"id\":\"A\",\"type\":\"Text\"," +
                "\"speaker\":\"Situla\",\"text\":\"original\"},{\"id\":\"Reward\",\"type\":\"Event\"}]}",
                "game", new List<string>());
            ModDialogue other = ModFileFormat.Read(Json("Other", "untouched"), "game", new List<string>());
            _created.Add(original.Graph);
            _created.Add(other.Graph);

            var library = new ModDialogueLibrary(database);
            LogAssert.Expect(LogType.Log, new Regex("'mine' overrides the speaker 'Situla'"));
            library.Add(Json("Quest", "modded").Replace("\"nodes\"",
                "\"speakers\":[{\"id\":\"Situla\",\"color\":\"#0000FF\"}],\"nodes\""), "mine");

            var view = new DialogueControllerTests.FakeView();
            var system = new DialogueSystem(view, new DialogueControllerTests.FakeInput(),
                new SpeakerRegistry(database), config, new DialogueControllerTests.FakePreferences(),
                new DialogueControllerTests.FakeAudio(), mods: library);

            try
            {
                LogAssert.Expect(LogType.Log, new Regex("'Quest' is replaced by mine"));
                LogAssert.Expect(LogType.Warning, new Regex("leaves out events.*Reward"));
                system.Play(original.Graph);
                Assert.AreEqual("modded", view.Line.Text);
                Assert.AreEqual(Color.blue, view.Line.Speaker.Color);

                system.Play(other.Graph);
                Assert.AreEqual("untouched", view.Line.Text);
                Assert.AreEqual(Color.red, view.Line.Speaker.Color);
            }
            finally
            {
                system.Dispose();
                library.Dispose();
            }
        }

        [Test]
        public void Export_WritesOneFilePerGraphName()
        {
            ModDialogue mod = ModFileFormat.Read(Json("Quest", "text"), "test", new List<string>());
            _created.Add(mod.Graph);
            LogAssert.Expect(LogType.Warning, new Regex("already used"));

            int written = ModFileExporter.Export(new[] { mod.Graph, mod.Graph }, _folder);

            Assert.AreEqual(1, written);
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "Quest" + ModFileFormat.EXTENSION)));
        }
    }
}
