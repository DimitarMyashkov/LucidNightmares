namespace LucidNightmares.Game
{
    /// <summary>An item that goes into the inventory and disappears from the room.</summary>
    public class Pickup : Interactable
    {
        public string itemId;
        public string knot;

        private void Start()
        {
            // Already taken before this scene was loaded again.
            if (GameSession.Active && GameSession.Progress.Data.items.Contains(itemId)) gameObject.SetActive(false);
        }

        public override void Interact(PlayerInteractor player)
        {
            player.Inventory.Add(itemId);
            GameSession.Save();
            AudioManager.Play(Sfx.Pickup);
            gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(knot)) player.dialogue.StartDialogue(knot);
        }
    }
}
