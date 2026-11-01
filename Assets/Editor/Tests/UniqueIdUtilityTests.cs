using System.Collections.Generic;
using AnimaForge.Dialogues.Editor.Utilities.Naming;
using NUnit.Framework;

namespace AnimaForge.Dialogues.Tests.Editor
{
    [TestFixture]
    public class UniqueIdUtilityTests
    {
        [Test]
        public void MakeUnique_FreeName_IsReturnedUnchanged()
        {
            string result = UniqueIdUtility.MakeUnique("Something", id => false);

            Assert.AreEqual("Something", result);
        }

        [Test]
        public void MakeUnique_TakenName_AddsSuffixOne()
        {
            var used = new HashSet<string> { "Something" };

            Assert.AreEqual("Something_1", UniqueIdUtility.MakeUnique("Something", used.Contains));
        }

        [Test]
        public void MakeUnique_TakenSuffixedName_IncrementsSuffix()
        {
            var used = new HashSet<string> { "Something", "Something_1" };

            Assert.AreEqual("Something_2", UniqueIdUtility.MakeUnique("Something_1", used.Contains));
            Assert.AreEqual("Something_2", UniqueIdUtility.MakeUnique("Something", used.Contains));
        }

        [Test]
        public void MakeUnique_SuffixedNameWhileBaseIsFree_StaysUnchanged()
        {
            var used = new HashSet<string>();

            Assert.AreEqual("Something_1", UniqueIdUtility.MakeUnique("Something_1", used.Contains));
        }

        [Test]
        public void MakeUnique_SkipsGapsInTheMiddle()
        {
            var used = new HashSet<string> { "Something_5", "Something_6" };

            Assert.AreEqual("Something_7", UniqueIdUtility.MakeUnique("Something_5", used.Contains));
        }

        [Test]
        public void Generate_ContainsTypeAndIsUnique()
        {
            string first = UniqueIdUtility.Generate("Text");
            string second = UniqueIdUtility.Generate("Text");

            StringAssert.StartsWith("Text_", first);
            Assert.AreEqual("Text_".Length + 6, first.Length);
            Assert.AreNotEqual(first, second);
        }

        [TestCase("Hello World", "Hello_World")]
        [TestCase("  Greeting  ", "Greeting")]
        [TestCase("a/b\\c:d", "abcd")]
        [TestCase("Keep_this-id1", "Keep_this-id1")]
        [TestCase("   ", "")]
        [TestCase(null, "")]
        public void Sanitize_ProducesReadableId(string input, string expected)
        {
            Assert.AreEqual(expected, UniqueIdUtility.Sanitize(input));
        }
    }
}
