using System;
using System.Collections.Generic;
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
            var me = duel.Players[player];
            if (duel.Phase == DuelPhase.End)
                return $"You can keep {me.Rules.HandLimit} cards. Click one to discard it.";

            var legal = duel.LegalActions();
            if (duel.Phase == DuelPhase.Battle) return InBattle(duel, player, legal);
            if (selected != null) return AboutCard(duel, me, selected);

            var goal = duel.TurnNumber <= 2
                ? "Bring your opponent's Sanity to 0. Running out of cards also loses. "
                : duel.Phase == DuelPhase.SecondMain ? "Main phase 2. " : "";
            var canChangeStance = legal.Any(a => a.Type == ActionType.ChangeStance);

            if (legal.Any(a => a.Type == ActionType.Summon))
                return goal + "Click a creature in your hand. You may summon one each turn.";
            if (legal.Any(a => a.Type == ActionType.EnterBattle))
                return goal + "Press Battle to attack." + (canChangeStance
                    ? " First you may turn a creature between Attack and Guard: it does not use your summon."
                    : "");
            if (canChangeStance)
                return goal + "Click your creature to turn it between Attack and Guard, once a turn. Or press End turn.";
            if (legal.Any(a => a.Type == ActionType.CastSpell || a.Type == ActionType.SetCard))
                return goal + "You can still use spells and traps, or press End turn.";
            if (duel.TurnNumber == 1) return goal + "Nobody can attack on the first turn. Press End turn.";
            return goal + "Press End turn.";
        }

        private static string InBattle(Duel duel, int player, List<DuelAction> legal)
        {
            if (legal.All(a => a.Type != ActionType.Attack))
                return "No attacks left. Press Main phase 2 to keep playing cards, or End turn.";

            var enemies = duel.Players[1 - player].CreaturesOnBoard.ToList();
            if (enemies.Count == 0)
            {
                return "Click your creature, then press Attack directly above it. " +
                       "Your opponent loses Sanity equal to its Attack.";
            }
            if (enemies.Any(c => c.Stance == Stance.Guard))
            {
                return "Attacking a sideways Guard creature compares your Attack with its Guard. " +
                       "Higher destroys it. Lower costs you the difference in Sanity.";
            }
            return "Click your creature, then theirs. The higher Attack wins: " +
                   "the loser is destroyed and its owner loses the difference in Sanity.";
        }

        private static string AboutCard(Duel duel, Duelist me, CardDefinition card)
        {
            switch (card.Type)
            {
                case CardType.Spell: return "Press Cast to use this spell now.";
                case CardType.Trap:
                    return "Press Place. A trap waits face down and fires during your opponent's turn.";
                case CardType.LingeringSpell:
                    return "Press Place. A Lingering Spell stays on the board and keeps working.";
            }

            if (me.HasSummoned) return "You have already summoned this turn. Only one creature each turn.";

            var needed = Math.Max(0, duel.Rules.SacrificesFor(card.Level) - me.Rules.SacrificeDiscount);
            if (needed == 0 && !me.HasFreeCreatureZone) needed = 1;
            if (needed == 0)
            {
                return "Summon it in Attack to fight, or in Guard to block. " +
                       "A Guard creature that falls costs you no Sanity.";
            }

            var creatures = needed == 1 ? "1 creature" : $"{needed} creatures";
            return me.CreaturesOnBoard.Count() >= needed
                ? $"This needs you to sacrifice {creatures}. Press Summon, then click what you give up."
                : $"This needs you to sacrifice {creatures} of yours. Summon small ones first.";
        }
    }
}
