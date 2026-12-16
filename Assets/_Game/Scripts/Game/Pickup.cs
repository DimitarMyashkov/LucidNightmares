namespace LucidNightmares.Game
{
    /// <summary>An item that goes into the inventory and disappears from the room.</summary>
    public class Pickup : Interactable
    {
        public string itemId;
        public string knot;

        public override void Interact(PlayerInteractor player)
        {
            player.Inventory.Add(itemId);
            gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(knot)) player.dialogue.StartDialogue(knot);
        }
    }
}
