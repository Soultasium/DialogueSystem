using System;
using System.Text;
using System.Text.RegularExpressions;

namespace AnimaForge.Dialogues.Editor.Utilities.Naming
{
    /// <summary>
    /// Generates and uniquifies node IDs using the Unity-style <c>Name</c>, <c>Name_1</c>, <c>Name_2</c> scheme.
    /// </summary>
    public static class UniqueIdUtility
    {
        private const int GENERATED_SUFFIX_LENGTH = 6;
        private static readonly Regex NumericSuffix = new Regex(@"^(?<base>.+)_(?<number>\d+)$", RegexOptions.Compiled);

        /// <summary>
        /// Creates an ID such as <c>Text_a3f9c2</c> from a node type id.
        /// </summary>
        public static string Generate(string typeId)
        {
            string suffix = Guid.NewGuid().ToString("N").Substring(0, GENERATED_SUFFIX_LENGTH);
            return $"{typeId}_{suffix}";
        }

        /// <summary>
        /// Returns <paramref name="desired"/> if it is free. Otherwise adds or increments a numeric suffix:
        /// <c>Something</c> becomes <c>Something_1</c>, <c>Something_1</c> becomes <c>Something_2</c>.
        /// </summary>
        public static string MakeUnique(string desired, Func<string, bool> exists)
        {
            if (string.IsNullOrEmpty(desired) || !exists(desired))
                return desired;

            string baseName = desired;
            int next = 1;

            Match match = NumericSuffix.Match(desired);
            if (match.Success && int.TryParse(match.Groups["number"].Value, out int number))
            {
                baseName = match.Groups["base"].Value;
                next = number + 1;
            }

            string candidate = $"{baseName}_{next}";
            while (exists(candidate))
            {
                next++;
                candidate = $"{baseName}_{next}";
            }

            return candidate;
        }

        /// <summary>
        /// Makes user input safe to use as a readable ID: whitespace becomes '_', and only letters,
        /// digits, '_' and '-' are kept. Returns an empty string when nothing usable is left.
        /// </summary>
        public static string Sanitize(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            StringBuilder builder = new StringBuilder(input.Length);

            foreach (char character in input.Trim())
            {
                if (char.IsWhiteSpace(character))
                    builder.Append('_');
                else if (char.IsLetterOrDigit(character) || character == '_' || character == '-')
                    builder.Append(character);
            }

            return builder.ToString();
        }
    }
}
