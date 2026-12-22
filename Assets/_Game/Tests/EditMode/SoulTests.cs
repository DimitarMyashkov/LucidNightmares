using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;
using static LucidNightmares.Tests.TestCards;

namespace LucidNightmares.Tests
{
    /// <summary>The powers of the soul cards, checked in real duels.</summary>
    public class SoulTests
    {
        private static CardEffect Power(EffectTiming timing, EffectKind kind, EffectTarget target,
            EffectDuration duration = EffectDuration.EndOfTurn) =>
            new CardEffect(timing, kind, target, 1, 0, duration);

        private static CardDefinition Shield() =>
            Creature(3, 5, 1, Power(EffectTiming.Continuous, EffectKind.Shield, EffectTarget.You));

        private static CardDefinition Substitute() =>
            Creature(3, 5, 1, Power(EffectTiming.Continuous, EffectKind.Substitute, EffectTarget.You));

        private static CardDefinition Taker(EffectDuration duration) =>
            Creature(4, 3, 1, Power(EffectTiming.OnSummon, EffectKind.TakeControl, EffectTarget.ChosenEnemyCreature,
                duration));

        /// <summary>The first player has two creatures out; then the second player's big one attacks the small one.</summary>
        private static (Duel.Duel duel, Creature soul, Creature small, Creature big) AttackedNextTo(
            CardDefinition soul)
        {
            var small = Creature(2, 2);
            var big = Creature(6, 6);
            var duel = TestCards.Duel(new[] { soul, small }, new[] { big });
            var first = duel.Summon(soul);
            duel.Pass();
            var theirs = duel.Summon(big);
            duel.Pass();
            var mine = duel.Summon(small);
            duel.Pass();
            return (duel, first, mine, theirs);
        }

        [Test]
        public void AWholeLimboSoulKeepsTheOthersAliveButNotTheirSanity()
        {
            var (duel, soul, small, big) = AttackedNextTo(Shield());

            duel.Attack(big, small);

            Assert.IsNotNull(duel.FindCreature(small.Id));
            Assert.IsNotNull(duel.FindCreature(soul.Id));
            Assert.AreEqual(16, duel.Players[0].Sanity);
        }

        [Test]
        public void AWholeLimboSoulCanItselfBeDestroyed()
        {
            var (duel, soul, _, big) = AttackedNextTo(Shield());

            duel.Attack(big, soul);

            Assert.IsNull(duel.FindCreature(soul.Id));
        }

        [Test]
        public void AFrayingLimboSoulIsDestroyedInAnothersPlace()
        {
            var (duel, soul, small, big) = AttackedNextTo(Substitute());

            duel.Attack(big, small);

            Assert.IsNotNull(duel.FindCreature(small.Id));
            Assert.IsNull(duel.FindCreature(soul.Id));
            CollectionAssert.Contains(duel.Players[0].Discard, soul.Source);
        }

        [Test]
        public void AHollowLimboSoulBringsBackTheStrongestDiscardedCreature()
        {
            var soul = Creature(3, 5, 1,
                Power(EffectTiming.OnDestroyed, EffectKind.Recover, EffectTarget.You));
            var weak = Creature(1, 2);
            var strong = Creature(2, 2);
            var big = Creature(6, 6);
            var duel = TestCards.Duel(new[] { weak, strong, soul }, new[] { big });
            var first = duel.Summon(weak);
            duel.Pass();
            var theirs = duel.Summon(big);
            duel.Pass();
            duel.Pass();
            duel.Attack(theirs, first);
            duel.Pass();
            var second = duel.Summon(strong);
            duel.Pass();
            duel.Attack(theirs, second);
            duel.Pass();
            var hollow = duel.Summon(soul);
            duel.Pass();

            duel.Attack(theirs, hollow);

            CollectionAssert.Contains(duel.Players[0].Hand, second.Source);
            CollectionAssert.DoesNotContain(duel.Players[0].Hand, first.Source);
            CollectionAssert.Contains(duel.Players[0].Discard, hollow.Source);
        }

        /// <summary>The second player summons a creature, then it is the first player's third turn.</summary>
        private static (Duel.Duel duel, Creature victim) WithAnEnemy(CardDefinition[] mine,
            DuelistRules rules = null)
        {
            var victim = Creature(3, 3);
            var duel = TestCards.Duel(mine, new[] { victim }, rules);
            duel.Pass();
            var theirs = duel.Summon(victim);
            duel.Pass();
            return (duel, theirs);
        }

        [Test]
        public void AWholeGreedSoulTakesACreatureForGood()
        {
            var taker = Taker(EffectDuration.Permanent);
            var (duel, victim) = WithAnEnemy(new[] { taker });

            duel.Summon(taker, targetId: victim.Id);

            Assert.AreEqual(0, victim.Controller);
            CollectionAssert.Contains(duel.Players[0].CreaturesOnBoard.ToList(), victim);
            CollectionAssert.IsEmpty(duel.Players[1].CreaturesOnBoard.ToList());
            duel.Attack(victim);
            Assert.AreEqual(17, duel.Players[1].Sanity, "It fights for its new side at once.");
            duel.Pass();
            Assert.AreEqual(0, victim.Controller);
        }

        [Test]
        public void ATakenCreatureGivenUpGoesToItsOwnersDiscard()
        {
            var taker = Taker(EffectDuration.Permanent);
            var heavy = Creature(5, 5, 4);
            var (duel, victim) = WithAnEnemy(new[] { taker, heavy });
            duel.Summon(taker, targetId: victim.Id);
            duel.Pass();
            duel.Pass();

            duel.Summon(heavy, sacrifices: victim.Id);

            CollectionAssert.Contains(duel.Players[1].Discard, victim.Source);
            CollectionAssert.DoesNotContain(duel.Players[0].Discard, victim.Source);
        }

        [Test]
        public void AFrayingGreedSoulOnlyBorrows()
        {
            var taker = Taker(EffectDuration.EndOfTurn);
            // A hand over the limit means discarding comes before the turn really ends.
            var (duel, victim) = WithAnEnemy(new[] { taker }, new DuelistRules { HandLimit = 1 });
            duel.Summon(taker, targetId: victim.Id);
            Assert.AreEqual(0, victim.Controller);

            duel.Pass();

            Assert.AreEqual(1, victim.Controller);
            CollectionAssert.Contains(duel.Players[1].CreaturesOnBoard.ToList(), victim);
        }

        [Test]
        public void WithNoRoomNothingCanBeTaken()
        {
            var taker = Taker(EffectDuration.Permanent);
            var (duel, _) = WithAnEnemy(new[] { taker }, new DuelistRules { LostCreatureZones = 2 });
            var id = duel.InHand(taker).Id;

            var summons = duel.LegalActions().Where(a => a.Type == ActionType.Summon && a.CardId == id).ToList();

            Assert.IsNotEmpty(summons);
            Assert.IsTrue(summons.All(a => a.TargetId == 0));
        }

        [Test]
        public void AHollowGreedSoulMakesTheOpponentThrowACardAway()
        {
            var taker = Creature(4, 3, 1, Power(EffectTiming.OnSummon, EffectKind.Discard, EffectTarget.Opponent));
            var duel = TestCards.Duel(new[] { taker });
            var before = duel.Players[1].Hand.Count;

            duel.Summon(taker);

            Assert.AreEqual(before - 1, duel.Players[1].Hand.Count);
        }
    }
}
