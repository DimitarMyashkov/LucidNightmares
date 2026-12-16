namespace LucidNightmares.Game
{
    /// <summary>The bed (or the seat at the table) that ends the day and starts the duels.</summary>
    public class NightGate : Interactable
    {
        public string knot;

        public override void Interact(PlayerInteractor player) => player.dialogue.Play(knot, GameSession.BeginNight);
    }
}
