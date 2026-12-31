using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimaForge.Dialogues.Runtime.Samples
{
    /// <summary>
    /// A view that writes into the Console, to try <see cref="DialogueBootstrap"/> without any UI.
    /// Temporary, until the real views replace it.
    /// </summary>
    public class ConsoleDialogueView : MonoBehaviour, IDialogueView
    {
#pragma warning disable 67 // the Console cannot be clicked
        public event Action AdvanceRequested;
        public event Action<int> ChoiceSelected;
#pragma warning restore 67

        public void Show() => Log("start (wheel down: next, wheel up: back, 1-9: choose)");

        public void Hide() => Log("end");

        public int ShowLine(DialogueLine line)
        {
            Log($"{line.Speaker.DisplayName}: {line.Text}");
            return line.Text.Length;
        }

        public void SetVisibleCharacters(int count) { }

        public void ShowChoices(IReadOnlyList<string> choices)
        {
            for (int i = 0; i < choices.Count; i++)
                Log($"  {i + 1}. {choices[i]}");
        }

        public void HideChoices() { }

        public void ShowAnswer(DialogueLine answer) => Log($"{answer.Speaker.DisplayName} chose: {answer.Text}");

        public void RemoveFrom(int stepIndex, DialogueLine remaining) => Log("rewound");

        public bool CanScrollText(bool down) => false;

        private static void Log(string message) => Debug.Log($"[Dialogue] {message}");
    }
}
