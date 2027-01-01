using System.Linq;
using AnimaForge.Dialogues.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class DialogueInputConfigTests
    {
        private static DialogueInputConfig Shipped =>
            AssetDatabase.LoadAssetAtPath<DialogueInputConfig>("Packages/com.animaforge.dialogues/Runtime/Input/DialogueInputConfig.asset");

        private static string[] Paths(InputActionReference reference) =>
            reference.action.bindings.Select(binding => binding.path).ToArray();

        [Test]
        public void ShippedConfig_BindsAdvanceScrollAndNineChoices()
        {
            DialogueInputConfig config = Shipped;

            CollectionAssert.AreEquivalent(
                new[] { "<Keyboard>/space", "<Keyboard>/enter", "<Keyboard>/numpadEnter" }, Paths(config.Advance));
            CollectionAssert.AreEqual(new[] { "<Mouse>/scroll/y" }, Paths(config.Scroll));
            CollectionAssert.AreEquivalent(new[] { "<Keyboard>/leftCtrl", "<Keyboard>/rightCtrl" }, Paths(config.Skip));
            Assert.AreEqual(9, config.Choices.Length);

            for (int i = 0; i < 9; i++)
                CollectionAssert.Contains(Paths(config.Choices[i]), $"<Keyboard>/{i + 1}");
        }

        [Test]
        public void Input_EnablesItsActions_AndDisablesThemWhenDisposed()
        {
            InputAction advance = Shipped.Advance.action;
            Assume.That(advance.enabled, Is.False);

            var input = new InputSystemDialogueInput(Shipped);
            Assert.IsTrue(advance.enabled);

            input.Dispose();
            Assert.IsFalse(advance.enabled);
        }

        [Test]
        public void Input_WithoutConfig_ReportsNothing()
        {
            using var input = new InputSystemDialogueInput(null);

            Assert.IsFalse(input.Advance || input.WheelAdvance || input.Rewind);
            Assert.AreEqual(-1, input.ChoiceIndex);
        }
    }
}
