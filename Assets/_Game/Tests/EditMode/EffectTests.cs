using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;

namespace LucidNightmares.Tests
{
    public class EffectTests
    {
        private static CardEffect Play(EffectKind kind, EffectTarget target, int amount = 0, int guard = 0) =>
            new CardEffect(EffectTiming.OnPlay, kind, target, amount, guard);

        [Test]
        public void SpellsCombineBuildingBlocksAndGoToTheDiscardPile()
        {
            var spell = TestCards.Spell("mix",
                Play(EffectKind.Damage, EffectTarget.Opponent, 2),
                Play(EffectKind.Heal, EffectTarget.You, 3),
                Play(EffectKind.Draw, EffectTarget.You, 2),
                Play(EffectKind.Discard, EffectTarget.Opponent, 1));
            var duel = TestCards.Duel(new[] { spell });

            duel.Cast(spell);

            Assert.AreEqual(18, duel.Players[1].Sanity);
            Assert.AreEqual(23, duel.Players[0].Sanity);
            Assert.AreEqual(5, duel.Players[0].Hand.Count);
            Assert.AreEqual(3, duel.Players[1].Hand.Count);
            Assert.AreEqual("mix", duel.Players[0].Discard.Single().Card.Id);
        }

        [Test]
        public void HealingCanBeSwitchedOff()
        {
            var spell = TestCards.Spell("heal", Play(EffectKind.Heal, EffectTarget.You, 3));
            var duel = TestCards.Duel(new[] { spell }, firstRules: new DuelistRules { CanHeal = false });

            duel.Cast(spell);

            Assert.AreEqual(20, duel.Players[0].Sanity);
        }

        [Test]
        public void TargetedSpellNeedsATarget()
        {
            var kill = TestCards.Spell("kill", Play(EffectKind.Destroy, EffectTarget.ChosenEnemyCreature));
            var prey = TestCards.Creature(2, 2);
            var duel = TestCards.Duel(new[] { kill }, new[] { prey });
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.CastSpell));

            duel.Pass();
            var creature = duel.Summon(prey);
            duel.Pass();
            duel.Cast(kill, creature.Id);

            Assert.IsNull(duel.FindCreature(creature.Id));
        }

        [Test]
        public void ASpellWithNothingToAimAtCanBeSetAndCastLater()
        {
            var kill = TestCards.Spell("kill", Play(EffectKind.Destroy, EffectTarget.ChosenEnemyCreature));
            var prey = TestCards.Creature(2, 2);
            var snare = TestCards.Trap("snare", TrapTrigger.EnemyPlaysSpell,
                Play(EffectKind.Damage, EffectTarget.Opponent, 3));
            var idle = TestCards.Spell("idle");
            var duel = TestCards.Duel(new[] { kill, idle }, new[] { prey, snare });
            var card = duel.InHand(kill);
            var played = new Playstyle();
            duel.EventRaised += e => played.Observe(e, 0);

            duel.Set(kill);
            Assert.AreSame(card, duel.Active.SpellTraps[0]);
            CollectionAssert.DoesNotContain(duel.Active.Hand, card);
            Assert.AreEqual(0, duel.Active.SpellsPlayedThisTurn);
            Assert.AreEqual(0, played.Total, "It counts when it is cast.");
            duel.Pass();
            var creature = duel.Summon(prey);
            duel.Set(snare);
            Assert.IsFalse(duel.LegalActions().Any(a => a.CardId == card.Id), "Only on your own turn.");
            duel.Pass();
            duel.Set(idle);
            Assert.AreEqual(20, duel.Players[0].Sanity, "Setting a spell sets off no trap.");

            duel.Apply(DuelAction.CastSpell(card.Id, creature.Id));

            Assert.IsNull(duel.FindCreature(creature.Id));
            Assert.IsNull(duel.Players[0].SpellTraps[0]);
            CollectionAssert.Contains(duel.Players[0].Discard, card);
            Assert.AreEqual(17, duel.Players[0].Sanity, "Casting it does.");
            Assert.AreEqual(1, played.spells);
            Assert.AreEqual(0, played.traps);
        }

        [Test]
        public void ASetSpellStillCountsAgainstTheSpellLimit()
        {
            var zap = TestCards.Spell("zap", Play(EffectKind.Damage, EffectTarget.Opponent, 1));
            var duel = TestCards.Duel(new[] { zap, zap }, firstRules: new DuelistRules { SpellsPerTurn = 1 });

            duel.Set(zap);
            duel.Cast(zap);

            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.CastSpell));
        }

        [Test]
        public void ReturningToHandResetsTheCreature()
        {
            var bounce = TestCards.Spell("bounce", Play(EffectKind.ReturnToHand, EffectTarget.ChosenOwnCreature));
            var card = TestCards.Creature(2, 2);
            var duel = TestCards.Duel(new[] { card, bounce });
            var creature = duel.Summon(card);

            duel.Cast(bounce, creature.Id);

            Assert.IsNull(duel.FindCreature(creature.Id));
            Assert.IsTrue(duel.Active.Hand.Any(c => c.Id == creature.Id));
        }

        [Test]
        public void CreatureEffectsRunWhenSummonedAndWhenDestroyed()
        {
            var card = TestCards.Creature(1, 1, 1,
                new CardEffect(EffectTiming.OnSummon, EffectKind.Damage, EffectTarget.Opponent, 1),
                new CardEffect(EffectTiming.OnDestroyed, EffectKind.Draw, EffectTarget.You, 1));
            var kill = TestCards.Spell("kill", Play(EffectKind.Destroy, EffectTarget.ChosenEnemyCreature));
            var duel = TestCards.Duel(new[] { card }, new[] { kill });

            var creature = duel.Summon(card);
            Assert.AreEqual(19, duel.Players[1].Sanity);

            duel.Pass();
            var handBefore = duel.Players[0].Hand.Count;
            duel.Cast(kill, creature.Id);

            Assert.AreEqual(handBefore + 1, duel.Players[0].Hand.Count);
        }

        [Test]
        public void AttackAndTurnStartTimings()
        {
            var card = TestCards.Creature(2, 2, 1,
                new CardEffect(EffectTiming.OnAttack, EffectKind.ModifyStats, EffectTarget.ThisCreature, 1),
                new CardEffect(EffectTiming.TurnStart, EffectKind.Heal, EffectTarget.You, 1));
            var duel = TestCards.Duel(new[] { card });
            duel.Pass();
            duel.Pass();
            var creature = duel.Summon(card);

            duel.Attack(creature);
            Assert.AreEqual(17, duel.Players[1].Sanity);

            duel.Pass();
            duel.Pass();
            Assert.AreEqual(21, duel.Players[0].Sanity);
        }

        [Test]
        public void LingeringSpellChangesStatsWhileItStays()
        {
            var light = TestCards.Lingering("light",
                new CardEffect(EffectTiming.Continuous, EffectKind.ModifyStats, EffectTarget.AllOwnCreatures, 0, 2));
            var card = TestCards.Creature(2, 2);
            var duel = TestCards.Duel(new[] { card, light });
            var creature = duel.Summon(card);

            duel.Set(light);

            Assert.AreEqual(4, duel.GuardOf(creature));
            Assert.AreEqual(2, duel.AttackOf(creature));
        }

        [Test]
        public void ATrapCanCancelAnAttack()
        {
            var trap = TestCards.Trap("fall", TrapTrigger.EnemyAttacks,
                Play(EffectKind.Destroy, EffectTarget.TriggeringCreature));
            var card = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { card }, new[] { trap });
            duel.Pass();
            duel.Set(trap);
            duel.Pass();
            var attacker = duel.Summon(card);

            duel.Attack(attacker);

            Assert.IsNull(duel.FindCreature(attacker.Id));
            Assert.AreEqual(20, duel.Players[1].Sanity);
            Assert.IsNull(duel.Players[1].SpellTraps[0]);
            Assert.IsTrue(duel.Log.Any(e => e.Type == DuelEventType.AttackCancelled));
        }

        [Test]
        public void OnlyTheLeftmostMatchingTrapFires()
        {
            var sting = TestCards.Trap("sting", TrapTrigger.EnemySummons, Play(EffectKind.Damage, EffectTarget.Opponent, 1));
            var bite = TestCards.Trap("bite", TrapTrigger.EnemySummons, Play(EffectKind.Damage, EffectTarget.Opponent, 5));
            var card = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { card }, new[] { sting, bite });
            duel.Pass();
            duel.Set(sting);
            duel.Set(bite);
            duel.Pass();

            duel.Summon(card);

            Assert.AreEqual(19, duel.Players[0].Sanity);
            Assert.AreEqual("bite", duel.Players[1].SpellTraps[1].Card.Id);
        }

        [Test]
        public void SpellsAndLingeringSpellsSetOffSpellTraps()
        {
            var echo = TestCards.Trap("echo", TrapTrigger.EnemyPlaysSpell, Play(EffectKind.Damage, EffectTarget.Opponent, 2));
            var light = TestCards.Lingering("light");
            var duel = TestCards.Duel(new[] { light }, new[] { echo });
            duel.Pass();
            duel.Set(echo);
            duel.Pass();

            duel.Set(light);

            Assert.AreEqual(18, duel.Players[0].Sanity);
        }

        [Test]
        public void TarotCanMakeTrapsFireTwice()
        {
            var echo = TestCards.Trap("echo", TrapTrigger.EnemySummons, Play(EffectKind.Damage, EffectTarget.Opponent, 2));
            var card = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { card }, new[] { echo },
                secondRules: new DuelistRules { TrapActivations = 2 });
            duel.Pass();
            duel.Set(echo);
            duel.Pass();

            duel.Summon(card);

            Assert.AreEqual(16, duel.Players[0].Sanity);
        }
    }
}
