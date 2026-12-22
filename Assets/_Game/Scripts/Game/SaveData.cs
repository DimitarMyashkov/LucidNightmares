using System;
using System.Collections.Generic;
using LucidNightmares.Duel;

namespace LucidNightmares.Game
{
    public enum Stage { Day, Night, Tarot, Ending }

    [Serializable]
    public class CardCount
    {
        public string id;
        public int count;
    }

    public enum SoulFate { Held, Freed, Destroyed }

    /// <summary>What has happened to a soul the player has won. It stays on record, so it is won only once.</summary>
    [Serializable]
    public class SoulState
    {
        public string id;
        /// <summary>0 is whole; each won duel that uses a kept soul moves it on.</summary>
        public int stage;
        /// <summary>Set by choosing to keep it. It can never be freed after that.</summary>
        public bool kept;
        /// <summary>It has been used for the first time and is waiting for the player to decide.</summary>
        public bool choosing;
        /// <summary>Whether it comes along as an extra card.</summary>
        public bool inDeck = true;
        public SoulFate fate;
    }

    /// <summary>Everything that is kept between play sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public Stage stage;
        public int act;
        public int encounter;
        public bool finished;
        public List<CardCount> collection = new List<CardCount>();
        public List<CardCount> deck = new List<CardCount>();
        public List<string> tarot = new List<string>();
        /// <summary>Which of the held cards have been upgraded.</summary>
        public List<string> upgradedTarot = new List<string>();
        /// <summary>The cards laid out to choose from, so reloading cannot deal different ones.</summary>
        public List<string> offeredTarot = new List<string>();
        /// <summary>The card just taken or upgraded, still on screen.</summary>
        public string drawnTarot = "";
        public Playstyle playstyle = new Playstyle();
        /// <summary>Ink's variables and visit counts: these are the story flags.</summary>
        public string inkState = "";
        public List<string> items = new List<string>();
        public List<string> seenKnots = new List<string>();
        public List<SoulState> souls = new List<SoulState>();
        /// <summary>The night was lost, so the next duel is a second try.</summary>
        public bool retrying;
        // What the last win still has to show. Saved, so quitting does not skip it.
        public string pendingKnot = "";
        public string pendingReward = "";
        public string pendingSoul = "";
        /// <summary>Souls that have just faded or been destroyed.</summary>
        public List<string> pendingFaded = new List<string>();

        public static int Count(List<CardCount> list, string id) => list.Find(c => c.id == id)?.count ?? 0;

        public static void Change(List<CardCount> list, string id, int amount)
        {
            var entry = list.Find(c => c.id == id);
            if (entry == null)
            {
                entry = new CardCount { id = id };
                list.Add(entry);
            }
            entry.count += amount;
            if (entry.count <= 0) list.Remove(entry);
        }
    }
}
