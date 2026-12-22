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
            CollectionAssert.AreEquivalent(new[] { duel.InHand(zap).Id, duel.InHand(trap).Id }, sets,
                "Setting a card is not playing a spell; placing a Lingering Spell is.");
            duel.Pass();
            duel.Pass();
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.CastSpell), "Again next turn.");
        }

        [Test]
        public void StrengthGrowsACreatureThatWinsAndOnlyThatOne()
        {
            var mine = Creature(3, 3);
            var weak = Creature(1, 1);
            var duel = TestCards.Duel(new[] { mine }, new[] { weak }, With("strength"));
            var creature = duel.Summon(mine);
            duel.Pass();
            var theirs = duel.Summon(weak);
            duel.Pass();

            duel.Attack(creature, theirs);

            Assert.AreEqual(4, duel.AttackOf(creature));
            Assert.AreEqual(3, duel.GuardOf(creature));
        }

        [Test]
        public void StrengthForcesAttacksBeforeTheTurnCanEnd()
        {
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine }, firstRules: With("strength"));
            var creature = duel.Summon(mine);
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.EndTurn), "Nobody attacks on turn 1.");
            duel.Pass();
            duel.Pass();

            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.EndTurn));
            duel.Apply(DuelAction.EnterBattle());
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.EndBattle || a.Type == ActionType.EndTurn));
            duel.Apply(DuelAction.Attack(creature.Id));
            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.EndTurn));
        }

        [Test]
        public void StrengthLetsAGuardCreatureStayHome()
        {
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine }, firstRules: With("strength"));
            duel.Summon(mine, Stance.Guard);
            duel.Pass();
            duel.Pass();

            Assert.IsTrue(duel.LegalActions().Any(a => a.Type == ActionType.EndTurn));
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

        private static DuelistRules Upgraded(params string[] ids)
        {
            var rules = new DuelistRules();
            foreach (var id in ids) Tarot.Find(id).Apply(rules, upgraded: true);
            return rules;
        }

        [Test]
        public void AnUpgradeAddsARuleAndKeepsTheBoonAndTheCurse()
        {
            foreach (var card in Tarot.All)
            {
                Assert.IsNotEmpty(card.UpgradeText);
                var fields = typeof(DuelistRules).GetFields();
                var held = With(card.Id);
                var upgraded = Upgraded(card.Id);
                var changed = fields.Where(f => !f.GetValue(held).Equals(f.GetValue(upgraded))).ToList();
                Assert.AreEqual(1, changed.Count, card.Name);
                Assert.IsTrue(changed[0].GetValue(held).Equals(changed[0].GetValue(new DuelistRules())),
                    $"{card.Name}: the upgrade changes something the card already changed.");
            }
        }

        [Test]
        public void UpgradedMagicianCastsItsSpellTwice()
        {
            var zap = Spell("zap", new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 2));
            var duel = TestCards.Duel(new[] { zap }, firstRules: Upgraded("magician"));

            duel.Cast(zap);

            Assert.AreEqual(16, duel.Players[1].Sanity);
        }

        [Test]
        public void ASpellThatTurnsCreaturesIsNotUndoneByHappeningTwice()
        {
            var toss = Spell("toss",
                new CardEffect(EffectTiming.OnPlay, EffectKind.ChangeStance, EffectTarget.AllEnemyCreatures));
            var bait = Creature(1, 1);
            var duel = TestCards.Duel(new[] { toss }, new[] { bait }, Upgraded("magician"));
            duel.Pass();
            var theirs = duel.Summon(bait);
            duel.Pass();

            duel.Cast(toss);

            Assert.AreEqual(Stance.Guard, theirs.Stance);
        }

        [Test]
        public void UpgradedTowerGetsItsTrapBack()
        {
            var trap = Trap("sting", TrapTrigger.EnemySummons,
                new CardEffect(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 2));
            var bait = Creature(1, 1);
            var duel = TestCards.Duel(new[] { trap }, new[] { bait }, Upgraded("tower"));
            var card = duel.InHand(trap);
            duel.Set(trap);
            duel.Pass();

            duel.Summon(bait);

            CollectionAssert.Contains(duel.Players[0].Hand, card);
            CollectionAssert.DoesNotContain(duel.Players[0].Discard, card);
            Assert.AreEqual(16, duel.Players[1].Sanity);
        }

        [Test]
        public void UpgradedHermitStrengthensOnlyALoneCreature()
        {
            var mine = Creature(2, 2);
            var duel = TestCards.Duel(new[] { mine, mine }, firstRules: Upgraded("hermit"));

            var first = duel.Summon(mine);
            Assert.AreEqual(5, duel.AttackOf(first));
            Assert.AreEqual(7, duel.GuardOf(first));
            duel.Pass();
            duel.Pass();
            duel.Summon(mine);

            Assert.AreEqual(2, duel.AttackOf(first));
            Assert.AreEqual(4, duel.GuardOf(first));
        }

        [Test]
        public void UpgradedDeathMakesEveryLostCreatureCostTheOpponent()
        {
            var weak = Creature(1, 1);
            var huge = Creature(7, 7, level: 6);
            var strong = Creature(3, 3);
            var duel = TestCards.Duel(new[] { weak, huge, weak }, new[] { strong }, Upgraded("death"));
            var fodder = duel.Summon(weak);
            duel.Pass();
            var theirs = duel.Summon(strong);
            duel.Pass();

            duel.Summon(huge, sacrifices: new[] { fodder.Id });
            Assert.AreEqual(18, duel.Players[1].Sanity, "Sacrificed.");
            duel.Pass();
            duel.Pass();
            var second = duel.Summon(weak);
            duel.Pass();
            duel.Attack(theirs, second);

            Assert.AreEqual(16, duel.Players[1].Sanity, "Destroyed.");
        }

        [Test]
        public void UpgradedSunAttacksAgainAfterAKill()
        {
            var mine = Creature(3, 3);
            var weak = Creature(1, 1);
            var duel = TestCards.Duel(new[] { mine }, new[] { weak }, Upgraded("sun"));
            var creature = duel.Summon(mine);
            duel.Pass();
            var theirs = duel.Summon(weak);
            duel.Pass();

            duel.Attack(creature, theirs);

            Assert.IsFalse(creature.HasAttacked);
            duel.Apply(DuelAction.Attack(creature.Id));
            Assert.IsTrue(creature.HasAttacked, "A direct hit destroys nothing.");
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.Attack));
        }

        [Test]
        public void UpgradedStrengthBreaksThroughGuard()
        {
            var mine = Creature(5, 5);
            var wall = Creature(0, 2);
            var duel = TestCards.Duel(new[] { mine }, new[] { wall }, Upgraded("strength"));
            var creature = duel.Summon(mine);
            duel.Pass();
            var theirs = duel.Summon(wall, Stance.Guard);
            duel.Pass();

            duel.Attack(creature, theirs);

            Assert.AreEqual(17, duel.Players[1].Sanity);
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
