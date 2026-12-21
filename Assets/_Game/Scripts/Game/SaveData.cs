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
