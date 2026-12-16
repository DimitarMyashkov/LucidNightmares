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
    }
}
