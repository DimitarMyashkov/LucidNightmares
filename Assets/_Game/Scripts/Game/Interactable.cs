using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Anything the player can use by standing next to it and pressing Interact.</summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("Shown next to the key hint, for example \"Look\" or \"Talk\".")]
        public string prompt = "Look";

        public abstract void Interact(PlayerInteractor player);
    }
}
