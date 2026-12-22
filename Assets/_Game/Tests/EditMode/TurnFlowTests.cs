using System;
using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;

namespace LucidNightmares.Tests
{
    public class TurnFlowTests
    {
        [Test]
        public void FirstTurnHasNoDrawAndNoAttack()
        {
            var card = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { card });

            Assert.AreEqual(4, duel.Active.Hand.Count);
            duel.Summon(card);
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.EnterBattle));
        }

        [Test]
        public void TurnsAlternateAndTheNextDuelistDraws()
        {
            var duel = TestCards.Duel();

            duel.Pass();
            Assert.AreEqual(1, duel.ActivePlayer);
            Assert.AreEqual(2, duel.TurnNumber);
            Assert.AreEqual(5, duel.Active.Hand.Count);

            duel.Pass();
            Assert.AreEqual(0, duel.ActivePlayer);
            Assert.AreEqual(3, duel.TurnNumber);
        }

        [Test]
        public void HandIsCutToSixAtTheEndOfTheTurn()
        {
            var duel = TestCards.Duel(firstRules: new DuelistRules { OpeningHand = 8 });

            duel.Apply(DuelAction.EndTurn());
            Assert.AreEqual(DuelPhase.End, duel.Phase);
            Assert.IsTrue(duel.LegalActions().All(a => a.Type == ActionType.Discard));

            duel.Apply(duel.LegalActions()[0]);
            Assert.AreEqual(0, duel.ActivePlayer);
            duel.Apply(duel.LegalActions()[0]);

            Assert.AreEqual(1, duel.ActivePlayer);
            Assert.AreEqual(6, duel.Players[0].Hand.Count);
        }

        [Test]
        public void IllegalActionsAreRejected()
        {
            var duel = TestCards.Duel();

            Assert.Throws<InvalidOperationException>(() => duel.Apply(DuelAction.EnterBattle()));
            Assert.Throws<InvalidOperationException>(() => duel.Apply(DuelAction.Discard(duel.Active.Hand[0].Id)));
            Assert.Throws<InvalidOperationException>(() => duel.Apply(DuelAction.Attack(999)));
            var enemyCard = duel.Waiting.Hand[0].Id;
            Assert.Throws<InvalidOperationException>(() => duel.Apply(DuelAction.Summon(enemyCard, Stance.Attack)));
        }

        [Test]
        public void ASecondMainPhaseFollowsBattle()
        {
            var early = TestCards.Creature(2, 2);
            var late = TestCards.Creature(3, 3);
            var trap = TestCards.Trap("snare", TrapTrigger.EnemyAttacks);
            var spell = TestCards.Spell("think");
            var duel = TestCards.Duel(new[] { early, trap, spell, late });
            duel.Pass();
            duel.Pass();
            var attacker = duel.Summon(early);

            duel.Attack(attacker);
            duel.Apply(DuelAction.EndBattle());

            Assert.AreEqual(DuelPhase.SecondMain, duel.Phase);
            CollectionAssert.DoesNotContain(duel.LegalActions(), DuelAction.EnterBattle());
            duel.Set(trap);
            duel.Cast(spell);
            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.Summon),
                "Both main phases share the turn's one summon.");
        }

        [Test]
        public void TheSummonCanWaitForTheSecondMainPhase()
        {
            var early = TestCards.Creature(2, 2);
            var late = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { early, late });
            var attacker = duel.Summon(early);
            duel.Pass();
            duel.Pass();

            duel.Attack(attacker);
            duel.Apply(DuelAction.EndBattle());

            CollectionAssert.DoesNotContain(duel.LegalActions(), DuelAction.ChangeStance(attacker.Id),
                "A creature that attacked keeps its stance.");
            duel.Summon(late);
            Assert.AreEqual(2, duel.Active.CreaturesOnBoard.Count());
        }

        [Test]
        public void TemporaryChangesEndWithTheTurn()
        {
            var boost = TestCards.Spell("boost",
                new CardEffect(EffectTiming.OnPlay, EffectKind.ModifyStats, EffectTarget.ChosenOwnCreature, 2));
            var card = TestCards.Creature(2, 2);
            var duel = TestCards.Duel(new[] { card, boost });

            var creature = duel.Summon(card);
            duel.Cast(boost, creature.Id);
            Assert.AreEqual(4, duel.AttackOf(creature));

            duel.Pass();
            Assert.AreEqual(2, duel.AttackOf(creature));
        }

        [Test]
        public void HintsExplainHowABattleIsDecided()
        {
            var mine = TestCards.Creature(3, 3);
            var theirs = TestCards.Creature(2, 4);
            var duel = TestCards.Duel(new[] { mine }, new[] { theirs });
            duel.Summon(mine);
            duel.Pass();
            var blocker = duel.Summon(theirs, Stance.Guard);
            duel.Pass();
            duel.Apply(DuelAction.EnterBattle());

            StringAssert.Contains("Guard", TutorialHints.For(duel, 0, null, false));
            Assert.AreEqual(Stance.Guard, blocker.Stance);
        }

        [Test]
        public void HintsSayWhyACreatureCannotBeSummoned()
        {
            var big = TestCards.Creature(5, 5, 6);
            var small = TestCards.Creature(1, 1);
            var duel = TestCards.Duel(new[] { big, small });

            var card = duel.InHand(big);
            StringAssert.Contains("sacrifice 2 creatures", TutorialHints.For(duel, 0, card, false));
            duel.Summon(small);
            StringAssert.Contains("already summoned", TutorialHints.For(duel, 0, card, false));
        }

        [Test]
        public void HintsForASpellNameOnlyTheButtonsItHas()
        {
            var boost = TestCards.Spell("boost", new CardEffect(EffectTiming.OnPlay, EffectKind.ModifyStats,
                EffectTarget.ChosenOwnCreature, 1));
            var small = TestCards.Creature(1, 1);
            var duel = TestCards.Duel(new[] { boost, small });
            var card = duel.InHand(boost);

            var hint = TutorialHints.For(duel, 0, card, false);
            StringAssert.Contains("cannot be cast", hint);
            StringAssert.Contains("Press Set", hint);

            duel.Set(boost);
            StringAssert.Contains("cannot be used", TutorialHints.For(duel, 0, card, false));

            duel.Summon(small);
            hint = TutorialHints.For(duel, 0, card, false);
            StringAssert.Contains("Press Cast", hint);
            StringAssert.DoesNotContain("Set", hint);
        }
    }
}
