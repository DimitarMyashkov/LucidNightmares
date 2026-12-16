using System.IO;
using System.Linq;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEditor;

namespace LucidNightmares.Tests
{
    /// <summary>The campaign's flow, the save file and the deck editor's logic, using the real campaign.</summary>
    public class CampaignTests
    {
        private static Campaign Campaign =>
            AssetDatabase.LoadAssetAtPath<Campaign>("Assets/_Game/Resources/Campaign.asset");

        private static CampaignProgress NewGame() => new CampaignProgress(Campaign, CampaignProgress.NewSave(Campaign));

        private static void WinNight(CampaignProgress progress)
        {
            progress.BeginNight();
            while (progress.Data.stage == Stage.Night) progress.Win();
        }

        [Test]
        public void ANewGameStartsOnTheFirstDayWithTheStarterDeck()
        {
            var progress = NewGame();

            Assert.AreEqual(Stage.Day, progress.Data.stage);
            Assert.AreEqual(0, progress.Data.act);
            Assert.AreEqual(20, progress.PlayerDeck().Count);
            Assert.AreEqual(20, progress.Data.collection.Sum(c => c.count));
        }

        [Test]
        public void TheWholeCampaignCanBeWalkedThrough()
        {
            var progress = NewGame();
            var random = new System.Random(1);

            for (var act = 0; act < 3; act++)
            {
                Assert.AreEqual(act, progress.Data.act);
                WinNight(progress);
                Assert.AreEqual(Stage.Tarot, progress.Data.stage);
                Assert.IsNotNull(progress.DrawTarot(random));
                progress.FinishTarot();
                Assert.AreEqual(Stage.Day, progress.Data.stage);
            }

            Assert.IsTrue(progress.Act.devil);
            WinNight(progress);
            Assert.AreEqual(Stage.Ending, progress.Data.stage);
            Assert.AreEqual(3, progress.Data.tarot.Count);
        }

        [Test]
        public void ReloadingDoesNotDrawADifferentTarotCard()
        {
            var progress = NewGame();
            WinNight(progress);

            var first = progress.DrawTarot(new System.Random(1));
            var again = progress.DrawTarot(new System.Random(99));

            Assert.AreSame(first, again);
            Assert.AreEqual(1, progress.Data.tarot.Count);
        }

        [Test]
        public void LosingStartsTheNightAgain()
        {
            var progress = NewGame();
            WinNight(progress);
            progress.DrawTarot(new System.Random(1));
            progress.FinishTarot();
            progress.BeginNight();
            progress.Win();
            Assert.AreEqual(1, progress.Data.encounter);

            progress.Lose();

            Assert.AreEqual(0, progress.Data.encounter);
            Assert.AreEqual(Stage.Night, progress.Data.stage);
        }

        [Test]
        public void RewardsAreKeptButNeverMoreThanTwoCopies()
        {
            var progress = NewGame();
            var reward = progress.Act.encounters[0].reward;
            progress.BeginNight();

            Assert.AreSame(reward, progress.Win());
            Assert.AreEqual(1, SaveData.Count(progress.Data.collection, reward.id));

            var second = NewGame();
            SaveData.Change(second.Data.collection, reward.id, 2);
            second.BeginNight();
            Assert.IsNull(second.Win());
            Assert.AreEqual(2, SaveData.Count(second.Data.collection, reward.id));
        }

        [Test]
        public void TheDevilCountersTheFavouriteType()
        {
            var progress = NewGame();
            progress.Data.act = Campaign.acts.Count - 1;

            progress.Data.playstyle = new Playstyle { creatures = 20, spells = 3, traps = 2 };
            Assert.AreSame(Campaign.devilAgainstCreatures, progress.OpponentDeck);
            progress.Data.playstyle = new Playstyle { creatures = 8, spells = 10, traps = 2 };
            Assert.AreSame(Campaign.devilAgainstSpells, progress.OpponentDeck);
            progress.Data.playstyle = new Playstyle { creatures = 8, spells = 3, traps = 9 };
            Assert.AreSame(Campaign.devilAgainstTraps, progress.OpponentDeck);
        }

        [Test]
        public void PlaystyleCountsOnlyThePlayersCards()
        {
            var style = new Playstyle();
            style.Observe(new DuelEvent(DuelEventType.CreatureSummoned, 0), 0);
            style.Observe(new DuelEvent(DuelEventType.SpellCast, 0), 0);
            style.Observe(new DuelEvent(DuelEventType.SpellCast, 1), 0);
            style.Observe(new DuelEvent(DuelEventType.CardSet, 0), 0);

            Assert.AreEqual(3, style.Total);
            Assert.AreEqual(1, style.spells);
        }

        [Test]
        public void SavingAndLoadingRestoresTheSameState()
        {
            var previous = SaveSystem.PathOverride;
            SaveSystem.PathOverride = Path.Combine(Path.GetTempPath(), $"lucid-test-{System.Guid.NewGuid()}", "save.json");
            try
            {
                var progress = NewGame();
                WinNight(progress);
                progress.DrawTarot(new System.Random(4));
                progress.FinishTarot();
                progress.Data.items.Add("something");
                progress.Data.playstyle.spells = 7;
                progress.Data.inkState = "{\"x\":1}";
                SaveSystem.Save(progress.Data);

                var loaded = new CampaignProgress(Campaign, SaveSystem.Load()).Data;

                Assert.AreEqual(UnityEngine.JsonUtility.ToJson(progress.Data), UnityEngine.JsonUtility.ToJson(loaded));
                SaveSystem.Delete();
                Assert.IsNull(SaveSystem.Load());
            }
            finally
            {
                SaveSystem.PathOverride = previous;
            }
        }

        [Test]
        public void ADamagedSaveIsIgnored()
        {
            var previous = SaveSystem.PathOverride;
            SaveSystem.PathOverride = Path.Combine(Path.GetTempPath(), $"lucid-test-{System.Guid.NewGuid()}.json");
            try
            {
                File.WriteAllText(SaveSystem.PathOverride, "not json {");
                UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning,
                    new System.Text.RegularExpressions.Regex("damaged"));
                Assert.IsNull(SaveSystem.Load());
                SaveSystem.Delete();
            }
            finally
            {
                SaveSystem.PathOverride = previous;
            }
        }

        [Test]
        public void ASaveWithAnImpossibleDeckIsRepaired()
        {
            var data = CampaignProgress.NewSave(Campaign);
            data.deck.Clear();
            data.deck.Add(new CardCount { id = "no_such_card", count = 20 });
            data.act = 99;

            var progress = new CampaignProgress(Campaign, data);

            Assert.AreEqual(20, progress.PlayerDeck().Count);
            Assert.AreEqual(Campaign.acts.Count - 1, progress.Data.act);
        }

        [Test]
        public void TheDeckEditorOnlySavesALegalDeck()
        {
            var data = CampaignProgress.NewSave(Campaign);
            SaveData.Change(data.collection, "sore_loser", 1);
            var builder = new DeckBuilder(data);

            Assert.IsFalse(builder.CanAdd("sore_loser"), "The deck is already full.");
            builder.Remove("night_light");
            Assert.IsFalse(builder.Commit(), "19 cards is not a deck.");
            builder.Add("sore_loser");
            Assert.AreEqual(0, SaveData.Count(data.deck, "sore_loser"), "Nothing changes before saving.");
            Assert.IsTrue(builder.Commit());

            Assert.AreEqual(1, SaveData.Count(data.deck, "sore_loser"));
            Assert.AreEqual(0, SaveData.Count(data.deck, "night_light"));
            Assert.IsFalse(new DeckBuilder(data).CanAdd("sore_loser"), "Only one copy is owned.");
        }
    }
}
