using LucidNightmares.Duel;

namespace LucidNightmares.Game
{
    /// <summary>Turns duel events into lines for the on-screen log. Hidden cards stay hidden.</summary>
    public static class DuelMessages
    {
        public static string Describe(DuelEvent e, Duel.Duel duel, int viewer, string opponent = "The fiend")
        {
            var mine = e.Player == viewer;
            var who = mine ? "You" : opponent;
            var s = mine ? "" : "s";
            var card = e.Card?.Card.Name;

            switch (e.Type)
            {
                case DuelEventType.TurnStarted: return mine ? "— Your turn —" : $"— {opponent}'s turn —";
                case DuelEventType.CardDrawn: return mine ? $"You draw {card}." : $"{opponent} draws.";
                case DuelEventType.CreatureSummoned: return $"{who} summon{s} {card}.";
                case DuelEventType.CreatureSacrificed: return $"{who} sacrifice{s} {card}.";
                case DuelEventType.SpellCast: return $"{who} cast{s} {card}.";
                case DuelEventType.CardSet:
                    if (mine) return $"You place {card}.";
                    return e.Card.Card.Type == CardType.Trap ? $"{opponent} sets a trap." : $"{opponent} places {card}.";
                case DuelEventType.TrapFired: return $"Trap! {card}.";
                case DuelEventType.StanceChanged: return $"{card} changes to {(Stance)e.Amount}.";
                case DuelEventType.AttackDeclared:
                    return e.TargetId == 0 ? $"{card} attacks directly." : $"{card} attacks.";
                case DuelEventType.AttackCancelled: return "The attack is stopped.";
                case DuelEventType.SanityChanged:
                    var verb = e.Amount < 0 ? "lose" : "regain";
                    return $"{who} {verb}{s} {System.Math.Abs(e.Amount)} Sanity.";
                case DuelEventType.CreatureDestroyed: return $"{card} is destroyed.";
                case DuelEventType.ReturnedToHand: return $"{card} returns to hand.";
                case DuelEventType.CardDiscarded: return $"{who} discard{s} {card}.";
                case DuelEventType.ControlChanged:
                    return e.Amount == 1 ? $"{card} goes back." : $"{who} take{s} {card}.";
                case DuelEventType.CreatureSaved: return $"{card} is saved from destruction.";
                case DuelEventType.CardLost: return $"{who} lose{s} {card} from the top of the deck.";
                default: return null;
            }
        }
    }
}
