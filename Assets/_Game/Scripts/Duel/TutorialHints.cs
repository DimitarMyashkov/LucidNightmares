using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>One line of advice for the first duel, based on what is possible right now.</summary>
    public static class TutorialHints
    {
        /// <param name="player">The duelist being taught.</param>
        /// <param name="selected">The card in hand the player has clicked, or null.</param>
        /// <param name="picking">True while a sacrifice or a target still has to be clicked.</param>
        /// <param name="pickingZone">True while the player still has to click a zone.</param>
        public static string For(Duel duel, int player, CardDefinition selected, bool picking,
            bool pickingZone = false)
        {
            if (duel.IsOver) return "";
            if (duel.ActivePlayer != player) return "Your opponent is playing. The log on the right says what happens.";
            if (pickingZone) return "Now click a glowing zone to choose where the card goes.";
            if (picking) return "Now click the glowing creature you want to sacrifice or target.";
            if (duel.Phase == DuelPhase.End) return "You hold too many cards. Click one to discard it.";

            var legal = duel.LegalActions();
            if (duel.Phase == DuelPhase.Battle)
            {
                return legal.Any(a => a.Type == ActionType.Attack)
                    ? "Click your creature, then an enemy creature. If there is none, press Attack directly above yours."
                    : "No attacks left. Press Main phase 2 to keep playing cards, or End turn.";
            }

            if (selected != null)
            {
                switch (selected.Type)
                {
                    case CardType.Creature:
                        return "Summon it in Attack to fight, or in Guard to block. Level 4 and up need sacrifices.";
                    case CardType.Spell: return "Press Cast to use this spell now.";
                    case CardType.Trap: return "Press Place. A trap waits face down and fires during your opponent's turn.";
                    default: return "Press Place. A Lingering Spell stays on the board and keeps working.";
                }
            }

            var goal = duel.TurnNumber <= 2 ? "Bring your opponent's Sanity to 0. " : "";
            if (legal.Any(a => a.Type == ActionType.Summon))
                return goal + "Click a creature in your hand. You may summon one each turn.";
            if (legal.Any(a => a.Type == ActionType.EnterBattle))
                return goal + "Press Battle to attack with your creatures.";
            if (legal.Any(a => a.Type == ActionType.CastSpell || a.Type == ActionType.SetCard))
                return goal + "You can still use spells and traps, or press End turn.";
            return goal + "Press End turn.";
        }
    }
}
