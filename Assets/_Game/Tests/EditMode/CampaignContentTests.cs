using System.IO;
using System.Linq;
using Ink.UnityIntegration;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LucidNightmares.Tests
{
    /// <summary>Checks that the campaign asset is complete, and measures how hard each duel is.</summary>
    public class CampaignContentTests
    {
        private static Campaign Campaign =>
            AssetDatabase.LoadAssetAtPath<Campaign>("Assets/_Game/Resources/Campaign.asset");

        private static DeckAsset[] Decks() => AssetDatabase
            .FindAssets("t:DeckAsset", new[] { "Assets/_Game/Data/Decks" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<DeckAsset>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();

        [Test]
        public void EveryDeckIsLegal()
        {
            foreach (var deck in Decks())
                CollectionAssert.IsEmpty(DeckValidator.Validate(deck.ToDefinitions(), new DuelRules()), deck.name);
        }

        [Test]
        public void TheGameReadsTheStoryAsItIsWrittenInInk()
        {
            foreach (var name in new[] { "Story", "TestRoom" })
            {
                var path = "Assets/_Game/Dialogue/" + name;
                var ink = AssetDatabase.LoadAssetAtPath<InkFile>(path + ".ink");
                Assert.IsNotNull(ink, name);
                Assert.IsFalse(ink.hasErrors, name);
                Assert.AreEqual(ink.storyJson, File.ReadAllText(path + ".json"), $"{name}.json is out of date.");
            }
        }

        [Test]
        public void EveryKnotTheGameAsksForExists()
        {
            var story = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Dialogue/Story.json");
            var knots = new[] { "prologue", "limbo", "greed", "devil" }
                .SelectMany(act => new[] { "morning", "talk", "object", "sleep" }.Select(part => $"{act}_{part}"))
                .Concat(Campaign.acts.SelectMany(a => a.encounters)
                    .SelectMany(e => new[] { e.introKnot, e.winKnot })
                    .Where(knot => !string.IsNullOrEmpty(knot)))
                .Append("ending");

            foreach (var knot in knots)
                Assert.IsTrue(new DialogueRunner(story.text).Start(knot), knot);
        }

        [Test]
        public void AnEarlierChoiceChangesALaterLineAfterSaving()
        {
            var story = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Dialogue/Story.json");
            var first = new DialogueRunner(story.text);
            first.Start("prologue_talk");
            first.Choose(1);

            var later = new DialogueRunner(story.text);
            later.LoadState(first.SaveState());
            later.Start("limbo_talk");

            StringAssert.Contains("answer B", later.Text);
        }

        [Test]
        public void TheImageTagShowsAndClearsACutscene()
        {
            var story = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Dialogue/Story.json");
            var runner = new DialogueRunner(story.text);

            runner.Start("prologue_1_win");
            Assert.AreEqual("placeholder", runner.Image);
            runner.Start("limbo_morning");
            Assert.AreEqual("", runner.Image);
        }

        [Test]
        public void EveryActHasASceneInTheBuildAndItsDecks()
        {
            var scenes = EditorBuildSettings.scenes.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToList();

            Assert.AreEqual(4, Campaign.acts.Count);
            Assert.AreEqual(36, Campaign.library.Count);
            foreach (var soul in Campaign.souls)
            {
                Assert.AreEqual(3, soul.stages.Count, soul.id);
                CollectionAssert.IsSubsetOf(soul.stages, Campaign.library, soul.id);
            }
            CollectionAssert.AreEquivalent(new[] { "limbo", "greed" },
                Campaign.acts.SelectMany(a => a.encounters).Select(e => e.soul).Where(s => !string.IsNullOrEmpty(s)));
            foreach (var act in Campaign.acts)
            {
                CollectionAssert.Contains(scenes, act.dayScene);
                Assert.IsTrue(act.encounters.All(e => e.deck != null), act.title);
            }
            Assert.IsNotNull(Campaign.devilAgainstCreatures);
            Assert.IsNotNull(Campaign.devilAgainstSpells);
            Assert.IsNotNull(Campaign.devilAgainstTraps);
        }

        /// <summary>
        /// The AI plays the player's side with the starter deck against every opponent. A person should
        /// do better than it, and better still with reward cards, so a low number is not a wall.
        /// </summary>
        [Test]
        public void EveryDuelCanBeWonAndNoneIsAGift()
        {
            var report = "";
            var problems = "";
            var ai = new SimpleAi();
            foreach (var act in Campaign.acts)
            {
                var decks = act.devil
                    ? new[] { Campaign.devilAgainstCreatures, Campaign.devilAgainstSpells, Campaign.devilAgainstTraps }
                    : null;
                for (var index = 0; index < act.encounters.Count; index++)
                {
                    foreach (var deck in decks ?? new[] { act.encounters[index].deck })
                    {
                        var progress = new CampaignProgress(Campaign, CampaignProgress.NewSave(Campaign));
                        progress.Data.act = Campaign.acts.IndexOf(act);
                        progress.Data.encounter = index;
                        const int games = 200;
                        var wins = 0;
                        var turns = 0;
                        for (var seed = 0; seed < games; seed++)
                        {
                            var duel = new Duel.Duel(new DuelRules(),
                                new DuelistSetup(progress.PlayerDeck(), progress.PlayerRules()),
                                new DuelistSetup(deck.ToDefinitions(), progress.OpponentRules()), seed);
                            duel.Start();
                            var steps = 0;
                            while (!duel.IsOver && steps++ < 2000) duel.Apply(ai.Choose(duel));
                            Assert.IsTrue(duel.IsOver, $"{deck.name}, seed {seed}");
                            if (duel.Result == DuelResult.FirstWins) wins++;
                            turns += duel.TurnNumber;
                        }
                        var percent = 100 * wins / games;
                        report += $"\n{act.title} | {deck.name}: AI player wins {percent}%, {turns / games} turns";
                        var fair = act.encounters[index].tutorial ? percent >= 85 : percent >= 15 && percent <= 90;
                        if (!fair) problems += $"{deck.name}: {percent}%. ";
                    }
                }
            }
            Debug.Log("BALANCE" + report);
            Assert.IsEmpty(problems);
        }

        [Test]
        public void TheTutorialAlwaysHasSomethingToSay()
        {
            var deck = Campaign.starterDeck.ToDefinitions();
            var ai = new SimpleAi();
            var duel = new Duel.Duel(new DuelRules(), new DuelistSetup(deck), new DuelistSetup(deck), 5);
            duel.Start();

            while (!duel.IsOver)
            {
                Assert.IsNotEmpty(TutorialHints.For(duel, 0, null, false));
                duel.Apply(ai.Choose(duel));
            }
            Assert.IsEmpty(TutorialHints.For(duel, 0, null, false));
        }
    }
}
