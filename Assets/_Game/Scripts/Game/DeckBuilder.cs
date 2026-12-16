using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;

namespace LucidNightmares.Game
{
    /// <summary>A copy of the deck being edited. Nothing changes until Commit.</summary>
    public class DeckBuilder
    {
        private readonly SaveData _data;
        private readonly List<CardCount> _deck;
        private readonly DuelRules _rules = new DuelRules();

        public DeckBuilder(SaveData data)
        {
            _data = data;
            _deck = data.deck.Select(c => new CardCount { id = c.id, count = c.count }).ToList();
        }

        public int Size => _deck.Sum(c => c.count);
        public int Required => _rules.DeckSize;
        public bool IsLegal => Size == _rules.DeckSize;

        public int InDeck(string id) => SaveData.Count(_deck, id);
        public int Owned(string id) => SaveData.Count(_data.collection, id);

        public bool CanAdd(string id) =>
            Size < _rules.DeckSize && InDeck(id) < Owned(id) && InDeck(id) < _rules.MaxCopies;

        public void Add(string id)
        {
            if (CanAdd(id)) SaveData.Change(_deck, id, 1);
        }

        public void Remove(string id)
        {
            if (InDeck(id) > 0) SaveData.Change(_deck, id, -1);
        }

        public bool Commit()
        {
            if (!IsLegal) return false;
            _data.deck = _deck;
            return true;
        }
    }
}
