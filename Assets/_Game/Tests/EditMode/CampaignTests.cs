using System.IO;
using System.Linq;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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
        public void ANewGameStartsAsleepInTheTutorialWithTheStarterDeck()
        {
            var progress = NewGame();

            Assert.AreEqual(Stage.Night, progress.Data.stage);
            Assert.IsTrue(progress.Encounter.tutorial);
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
                PickTarot(progress, random);
                Assert.AreEqual(Stage.Day, progress.Data.stage);
            }

            Assert.IsTrue(progress.Act.devil);
            WinNight(progress);
            Assert.AreEqual(Stage.Ending, progress.Data.stage);
            Assert.AreEqual(3, progress.Data.tarot.Count);
        }

        /// <summary>Takes the first of the offered cards and moves on.</summary>
        private static void PickTarot(CampaignProgress progress, System.Random random)
        {
            Assert.IsNotNull(progress.ChooseTarot(progress.OfferTarot(random)[0].Id));
            progress.FinishTarot();
        }

        [Test]
        public void ReloadingDoesNotOfferDifferentTarotCards()
        {
            var progress = NewGame();
            WinNight(progress);

            var first = progress.OfferTarot(new System.Random(1));
            var again = progress.OfferTarot(new System.Random(99));

            Assert.AreEqual(3, first.Count);
            CollectionAssert.AreEqual(first, again);
            Assert.AreEqual(0, progress.Data.tarot.Count, "Nothing is taken until one is chosen.");
        }

        [Test]
        public void OnlyOneOfTheOfferedTarotCardsCanBeTaken()
        {
            var progress = NewGame();
            WinNight(progress);
            var offer = progress.OfferTarot(new System.Random(1));
            var other = Tarot.All.First(t => !offer.Contains(t));

            progress.FinishTarot();
            Assert.AreEqual(Stage.Tarot, progress.Data.stage, "A card has to be chosen.");
            Assert.IsNull(progress.ChooseTarot(other.Id), "It was not offered.");

            Assert.AreSame(offer[1], progress.ChooseTarot(offer[1].Id));
            Assert.IsNull(progress.ChooseTarot(offer[0].Id), "Only one.");
            Assert.IsEmpty(progress.OfferTarot(new System.Random(2)));
            CollectionAssert.AreEqual(new[] { offer[1].Id }, progress.Data.tarot);
            progress.FinishTarot();
            Assert.AreEqual(Stage.Day, progress.Data.stage);
        }

        /// <summary>A game with one card held, standing at the pick after the next act.</summary>
        private CampaignProgress AtSecondPick()
        {
            var progress = NewGame();
            WinNight(progress);
            PickTarot(progress, new System.Random(1));
            WinNight(progress);
            Assert.AreEqual(Stage.Tarot, progress.Data.stage);
            return progress;
        }

        [Test]
        public void AHeldTarotCardCanBeUpgradedInsteadOfTakingANewOne()
        {
            var progress = AtSecondPick();
            var held = progress.Data.tarot[0];
            var offer = progress.OfferTarot(new System.Random(2));
            CollectionAssert.AreEqual(new[] { held }, progress.UpgradeableTarot().Select(t => t.Id));

            Assert.AreEqual(held, progress.UpgradeTarot(held).Id);

            Assert.IsNull(progress.ChooseTarot(offer[0].Id), "Upgrading was the pick.");
            Assert.IsEmpty(progress.UpgradeableTarot(), "A card is upgraded only once.");
            CollectionAssert.AreEqual(new[] { held }, progress.Data.tarot);
            CollectionAssert.AreEqual(new[] { held }, progress.Data.upgradedTarot);
            var upgraded = new DuelistRules();
            CircleRules.Apply(progress.Act.circle, upgraded);
            Tarot.Find(held).Apply(upgraded, true);
            var fields = typeof(DuelistRules).GetFields();
            CollectionAssert.AreEqual(fields.Select(f => f.GetValue(upgraded)),
                fields.Select(f => f.GetValue(progress.PlayerRules())), "The duel uses the upgraded card.");
            progress.FinishTarot();
            Assert.AreEqual(Stage.Day, progress.Data.stage);
        }

        [Test]
        public void OnlyAHeldCardCanBeUpgradedAndNotAfterTakingANewOne()
        {
            var progress = AtSecondPick();
            var held = progress.Data.tarot[0];
            var offer = progress.OfferTarot(new System.Random(2));

            Assert.IsNull(progress.UpgradeTarot(offer[0].Id), "It is not held yet.");
            progress.ChooseTarot(offer[0].Id);
            Assert.IsNull(progress.UpgradeTarot(held), "A new card was the pick.");
            Assert.IsEmpty(progress.Data.upgradedTarot);
        }

        [Test]
        public void LosingStartsTheNightAgain()
        {
            var progress = NewGame();
            WinNight(progress);
            PickTarot(progress, new System.Random(1));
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
            var trap = new CardInstance(1, TestCards.Trap("trap", TrapTrigger.EnemyAttacks), 0);
            var style = new Playstyle();
            style.Observe(new DuelEvent(DuelEventType.CreatureSummoned, 0), 0);
            style.Observe(new DuelEvent(DuelEventType.SpellCast, 0), 0);
            style.Observe(new DuelEvent(DuelEventType.SpellCast, 1), 0);
            style.Observe(new DuelEvent(DuelEventType.CardSet, 0, trap), 0);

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
                PickTarot(progress, new System.Random(4));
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

        /// <summary>Runs a save test on its own empty folder.</summary>
        private static void WithTemporarySave(System.Action test)
        {
            var previous = SaveSystem.PathOverride;
            var folder = Path.Combine(Path.GetTempPath(), $"lucid-test-{System.Guid.NewGuid()}");
            SaveSystem.PathOverride = Path.Combine(folder, "save.json");
            try
            {
                test();
            }
            finally
            {
                SaveSystem.PathOverride = previous;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private static void ExpectWarning(string pattern) =>
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning,
                new System.Text.RegularExpressions.Regex(pattern));

        private static void SaveWithSpells(int spells)
        {
            var progress = NewGame();
            progress.Data.playstyle.spells = spells;
            SaveSystem.Save(progress.Data);
        }

        private static void Edit(string path) =>
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"act\": 0", "\"act\": 2"));

        [Test]
        public void ADamagedSaveIsIgnored() => WithTemporarySave(() =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SaveSystem.FilePath));
            File.WriteAllText(SaveSystem.FilePath, "not json {");
            ExpectWarning("damaged");

            Assert.IsNull(SaveSystem.Load());
            Assert.IsNotNull(SaveSystem.Problem);
        });

        [Test]
        public void AnEditedSaveIsRejected() => WithTemporarySave(() =>
        {
            SaveWithSpells(1);
            var before = File.ReadAllText(SaveSystem.FilePath);
            Edit(SaveSystem.FilePath);
            Assert.AreNotEqual(before, File.ReadAllText(SaveSystem.FilePath), "The test changed nothing.");
            ExpectWarning("damaged or changed");

            Assert.IsNull(SaveSystem.Load());
        });

        [Test]
        public void AnUnsignedSaveIsRejected() => WithTemporarySave(() =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SaveSystem.FilePath));
            File.WriteAllText(SaveSystem.FilePath, UnityEngine.JsonUtility.ToJson(NewGame().Data, true));
            ExpectWarning("damaged");

            Assert.IsNull(SaveSystem.Load());
        });

        [Test]
        public void TheBackupReplacesADamagedSave() => WithTemporarySave(() =>
        {
            SaveWithSpells(1);
            SaveWithSpells(2);
            Edit(SaveSystem.FilePath);
            ExpectWarning("restored");

            Assert.AreEqual(1, SaveSystem.Load().playstyle.spells);
        });

        [Test]
        public void ADamagedSaveDoesNotOverwriteTheBackup() => WithTemporarySave(() =>
        {
            SaveWithSpells(1);
            SaveWithSpells(2);
            File.WriteAllText(SaveSystem.FilePath, "broken");
            SaveWithSpells(3);
            Assert.AreEqual(3, SaveSystem.Load().playstyle.spells);
            Assert.IsNull(SaveSystem.Problem);

            File.WriteAllText(SaveSystem.FilePath, "broken");
            ExpectWarning("restored");
            Assert.AreEqual(1, SaveSystem.Load().playstyle.spells);
        });

        [Test]
        public void DeletingRemovesTheBackupToo() => WithTemporarySave(() =>
        {
            SaveWithSpells(1);
            SaveWithSpells(2);
            SaveSystem.Delete();

            Assert.IsFalse(SaveSystem.Exists);
            Assert.IsNull(SaveSystem.Load());
        });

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

        // ---------------------------------------------------------------- Souls

        /// <summary>Wins one duel of the night, counted from 0, in an act.</summary>
        private static void WinDuel(CampaignProgress progress, int act, int encounter)
        {
            progress.Data.act = act;
            progress.Data.encounter = encounter;
            progress.Data.stage = Stage.Night;
            progress.Win();
        }

        private static CampaignProgress WithTheLimboSoul()
        {
            var progress = NewGame();
            WinDuel(progress, 1, 2);
            return progress;
        }

        private static bool Carries(CampaignProgress progress, string cardId) =>
            progress.PlayerDeck().Any(c => c.Id == cardId);

        private static void UseInAWonDuel(CampaignProgress progress) =>
            progress.FadeSouls(new[] { progress.CardOf(progress.Data.souls[0]).id });

        [Test]
        public void ASoulIsWonOnceAndComesAsAnExtraCard()
        {
            var progress = WithTheLimboSoul();
            Assert.AreEqual("limbo", progress.Data.pendingSoul);
            Assert.AreEqual("", progress.Data.pendingReward, "The soul is the whole reward in Limbo.");

            WinDuel(progress, 1, 2);

            Assert.AreEqual(1, progress.Data.souls.Count);
            Assert.AreEqual(21, progress.PlayerDeck().Count);
            Assert.IsTrue(Carries(progress, "soul_limbo_1"));
        }

        [Test]
        public void GreedGivesItsSoulAndItsUsualCard()
        {
            var progress = NewGame();

            WinDuel(progress, 2, 1);

            Assert.AreEqual("greed", progress.Data.pendingSoul);
            Assert.AreEqual("sleep_talking", progress.Data.pendingReward);
        }

        [Test]
        public void AKeptSoulFadesWithEachWonDuelThatUsesItAndIsThenDestroyed()
        {
            var progress = WithTheLimboSoul();
            var soul = progress.Data.souls[0];

            progress.FadeSouls(new string[0]);
            Assert.IsNull(progress.SoulToChoose, "Unused, it stays as it is.");

            UseInAWonDuel(progress);
            Assert.AreSame(soul, progress.SoulToChoose);
            progress.ChooseSoul("limbo", keep: true);
            Assert.IsTrue(Carries(progress, "soul_limbo_2"));

            UseInAWonDuel(progress);
            Assert.IsTrue(Carries(progress, "soul_limbo_3"));

            UseInAWonDuel(progress);
            Assert.AreEqual(SoulFate.Destroyed, soul.fate);
            Assert.AreEqual(20, progress.PlayerDeck().Count);
            WinDuel(progress, 1, 2);
            Assert.AreEqual(1, progress.Data.souls.Count, "A destroyed soul is not won again.");
        }

        [Test]
        public void AFreedSoulIsGoneAndTheDeckStaysLegal()
        {
            var progress = WithTheLimboSoul();
            UseInAWonDuel(progress);

            progress.ChooseSoul("limbo", keep: false);

            Assert.AreEqual(SoulFate.Freed, progress.Data.souls[0].fate);
            var again = new CampaignProgress(Campaign,
                JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(progress.Data)));
            Assert.AreEqual(20, again.PlayerDeck().Count);
            CollectionAssert.IsEmpty(DeckValidator.Validate(again.PlayerDeck(), new DuelRules()));
        }

        [Test]
        public void ASoulCanBeLeftAtHome()
        {
            var progress = WithTheLimboSoul();
            var builder = new DeckBuilder(progress.Data);

            builder.ToggleSoul("limbo");
            Assert.IsTrue(Carries(progress, "soul_limbo_1"), "Nothing changes before saving.");
            Assert.IsTrue(builder.Commit());

            Assert.AreEqual(20, progress.PlayerDeck().Count);
        }

        [Test]
        public void WhatAWinStillOwesSurvivesTheSaveAndAnOldSaveOwesNothing()
        {
            var progress = WithTheLimboSoul();

            var again = new CampaignProgress(Campaign,
                JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(progress.Data)));

            Assert.AreEqual("limbo_3_win", again.Data.pendingKnot);
            Assert.AreEqual("limbo", again.Data.pendingSoul);
            Assert.IsTrue(again.HasAftermath);
            var old = new CampaignProgress(Campaign, JsonUtility.FromJson<SaveData>("{\"version\":1}"));
            Assert.IsFalse(old.HasAftermath);
            Assert.IsEmpty(old.Data.souls);
        }

        [Test]
        public void TheDeckCanBeChangedBetweenTheDuelsOfANightWonOrLost()
        {
            var progress = NewGame();
            progress.Data.act = 1;
            progress.Data.stage = Stage.Night;
            Assert.IsFalse(progress.BetweenDuels, "The card desk comes before the first duel.");

            progress.Win();
            Assert.IsTrue(progress.BetweenDuels);
            progress.Lose();
            Assert.IsTrue(progress.BetweenDuels, "A lost night is tried again from the first duel.");
            Assert.AreEqual(0, progress.Data.encounter);

            progress.Win();
            progress.Win();
            progress.Win();
            Assert.IsFalse(progress.BetweenDuels, "The night is over.");
            Assert.IsFalse(progress.Data.retrying);
        }
    }
}
