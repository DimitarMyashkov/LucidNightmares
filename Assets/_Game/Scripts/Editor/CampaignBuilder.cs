using System.Collections.Generic;
using System.IO;
using System.Linq;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using UnityEditor;
using UnityEngine;

namespace LucidNightmares.EditorTools
{
    /// <summary>Creates the campaign and the audio slots. Existing assets are never overwritten.</summary>
    public static class CampaignBuilder
    {
        public const string CampaignPath = "Assets/_Game/Resources/Campaign.asset";
        public const string AudioPath = "Assets/_Game/Resources/AudioLibrary.asset";

        [MenuItem("Lucid Nightmares/Create Missing Campaign")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/_Game/Resources");
            AssetDatabase.Refresh();
            if (!File.Exists(CampaignPath)) BuildCampaign();
            if (!File.Exists(AudioPath)) BuildAudio();
            AssetDatabase.SaveAssets();
        }

        private static DeckAsset Deck(string name) =>
            AssetDatabase.LoadAssetAtPath<DeckAsset>($"Assets/_Game/Data/Decks/{name}.asset");

        private static CardAsset Card(string id) =>
            AssetDatabase.LoadAssetAtPath<CardAsset>($"Assets/_Game/Data/Cards/{id}.asset");

        private static void BuildCampaign()
        {
            var campaign = ScriptableObject.CreateInstance<Campaign>();
            campaign.starterDeck = Deck("starter");
            campaign.library = AssetDatabase.FindAssets("t:CardAsset", new[] { "Assets/_Game/Data/Cards" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<CardAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(card => card.id).ToList();
            campaign.devilAgainstCreatures = Deck("devil_vs_creatures");
            campaign.devilAgainstSpells = Deck("devil_vs_spells");
            campaign.devilAgainstTraps = Deck("devil_vs_traps");

            var prologue = Act("Prologue", "DayPrologue", Circle.None,
                Duel("prologue_1", "A masked opponent", "tutorial_rival", "sore_loser", 8));
            prologue.encounters[0].tutorial = true;
            prologue.encounters[0].introKnot = "";

            var limbo = Act("Act I: Limbo", "DayLimbo", Circle.Limbo,
                Duel("limbo_1", "A fiend", "limbo_fiends", "grudge_hound", 12),
                Duel("limbo_2", "A wanderer", "limbo_wanderers", "toss_and_turn", 22),
                Duel("limbo_3", "A lost soul", "limbo_soul", "toll_keeper", 18));

            var greed = Act("Act II: Greed", "DayGreed", Circle.Greed,
                Duel("greed_1", "A hoarder", "greed_hoarders", "falling_sensation", 16),
                Duel("greed_2", "A collector", "greed_collectors", "sleep_talking", 16),
                Duel("greed_3", "A greedy soul", "greed_soul", "sleep_ferryman", 26));

            var devil = Act("Finale: The Devil", "DayDevil", Circle.None,
                Duel("devil_1", "The Devil", "devil_vs_creatures", null, 30));
            devil.devil = true;
            devil.tarotAfter = false;
            devil.duelMusic = "DuelDevil";

            campaign.acts = new List<Campaign.Act> { prologue, limbo, greed, devil };
            AssetDatabase.CreateAsset(campaign, CampaignPath);
        }

        private static Campaign.Act Act(string title, string scene, Circle circle, params Campaign.Encounter[] duels) =>
            new Campaign.Act { title = title, dayScene = scene, circle = circle, encounters = duels.ToList() };

        private static Campaign.Encounter Duel(string knot, string name, string deck, string reward, int sanity) =>
            new Campaign.Encounter
            {
                opponentName = name,
                deck = Deck(deck),
                reward = reward == null ? null : Card(reward),
                opponentSanity = sanity,
                introKnot = $"{knot}_intro",
                winKnot = $"{knot}_win"
            };

        private static void BuildAudio()
        {
            var library = ScriptableObject.CreateInstance<AudioLibrary>();
            foreach (var key in new[]
                     {
                         "MainMenu", "DayPrologue", "DayLimbo", "DayGreed", "DayDevil", "Duel", "DuelDevil",
                         "Interlude", "Ending"
                     })
                library.music.Add(new AudioLibrary.Track { key = key });
            foreach (Sfx sfx in System.Enum.GetValues(typeof(Sfx)))
                library.effects.Add(new AudioLibrary.Effect { sfx = sfx });
            AssetDatabase.CreateAsset(library, AudioPath);
        }
    }
}
