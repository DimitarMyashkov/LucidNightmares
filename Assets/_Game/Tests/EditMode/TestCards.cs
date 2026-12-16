using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;

namespace LucidNightmares.Tests
{
    /// <summary>Small cards and ready-made duels for the rule tests.</summary>
    public static class TestCards
    {
        public static CardDefinition Creature(int attack, int guard, int level = 1, params CardEffect[] effects) =>
            new CardDefinition
            {
                Id = $"c{level}-{attack}-{guard}-{effects.Length}",
                Name = $"Creature {attack}/{guard}",
                Type = CardType.Creature,
                Level = level,
                Attack = attack,
                Guard = guard,
                Effects = effects.ToList()
            };

        public static CardDefinition Spell(string id, params CardEffect[] effects) =>
            new CardDefinition { Id = id, Name = id, Type = CardType.Spell, Effects = effects.ToList() };

        public static CardDefinition Lingering(string id, params CardEffect[] effects) =>
            new CardDefinition { Id = id, Name = id, Type = CardType.LingeringSpell, Effects = effects.ToList() };

        public static CardDefinition Trap(string id, TrapTrigger trigger, params CardEffect[] effects) =>
            new CardDefinition { Id = id, Name = id, Type = CardType.Trap, Trigger = trigger, Effects = effects.ToList() };

        public static CardDefinition Filler => Creature(1, 1);

        /// <summary>
        /// An unshuffled duel. The first four cards of each list are the opening hand;
        /// the rest are drawn in order. Lists are padded with 1/1 creatures to 20.
        /// </summary>
        public static Duel.Duel Duel(IEnumerable<CardDefinition> first = null, IEnumerable<CardDefinition> second = null,
            DuelistRules firstRules = null, DuelistRules secondRules = null)
        {
            var duel = new Duel.Duel(new DuelRules(),
                new DuelistSetup(Pad(first), firstRules),
                new DuelistSetup(Pad(second), secondRules),
                seed: 1, shuffle: false);
            duel.Start();
            return duel;
        }

        private static List<CardDefinition> Pad(IEnumerable<CardDefinition> cards)
        {
            var list = cards?.ToList() ?? new List<CardDefinition>();
            while (list.Count < 20) list.Add(Filler);
            return list;
        }

        public static CardInstance InHand(this Duel.Duel duel, CardDefinition card) =>
            duel.Active.Hand.First(c => c.Card == card);

        public static Creature Summon(this Duel.Duel duel, CardDefinition card, Stance stance = Stance.Attack,
            int targetId = 0, params int[] sacrifices)
        {
            var instance = duel.InHand(card);
            duel.Apply(DuelAction.Summon(instance.Id, stance, sacrifices, targetId));
            return duel.FindCreature(instance.Id);
        }

        public static void Cast(this Duel.Duel duel, CardDefinition card, int targetId = 0) =>
            duel.Apply(DuelAction.CastSpell(duel.InHand(card).Id, targetId));

        public static void Set(this Duel.Duel duel, CardDefinition card) =>
            duel.Apply(DuelAction.SetCard(duel.InHand(card).Id));

        /// <summary>Ends the turn, discarding the newest cards if the hand is too big.</summary>
        public static void Pass(this Duel.Duel duel)
        {
            var turn = duel.TurnNumber;
            duel.Apply(DuelAction.EndTurn());
            while (!duel.IsOver && duel.TurnNumber == turn)
                duel.Apply(DuelAction.Discard(duel.Active.Hand.Last().Id));
        }

        public static void Attack(this Duel.Duel duel, Creature attacker, Creature target = null)
        {
            if (duel.Phase == DuelPhase.Main) duel.Apply(DuelAction.EnterBattle());
            duel.Apply(DuelAction.Attack(attacker.Id, target?.Id ?? 0));
        }
    }
}
