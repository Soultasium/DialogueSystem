using System;
using System.Collections.Generic;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// What the <see cref="DialogueController"/> needs from a presentation. A view draws and reports clicks;
    /// it decides nothing.
    /// </summary>
    public interface IDialogueView
    {
        /// <summary>The player clicked to go on.</summary>
        event Action AdvanceRequested;

        /// <summary>The player clicked a choice. The argument is its index in <see cref="ShowChoices"/>.</summary>
        event Action<int> ChoiceSelected;

        void Show();
        void Hide();

        /// <summary>
        /// True while the view is still appearing. Lines do not type and input is ignored meanwhile.
        /// </summary>
        bool IsOpening { get; }

        /// <summary>
        /// Show a line with no characters visible yet. Returns how many characters there are to reveal.
        /// </summary>
        int ShowLine(DialogueLine line);

        void SetVisibleCharacters(int count);

        /// <summary>
        /// Ask the player to pick. It is a turn of its own, spoken by <paramref name="speaker"/>: a view with room
        /// for only one turn replaces the previous line.
        /// </summary>
        void ShowChoices(SpeakerDefinition speaker, IReadOnlyList<string> choices);
        void HideChoices();

        /// <summary>A choice was picked. Views that keep a history add it, others ignore it.</summary>
        void ShowAnswer(DialogueLine answer);

        /// <summary>
        /// The dialogue was rewound: drop everything shown at or after <paramref name="stepIndex"/>.
        /// <paramref name="remaining"/> is the last line said before it, or null. The line or the choices of the
        /// step itself are shown again right after this call.
        /// </summary>
        void RemoveFrom(int stepIndex, DialogueLine remaining);

        /// <summary>
        /// Whether overflowing text can still scroll that way. While it can, the mouse wheel scrolls it instead
        /// of advancing or rewinding.
        /// </summary>
        bool CanScrollText(bool down);

        /// <summary>
        /// Told when a dialogue starts whether the player may rewind it, for a view that would otherwise use the
        /// mouse wheel itself.
        /// </summary>
        void SetRewindAvailable(bool available);

        /// <summary>
        /// If text is still hidden below, scroll to its end and return true. The player sees all of it before
        /// the dialogue goes on.
        /// </summary>
        bool TryScrollToEnd();
    }
}
