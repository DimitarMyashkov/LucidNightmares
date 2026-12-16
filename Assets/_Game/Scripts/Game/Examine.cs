using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Looking at an object or talking to someone: plays one Ink knot.</summary>
    public class Examine : Interactable
    {
        [Tooltip("The name of the knot in the Ink file.")]
        public string knot;

        public override void Interact(PlayerInteractor player) => player.dialogue.StartDialogue(knot);
    }
}
