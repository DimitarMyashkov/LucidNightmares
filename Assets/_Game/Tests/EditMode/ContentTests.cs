using System.Linq;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEditor;

namespace LucidNightmares.Tests
{
    /// <summary>Checks the real card and deck assets, and lets the AI play itself with them.</summary>
    public class ContentTests
    {
        private static DeckAsset Deck(string name) =>
            AssetDatabase.LoadAssetAtPath<DeckAsset>($"Assets/_Game/Data/Decks/{name}.asset");

        private static CardAsset[] AllCards() => AssetDatabase
            .FindAssets("t:CardAsset", new[] { "Assets/_Game/Data/Cards" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<CardAsset>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();

        [Test]
        public void EveryCardHasArtAndAUniqueIdAndAllFourTypesExist()
        {
            var cards = AllCards();

            Assert.AreEqual(36, cards.Length, "Thirty cards, and two souls at three stages.");
            Assert.AreEqual(36, cards.Select(c => c.id).Distinct().Count());
            Assert.AreEqual(4, cards.Select(c => c.type).Distinct().Count());
            Assert.IsTrue(cards.All(c => c.art != null));
        }

        [Test]
        public void CreaturesFollowTheStatGuide()
        {
            foreach (var card in AllCards().Where(c => c.type == CardType.Creature))
            {
                var (low, high) = card.level <= 3 ? (1, 3) : card.level <= 5 ? (4, 5) : (6, 7);
                Assert.That(card.attack, Is.InRange(low, high), card.displayName);
            }
        }

        [TestCase("starter")]
        [TestCase("limbo_fiends")]
        public void DecksAreLegal(string name)
        {
            CollectionAssert.IsEmpty(DeckValidator.Validate(Deck(name).ToDefinitions(), new DuelRules()));
        }

        [Test]
        public void TheAiAlwaysFinishesADuelAgainstItself()
        {
            var starter = Deck("starter").ToDefinitions();
            var fiends = Deck("limbo_fiends").ToDefinitions();
            var ai = new SimpleAi();
            var wins = new int[4];

            for (var seed = 0; seed < 200; seed++)
            {
                var duel = new Duel.Duel(new DuelRules(), new DuelistSetup(starter), new DuelistSetup(fiends), seed);
                duel.Start();
                var steps = 0;
                while (!duel.IsOver && steps++ < 2000) duel.Apply(ai.Choose(duel));

                Assert.IsTrue(duel.IsOver, $"Seed {seed} did not finish.");
                wins[(int)duel.Result]++;
            }

            TestContext.WriteLine($"Starter {wins[1]}, Limbo {wins[2]}, draws {wins[3]}");
            UnityEngine.Debug.Log($"AI balance over 200 duels: starter {wins[1]}, limbo {wins[2]}, draws {wins[3]}");
        }
    }
}
