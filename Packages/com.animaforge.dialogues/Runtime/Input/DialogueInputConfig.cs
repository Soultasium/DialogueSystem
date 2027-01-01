using UnityEngine;
using UnityEngine.InputSystem;

namespace AnimaForge.Dialogues.Runtime
{
    /// <summary>
    /// Which input actions control a dialogue. Rebind them in the .inputactions asset, or point to your own
    /// actions. An empty reference turns that shortcut off; clicking the view always works.
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueInputConfig", menuName = "Dialogue System/Input Config", order = 60)]
    public class DialogueInputConfig : ScriptableObject
    {
        [Tooltip("Button: goes on.")]
        public InputActionReference Advance;

        [Tooltip("Button, held: skips through lines until a choice.")]
        public InputActionReference Skip;

        [Tooltip("Axis: below zero goes on, above zero rewinds. Overflowing text under the pointer takes it first.")]
        public InputActionReference Scroll;

        [Tooltip("Buttons: the first picks the first choice, and so on.")]
        public InputActionReference[] Choices = new InputActionReference[0];
    }
}
