using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;
using static LucidNightmares.Tests.TestCards;

namespace LucidNightmares.Tests
{
    /// <summary>Both sides of every tarot card, checked in a real duel.</summary>
    public class TarotTests
    {
        private static DuelistRules With(params string[] ids)
        {
            var rules = new DuelistRules();
            foreach (var id in ids) Tarot.Find(id).Apply(rules);
            rules.KeepPlayable();
            return rules;
        }

        [Test]
        public void ThereAreSixCardsAndEachSaysBothSides()
        {
            Assert.AreEqual(6, Tarot.All.Count);
            Assert.AreEqual(6, Tarot.All.Select(t => t.Id).Distinct().Count());
            Assert.IsTrue(Tarot.All.All(t => t.Name != "" && t.Meaning != "" && t.Boon != "" && t.Curse != ""));
        }

        [Test]
        public void MagicianGivesACardAndTakesSanity()
        {
            var duel = TestCards.Duel(firstRules: With("magician"));

            Assert.AreEqual(5, duel.Players[0].Hand.Count);
            Assert.AreEqual(16, duel.Players[0].Sanity);
        }

        [Test]
        public void StrengthRaisesAttackAndLowersGuard()
        {
            var mine = Creature(2, 2);
            var theirs = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine }, new[] { theirs }, With("strength"));

            var creature = duel.Summon(mine);

            Assert.AreEqual(3, duel.AttackOf(creature));
            Assert.AreEqual(1, duel.GuardOf(creature));
            duel.Pass();
            Assert.AreEqual(2, duel.AttackOf(duel.Summon(theirs)), "Only the card's owner is changed.");
        }

        [Test]
        public void HermitRaisesGuardAndTakesACard()
        {
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine }, firstRules: With("hermit"));

            Assert.AreEqual(3, duel.Players[0].Hand.Count);
            Assert.AreEqual(4, duel.GuardOf(duel.Summon(mine)));
        }

        [Test]
        public void DeathSavesASacrificeAndTakesSanity()
        {
            var big = Creature(5, 5, level: 4);
            var duel = TestCards.Duel(new[] { big }, firstRules: With("death"));

            Assert.AreEqual(15, duel.Players[0].Sanity);
            duel.Summon(big);

            Assert.AreEqual(1, duel.Players[0].CreaturesOnBoard.Count());
        }

        [Test]
        public void TowerDoublesTrapsAndTakesSanity()
        {
            var trap = Trap("sting", TrapTrigger.EnemySummons,
                new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 2));
            var bait = Creature(1, 1);
            var duel = TestCards.Duel(new[] { trap }, new[] { bait }, With("tower"));

            Assert.AreEqual(15, duel.Players[0].Sanity);
            duel.Set(trap);
            duel.Pass();
            duel.Summon(bait);

            Assert.AreEqual(16, duel.Players[1].Sanity);
        }

        [Test]
        public void SunGivesSanityAndShrinksTheHandLimit()
        {
            var duel = TestCards.Duel(firstRules: With("sun"));

            Assert.AreEqual(25, duel.Players[0].Sanity);
            Assert.AreEqual(4, duel.Players[0].Rules.HandLimit);
        }

        [Test]
        public void StackedCardsNeverMakeADuelUnplayable()
        {
            var rules = With(Tarot.All.Select(t => t.Id).ToArray());
            CircleRules.Apply(Circle.Greed, rules);
            rules.KeepPlayable();

            Assert.GreaterOrEqual(rules.StartingSanity, 5);
            Assert.GreaterOrEqual(rules.HandLimit, 2);
            Assert.GreaterOrEqual(rules.OpeningHand, 1);
        }

        [Test]
        public void ACardIsNeverDrawnTwice()
        {
            var held = new List<string>();
            var random = new System.Random(3);
            for (var i = 0; i < 6; i++) held.Add(Tarot.Draw(held, random).Id);

            Assert.AreEqual(6, held.Distinct().Count());
            Assert.IsNull(Tarot.Draw(held, random));
        }

        [Test]
        public void LimboStopsHealing()
        {
            var milk = Spell("milk", new CardEffect(EffectTiming.OnPlay, EffectKind.Heal, EffectTarget.You, 3));
            var rules = new DuelistRules();
            CircleRules.Apply(Circle.Limbo, rules);
            var duel = TestCards.Duel(new[] { milk }, firstRules: rules);

            duel.Cast(milk);

            Assert.AreEqual(20, duel.Players[0].Sanity);
        }

        [Test]
        public void GreedDrawsTwoAndHoldsFour()
        {
            var rules = new DuelistRules();
            CircleRules.Apply(Circle.Greed, rules);
            var duel = TestCards.Duel(secondRules: rules);

            duel.Pass();

            Assert.AreEqual(6, duel.Players[1].Hand.Count);
            Assert.AreEqual(4, duel.Players[1].Rules.HandLimit);
        }
    }
}
