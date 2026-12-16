using System.Linq;
using LucidNightmares.Duel;
using NUnit.Framework;

namespace LucidNightmares.Tests
{
    public class DuelStateTests
    {
        private static Duel.Duel Shuffled(int seed)
        {
            var deck = Enumerable.Range(1, 20).Select(i => TestCards.Creature(i, i)).ToList();
            var duel = new Duel.Duel(new DuelRules(), new DuelistSetup(deck), new DuelistSetup(deck), seed);
            duel.Start();
            return duel;
        }

        [Test]
        public void BothDuelistsStartWithTwentySanityAndFourCards()
        {
            var duel = TestCards.Duel();

            foreach (var player in duel.Players)
            {
                Assert.AreEqual(20, player.Sanity);
                Assert.AreEqual(4, player.Hand.Count);
                Assert.AreEqual(16, player.Deck.Count);
                Assert.AreEqual(3, player.Creatures.Length);
                Assert.AreEqual(3, player.SpellTraps.Length);
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameOrder()
        {
            var first = Shuffled(7).Players[0].Deck.Select(c => c.Card.Name).ToList();
            var second = Shuffled(7).Players[0].Deck.Select(c => c.Card.Name).ToList();

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void DifferentSeedsGiveDifferentOrders()
        {
            var first = Shuffled(1).Players[0].Deck.Select(c => c.Card.Name).ToList();
            var second = Shuffled(2).Players[0].Deck.Select(c => c.Card.Name).ToList();

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void DeckValidationChecksSizeAndCopies()
        {
            var rules = new DuelRules();
            var legal = Enumerable.Range(1, 10).SelectMany(i => new[] { TestCards.Creature(i, i), TestCards.Creature(i, i) })
                .ToList();
            var tooFew = legal.Take(19).ToList();
            var tooMany = legal.Take(17).Concat(Enumerable.Repeat(TestCards.Creature(99, 99), 3)).ToList();

            Assert.IsEmpty(DeckValidator.Validate(legal, rules));
            Assert.AreEqual(1, DeckValidator.Validate(tooFew, rules).Count);
            Assert.AreEqual(1, DeckValidator.Validate(tooMany, rules).Count);
        }

        [Test]
        public void DrawingIsReportedAsAnEvent()
        {
            var duel = TestCards.Duel();

            Assert.AreEqual(8, duel.Log.Count(e => e.Type == DuelEventType.CardDrawn));
        }

        [Test]
        public void CircleAndTarotRulesCanDifferPerDuelist()
        {
            var greedy = new DuelistRules { StartingSanity = 15, OpeningHand = 2, CardsPerDraw = 2 };
            var duel = TestCards.Duel(secondRules: greedy);

            Assert.AreEqual(15, duel.Players[1].Sanity);
            Assert.AreEqual(2, duel.Players[1].Hand.Count);
            duel.Pass();
            Assert.AreEqual(4, duel.Players[1].Hand.Count);
        }
    }
}
