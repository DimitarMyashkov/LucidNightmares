using System;
using System.Collections.Generic;
using LucidNightmares.Duel;
using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>The order of the whole game: acts, their day scenes and the duels of each night.</summary>
    [CreateAssetMenu(menuName = "Lucid Nightmares/Campaign", fileName = "Campaign")]
    public class Campaign : ScriptableObject
    {
        [Serializable]
        public class Encounter
        {
            public string opponentName = "A fiend";
            public DeckAsset deck;
            [Tooltip("Added to the player's collection on a win.")] public CardAsset reward;
            public int opponentSanity = 20;
            [Tooltip("Shows advice while playing.")] public bool tutorial;
            public string introKnot;
            public string winKnot;
            [Tooltip("Id of the soul won here, the first time only. Empty for none.")] public string soul;
        }

        [Serializable]
        public class Soul
        {
            public string id;
            [Tooltip("The soul's card: whole, fraying, hollow.")] public List<CardAsset> stages = new List<CardAsset>();
        }

        [Serializable]
        public class Act
        {
            public string title;
            public string dayScene;
            public Circle circle;
            public bool tarotAfter = true;
            [Tooltip("The opponent's deck is chosen to counter the player's playstyle.")] public bool devil;
            [Tooltip("Key of the duel music in the Audio Library.")] public string duelMusic = "Duel";
            public List<Encounter> encounters = new List<Encounter>();
        }

        public DeckAsset starterDeck;
        [Tooltip("Every card in the game.")] public List<CardAsset> library = new List<CardAsset>();
        public DeckAsset devilAgainstCreatures;
        public DeckAsset devilAgainstSpells;
        public DeckAsset devilAgainstTraps;
        public List<Act> acts = new List<Act>();
        public List<Soul> souls = new List<Soul>();

        public CardAsset Card(string id) => library.Find(c => c.id == id);

        public Soul FindSoul(string id) => souls.Find(s => s.id == id);

        public DeckAsset DevilDeck(Favourite favourite) =>
            favourite == Favourite.Spells ? devilAgainstSpells
            : favourite == Favourite.Traps ? devilAgainstTraps
            : devilAgainstCreatures;
    }
}
