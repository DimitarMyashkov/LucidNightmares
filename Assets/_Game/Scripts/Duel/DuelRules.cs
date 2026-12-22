using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>Numbers that apply to both duelists. Circle rules change these.</summary>
    public class DuelRules
    {
        public int DeckSize = 20;
        public int MaxCopies = 2;
        public int CreatureZones = 3;
        public int SpellTrapZones = 3;
        public bool FirstTurnDraw = false;
        public bool FirstTurnAttack = false;

        public int SacrificesFor(int level)
        {
            if (level >= 6) return 2;
            if (level >= 4) return 1;
            return 0;
        }
    }

    /// <summary>Numbers that can differ per duelist. Tarot cards change these.</summary>
    public class DuelistRules
    {
        public int StartingSanity = 20;
        public int OpeningHand = 4;
        public int HandLimit = 6;
        public int CardsPerDraw = 1;
        public int TrapActivations = 1;
        public bool CanHeal = true;
        public int CreatureAttackBonus = 0;
        public int CreatureGuardBonus = 0;
        /// <summary>This many fewer sacrifices are needed for each summon.</summary>
        public int SacrificeDiscount = 0;
        /// <summary>Spells and Lingering Spells that may be played in one turn.</summary>
        public int SpellsPerTurn = int.MaxValue;
        public int AttacksPerTurn = int.MaxValue;
        public int LostCreatureZones = 0;
        /// <summary>Cards taken from the top of the deck whenever one of your creatures is destroyed.</summary>
        public int CardsLostPerDestroyedCreature = 0;
        /// <summary>False stops the duelist from choosing Guard stance. Card effects can still force it.</summary>
        public bool CanChooseGuard = true;
        /// <summary>Attack a creature gains for good each time it destroys another in battle.</summary>
        public int AttackGainedPerBattleWin = 0;
        /// <summary>Creatures in Attack stance have to attack before the battle or the turn can be left.</summary>
        public bool MustAttack = false;
        /// <summary>Destroying a Guard creature also costs its owner the difference in Sanity.</summary>
        public bool BreaksThroughGuard = false;
        public bool TrapsReturnToHand = false;
        public bool SpellsHappenTwice = false;
        /// <summary>Attack and Guard added while the duelist has exactly one creature.</summary>
        public int LoneCreatureBonus = 0;
        /// <summary>Sanity the opponent loses for each creature sacrificed or destroyed.</summary>
        public int SanityTakenPerLostCreature = 0;
        /// <summary>A creature that destroys another by attacking may attack once more.</summary>
        public bool AttacksAgainAfterKill = false;
    }

    public class DuelistSetup
    {
        public IReadOnlyList<CardDefinition> Deck;
        public DuelistRules Rules = new DuelistRules();

        public DuelistSetup(IReadOnlyList<CardDefinition> deck, DuelistRules rules = null)
        {
            Deck = deck;
            if (rules != null) Rules = rules;
        }
    }

    public static class DeckValidator
    {
        /// <summary>Returns a list of problems. An empty list means the deck is legal.</summary>
        public static List<string> Validate(IReadOnlyList<CardDefinition> deck, DuelRules rules)
        {
            var problems = new List<string>();
            if (deck.Count != rules.DeckSize)
                problems.Add($"Deck has {deck.Count} cards, it needs exactly {rules.DeckSize}.");

            foreach (var group in deck.GroupBy(card => card.Id))
            {
                if (group.Count() > rules.MaxCopies)
                    problems.Add($"{group.First().Name}: {group.Count()} copies, the limit is {rules.MaxCopies}.");
            }
            return problems;
        }
    }
}
