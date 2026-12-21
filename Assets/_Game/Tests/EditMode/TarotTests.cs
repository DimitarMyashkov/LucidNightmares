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
        public void MagicianGivesACardAndAllowsOneSpellATurn()
        {
            var zap = Spell("zap", new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 1));
            var song = Lingering("song");
            var trap = Trap("snare", TrapTrigger.EnemyAttacks);
            var duel = TestCards.Duel(new[] { zap, zap, song, trap }, firstRules: With("magician"));
            Assert.AreEqual(5, duel.Players[0].Hand.Count);

            duel.Cast(zap);

            var left = duel.LegalActions();
            Assert.IsFalse(left.Any(a => a.Type == ActionType.CastSpell), "No second spell.");
            var sets = left.Where(a => a.Type == ActionType.SetCard).Select(a => a.CardId).Distinct().ToList();
            CollectionAssert.AreEqual(new[] { duel.InHand(trap).Id }, sets, "A trap is not a spell.");
            duel.Pass();
            duel.Pass();
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.CastSpell), "Again next turn.");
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
        public void HermitRaisesGuardAndAllowsOneAttackATurn()
        {
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine, mine }, firstRules: With("hermit"));

            var first = duel.Summon(mine);
            Assert.AreEqual(4, duel.GuardOf(first));
            duel.Pass();
            duel.Pass();
            var second = duel.Summon(mine);
            duel.Attack(first);

            Assert.IsFalse(second.HasAttacked);
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.Attack), "One attack only.");
            duel.Apply(DuelAction.EndBattle());
            duel.Pass();
            duel.Pass();
            duel.Apply(DuelAction.EnterBattle());
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.Attack), "Again next turn.");
        }

        [Test]
        public void DeathSavesASacrificeAndTakesThreeCardsWhenACreatureFalls()
        {
            var big = Creature(5, 5, level: 4);
            var weak = Creature(1, 1);
            var strong = Creature(3, 3);
            var duel = TestCards.Duel(new[] { weak, big }, new[] { strong }, With("death"));
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.Summon && a.CardId == duel.InHand(big).Id),
                "Level 4 needs no sacrifice.");

            var mine = duel.Summon(weak);
            duel.Pass();
            var theirs = duel.Summon(strong);
            var deck = duel.Players[0].Deck.Count;
            var theirDeck = duel.Players[1].Deck.Count;
            duel.Attack(theirs, mine);

            Assert.AreEqual(deck - 3, duel.Players[0].Deck.Count);
            Assert.AreEqual(4, duel.Players[0].Discard.Count, "The creature and the lost cards.");
            Assert.AreEqual(theirDeck, duel.Players[1].Deck.Count);
            Assert.IsTrue(duel.Log.Any(e => e.Type == DuelEventType.CardLost && e.Player == 0));
        }

        [Test]
        public void TowerDoublesTrapsAndTakesACreatureZone()
        {
            var trap = Trap("sting", TrapTrigger.EnemySummons,
                new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 2));
            var bait = Creature(1, 1);
            var duel = TestCards.Duel(new[] { trap }, new[] { bait }, With("tower"));

            Assert.AreEqual(2, duel.Players[0].Creatures.Length);
            Assert.AreEqual(3, duel.Players[1].Creatures.Length);
            duel.Set(trap);
            duel.Pass();
            duel.Summon(bait);

            Assert.AreEqual(16, duel.Players[1].Sanity);
        }

        [Test]
        public void SunGivesSanityAndForbidsGuardStance()
        {
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine }, firstRules: With("sun"));
            Assert.AreEqual(25, duel.Players[0].Sanity);
            Assert.IsTrue(duel.LegalActions().Where(a => a.Type == ActionType.Summon)
                .All(a => a.Stance == Stance.Attack));

            var creature = duel.Summon(mine);
            duel.Pass();
            duel.Pass();

            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.ChangeStance));
            creature.Stance = Stance.Guard;
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.ChangeStance),
                "A creature forced into Guard can still get up.");
        }

        [Test]
        public void EveryUpgradeImprovesOneSideOfTheCard()
        {
            DuelistRules Upgraded(string id)
            {
                var rules = new DuelistRules();
                Tarot.Find(id).Apply(rules, upgraded: true);
                return rules;
            }

            Assert.AreEqual(5, Upgraded("magician").OpeningHand);
            Assert.AreEqual(2, Upgraded("magician").SpellsPerTurn);
            Assert.AreEqual(1, Upgraded("strength").CreatureAttackBonus);
            Assert.AreEqual(0, Upgraded("strength").CreatureGuardBonus);
            Assert.AreEqual(2, Upgraded("hermit").CreatureGuardBonus);
            Assert.AreEqual(2, Upgraded("hermit").AttacksPerTurn);
            Assert.AreEqual(2, Upgraded("death").SacrificeDiscount);
            Assert.AreEqual(3, Upgraded("death").CardsLostPerDestroyedCreature);
            Assert.AreEqual(2, Upgraded("tower").TrapActivations);
            Assert.AreEqual(5, Upgraded("tower").OpeningHand);
            Assert.AreEqual(1, Upgraded("tower").LostCreatureZones);
            Assert.AreEqual(30, Upgraded("sun").StartingSanity);
            Assert.IsFalse(Upgraded("sun").CanChooseGuard);
            Assert.IsTrue(Tarot.All.All(t => (t.UpgradedBoon != t.Boon) != (t.UpgradedCurse != t.Curse)),
                "Exactly one side changes.");
        }

        [Test]
        public void AllCardsTogetherStillLetADuelBePlayed()
        {
            var rules = With(Tarot.All.Select(t => t.Id).ToArray());
            CircleRules.Apply(Circle.Greed, rules);
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine }, firstRules: rules);

            duel.Summon(mine);

            Assert.AreEqual(1, duel.Players[0].CreaturesOnBoard.Count());
            Assert.AreEqual(4, duel.Players[0].Rules.HandLimit);
        }

        [Test]
        public void ThreeDifferentCardsAreOfferedAndNeverOnesAlreadyHeld()
        {
            var random = new System.Random(3);
            var held = new List<string> { "death", "sun" };
            for (var i = 0; i < 50; i++)
            {
                var offer = Tarot.Offer(held, random).Select(t => t.Id).ToList();
                Assert.AreEqual(3, offer.Distinct().Count());
                Assert.IsFalse(offer.Intersect(held).Any());
            }

            held.AddRange(new[] { "tower", "hermit" });
            Assert.AreEqual(2, Tarot.Offer(held, random).Count);
            Assert.AreEqual(0, Tarot.Offer(Tarot.All.Select(t => t.Id).ToList(), random).Count);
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
