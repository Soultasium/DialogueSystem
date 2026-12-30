using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Runtime;
using AnimaForge.Dialogues.Runtime.Data;
using NUnit.Framework;
using UnityEngine;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class DialogueRunnerTests
    {
        private DialogueGraphAsset _dialogue;
        private DialogueRunner _runner;

        // What the runner raised, in order: "+id" event, "-id" reverted event, "text:Node", "choices", "end".
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _dialogue = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            _log = new List<string>();

            _runner = new DialogueRunner();
            _runner.OnDialogueEvent += e => _log.Add("+" + e.Id);
            _runner.OnDialogueEventReverted += e => _log.Add("-" + e.Id);
            _runner.OnDialogueText += (id, _) => _log.Add("text:" + id);
            _runner.OnChoicesPresented += _ => _log.Add("choices");
            _runner.OnDialogueEnded += () => _log.Add("end");
        }

        [TearDown]
        public void TearDown()
        {
            _runner.Dispose();
            Object.DestroyImmediate(_dialogue);
        }

        #region Helpers

        private DialogueNodeEntry Text(string id, string next = null, string onStart = null, string onEnd = null) =>
            Add(new DialogueNodeEntry { Id = id, Type = NodeTypeIds.TEXT, Next = next }, onStart, onEnd);

        private DialogueNodeEntry Choice(string id, string fallback, string onStart, string onEnd, params string[] targets)
        {
            var node = new DialogueNodeEntry { Id = id, Type = NodeTypeIds.CHOICE, Fallback = fallback };
            node.Choices.AddRange(targets.Select(t => new DialogueChoiceEntry { Text = t, Next = t }));
            return Add(node, onStart, onEnd);
        }

        // Events are given as comma separated ids.
        private DialogueNodeEntry Add(DialogueNodeEntry node, string onStart, string onEnd)
        {
            AddEvents(node.OnStart, onStart);
            AddEvents(node.OnEnd, onEnd);
            _dialogue.Nodes.Add(node);
            return node;
        }

        private void AddEvents(List<string> slot, string ids)
        {
            if (ids == null)
                return;

            foreach (string id in ids.Split(','))
            {
                slot.Add(id);

                if (_dialogue.GetEvent(id) == null)
                    _dialogue.Events.Add(new DialogueEventBase { Id = id, UndoOnRewind = true });
            }
        }

        private void Play()
        {
            _runner.LoadDialogue(_dialogue);
            _runner.StartDialogue();
        }

        private void AssertLog(params string[] expected)
        {
            CollectionAssert.AreEqual(expected, _log);
            _log.Clear();
        }

        #endregion

        [Test]
        public void Continue_FiresStartAndEndEventsInOrder_AndEnds()
        {
            Text("A", "B", "a1,a2", "a3");
            Text("B", null, "b1");
            Play();
            AssertLog("+a1", "+a2", "text:A");

            _runner.Continue();
            AssertLog("+a3", "+b1", "text:B");

            _runner.Continue();
            AssertLog("end");
            Assert.IsFalse(_runner.IsRunning);
        }

        [Test]
        public void Rewind_RevertsEventsInReverseOrder_WithoutFiringThemAgain()
        {
            Text("A", "B", "a1,a2", "a3,a4");
            Text("B", null, "b1");
            Play();
            _runner.Continue();
            _log.Clear();

            Assert.IsTrue(_runner.Rewind());

            AssertLog("-b1", "-a4", "-a3", "text:A");
            Assert.AreEqual("A", _runner.CurrentNode.Id);
            Assert.AreEqual(0, _runner.StepIndex);

            _runner.Continue();
            AssertLog("+a3", "+a4", "+b1", "text:B");
        }

        [Test]
        public void Rewind_OnTheFirstLine_DoesNothing()
        {
            Text("A", null, "a1");
            Play();
            _log.Clear();

            Assert.IsFalse(_runner.CanRewind);
            Assert.IsFalse(_runner.Rewind());
            AssertLog();
            Assert.IsTrue(_runner.IsRunning);
        }

        [Test]
        public void Rewind_ReturnsToAChoice_SoAnotherCanBePicked()
        {
            Text("A", "C");
            Choice("C", null, "c1", "c2", "X", "Y");
            Text("X");
            Text("Y");
            Play();
            _runner.Continue();
            _runner.MakeChoice(0);
            _log.Clear();

            _runner.Rewind();
            AssertLog("-c2", "choices");

            _runner.MakeChoice(1);
            AssertLog("+c2", "text:Y");
        }

        [Test]
        public void Rewind_RevertsNodesPassedThroughAutomatically()
        {
            Text("A", "Empty", onEnd: "a1");
            Choice("Empty", "B", "f1", "f2");
            Text("B", null, "b1");
            Play();
            _runner.Continue();
            AssertLog("text:A", "+a1", "+f1", "+f2", "+b1", "text:B");

            _runner.Rewind();

            AssertLog("-b1", "-f2", "-f1", "-a1", "text:A");
            Assert.IsFalse(_runner.CanRewind);
        }

        [Test]
        public void Rewind_RestoresVariables()
        {
            Text("A", "B", onEnd: "gain");
            Text("B");
            _runner.OnDialogueEvent += _ => _runner.SetVariable("gold", 10);
            _runner.OnDialogueEventReverted += _ => _runner.SetVariable("gold", -1);
            _runner.SetVariable("gold", 1);
            Play();
            _runner.Continue();
            _runner.SetVariable("added", true);

            _runner.Rewind();

            Assert.AreEqual(1, _runner.GetVariable<int>("gold"), "The stored value wins over the revert handler.");
            Assert.IsFalse(_runner.GetVariable("added", false));
        }

        private void MakePermanent(string id) => _dialogue.GetEvent(id).UndoOnRewind = false;

        [Test]
        public void Rewind_PermanentEvent_IsNeitherRevertedNorRepeated()
        {
            Text("A", "B", onEnd: "reward,music");
            Text("B", null, "background");
            MakePermanent("reward");
            Play();
            _runner.Continue();
            _log.Clear();

            _runner.Rewind();
            AssertLog("-background", "-music", "text:A");

            _runner.Continue();
            AssertLog("+music", "+background", "text:B");

            // Still done after a second round.
            _runner.Rewind();
            _runner.Continue();
            AssertLog("-background", "-music", "text:A", "+music", "+background", "text:B");
        }

        [Test]
        public void Continue_InALoop_RepeatsPermanentEvents()
        {
            Text("A", "A", "coin");
            MakePermanent("coin");
            Play();
            _runner.Continue();

            AssertLog("+coin", "text:A", "+coin", "text:A");
        }

        [Test]
        public void Rewind_KeepsVariablesSetByPermanentEvents()
        {
            Text("A", "B", onEnd: "reward");
            Text("B");
            MakePermanent("reward");
            _runner.OnDialogueEvent += _ => _runner.SetVariable("gold", 10);
            _runner.SetVariable("gold", 1);
            Play();
            _runner.Continue();

            _runner.Rewind();

            Assert.AreEqual(10, _runner.GetVariable<int>("gold"));
        }

        [Test]
        public void Rewind_AfterTheDialogueEnded_DoesNothing()
        {
            Text("A", "B");
            Text("B");
            Play();
            _runner.Continue();
            _runner.Continue();

            Assert.IsFalse(_runner.Rewind());
            Assert.IsNull(_runner.CurrentNode);
        }

        [Test]
        public void StopDialogue_FromAnEventHandler_PresentsNothingMore()
        {
            Text("A", "B", onStart: "stop");
            Text("B");
            _runner.OnDialogueEvent += _ => _runner.StopDialogue();

            Play();

            AssertLog("+stop", "end");
            Assert.IsFalse(_runner.IsRunning);
        }

        [Test]
        public void LoadDialogue_CompilesGraphData()
        {
            var graph = ScriptableObject.CreateInstance<DSDialogueGraphData>();
            graph.Initialize("RunnerGraph");
            graph.AddNode(new NodeData("Hello", NodeTypeIds.TEXT, Vector2.zero));

            _runner.LoadDialogue(graph);
            _runner.StartDialogue();

            AssertLog("text:Hello");
            Object.DestroyImmediate(graph);
        }
    }
}
