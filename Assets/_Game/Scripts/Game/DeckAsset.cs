using System;
using System.Collections.Generic;
using LucidNightmares.Duel;
using UnityEngine;

namespace LucidNightmares.Game
{
    [CreateAssetMenu(menuName = "Lucid Nightmares/Deck", fileName = "NewDeck")]
    public class DeckAsset : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public CardAsset card;
            [Range(1, 2)] public int count = 1;
        }

        public string displayName;
        public List<Entry> entries = new List<Entry>();

        public List<CardDefinition> ToDefinitions()
        {
            var deck = new List<CardDefinition>();
            foreach (var entry in entries)
            {
                var definition = entry.card.ToDefinition();
                for (var i = 0; i < entry.count; i++) deck.Add(definition);
            }
            return deck;
        }

        /// <summary>Card art by card id, for the duel screen.</summary>
        public void CollectArt(Dictionary<string, Sprite> art)
        {
            foreach (var entry in entries) art[entry.card.id] = entry.card.art;
        }

        private void OnValidate()
        {
            if (entries.Count == 0 || entries.Exists(e => e.card == null)) return;
            foreach (var problem in DeckValidator.Validate(ToDefinitions(), new DuelRules()))
                Debug.LogWarning($"{name}: {problem}", this);
        }
    }
}
