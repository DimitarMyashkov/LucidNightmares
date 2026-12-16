namespace LucidNightmares.Game
{
    /// <summary>The object where the player changes their deck.</summary>
    public class DeckDesk : Interactable
    {
        public DeckEditorScreen editor;

        public override void Interact(PlayerInteractor player) => editor.Open();
    }
}
