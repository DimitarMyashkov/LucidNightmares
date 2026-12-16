using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Moves the player to another room, optionally only when they carry an item.</summary>
    public class Door : Interactable
    {
        public Transform destination;
        [Tooltip("Leave empty for an unlocked door.")] public string requiredItem;
        public string lockedKnot;

        public override void Interact(PlayerInteractor player)
        {
            if (!string.IsNullOrEmpty(requiredItem) && !player.Inventory.Has(requiredItem))
            {
                player.dialogue.StartDialogue(lockedKnot);
                return;
            }
            AudioManager.Play(Sfx.Door);
            player.Teleport(destination.position);
        }
    }
}
