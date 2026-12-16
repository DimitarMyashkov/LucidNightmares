using UnityEngine;
using UnityEngine.InputSystem;

namespace LucidNightmares.Game
{
    /// <summary>Keyboard control of dialogue in scenes without a walking character.</summary>
    [RequireComponent(typeof(DialogueBox))]
    public class DialogueInput : MonoBehaviour
    {
        private DialogueBox _dialogue;

        private void Awake() => _dialogue = GetComponent<DialogueBox>();

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !_dialogue.IsOpen || Modal.IsOpen) return;

            if (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) _dialogue.Advance();
            else if (keyboard.digit1Key.wasPressedThisFrame) _dialogue.Choose(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) _dialogue.Choose(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) _dialogue.Choose(2);
        }
    }
}
