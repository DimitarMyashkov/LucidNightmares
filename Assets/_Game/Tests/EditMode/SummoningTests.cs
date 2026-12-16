using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;

namespace LucidNightmares.Tests
{
    public class SummoningTests
    {
        private static DuelistRules BigHand => new DuelistRules { OpeningHand = 8, HandLimit = 20 };

        private static bool CanSummon(Duel.Duel duel, CardDefinition card) =>
            duel.LegalActions().Any(a => a.Type == ActionType.Summon && a.CardId == duel.InHand(card).Id);

        [Test]
        public void OnlyOneSummonPerTurn()
        {
            var first = TestCards.Creature(2, 2);
            var second = TestCards.Creature(3, 3);
            var duel = TestCards.Duel(new[] { first, second });

            duel.Summon(first);

            Assert.IsFalse(duel.LegalActions().Any(a => a.Type == ActionType.Summon));
        }

        [TestCase(1, 0)]
        [TestCase(3, 0)]
        [TestCase(4, 1)]
        [TestCase(5, 1)]
        [TestCase(6, 2)]
        [TestCase(7, 2)]
        public void SacrificesDependOnLevel(int level, int needed)
        {
            Assert.AreEqual(needed, new DuelRules().SacrificesFor(level));
        }

        [Test]
        public void StrongCreaturesNeedSomethingToSacrifice()
        {
            var big = TestCards.Creature(5, 5, level: 5);
            var small = TestCards.Creature(1, 2);
            var duel = TestCards.Duel(new[] { small, big });
            Assert.IsFalse(CanSummon(duel, big));

            var fodder = duel.Summon(small);
            duel.Pass();
            duel.Pass();
            duel.Summon(big, sacrifices: fodder.Id);

            Assert.AreEqual(1, duel.Active.CreaturesOnBoard.Count());
            Assert.IsTrue(duel.Active.Discard.Any(c => c.Id == fodder.Id));
        }

        [Test]
        public void TheStrongestCreaturesNeedTwo()
        {
            var huge = TestCards.Creature(7, 7, level: 7);
            var a = TestCards.Creature(1, 2);
            var b = TestCards.Creature(2, 1);
            var duel = TestCards.Duel(new[] { a, b, huge });

            var first = duel.Summon(a);
            duel.Pass();
            duel.Pass();
            Assert.IsFalse(CanSummon(duel, huge));
            var second = duel.Summon(b);
            duel.Pass();
            duel.Pass();
            duel.Summon(huge, Stance.Attack, 0, first.Id, second.Id);

            Assert.AreEqual(1, duel.Active.CreaturesOnBoard.Count());
        }

        [Test]
        public void WithAFullBoardASmallCreatureCanReplaceOne()
        {
            var cards = Enumerable.Range(2, 4).Select(i => TestCards.Creature(i, i)).ToList();
            var duel = TestCards.Duel(cards, firstRules: BigHand);

            foreach (var card in cards.Take(3))
            {
                duel.Summon(card);
                duel.Pass();
                duel.Pass();
            }

            var summons = duel.LegalActions()
                .Where(a => a.Type == ActionType.Summon && a.CardId == duel.InHand(cards[3]).Id).ToList();
            Assert.IsNotEmpty(summons);
            Assert.IsTrue(summons.All(a => a.Sacrifices.Length == 1));

            duel.Apply(summons[0]);
            Assert.AreEqual(3, duel.Active.CreaturesOnBoard.Count());
        }

        [Test]
        public void StanceCanChangeOnceButNotOnTheTurnOfSummoning()
        {
            var card = TestCards.Creature(2, 2);
            var duel = TestCards.Duel(new[] { card });

            var creature = duel.Summon(card);
            var change = DuelAction.ChangeStance(creature.Id);
            CollectionAssert.DoesNotContain(duel.LegalActions(), change);

            duel.Pass();
            duel.Pass();
            duel.Apply(change);

            Assert.AreEqual(Stance.Guard, creature.Stance);
            CollectionAssert.DoesNotContain(duel.LegalActions(), change);
        }
    }
}
