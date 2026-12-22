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
        private readonly HashSet<string> _leftBehind;

        public DeckBuilder(SaveData data)
        {
            _data = data;
            _deck = data.deck.Select(c => new CardCount { id = c.id, count = c.count }).ToList();
            _leftBehind = new HashSet<string>(data.souls.Where(s => !s.inDeck).Select(s => s.id));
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

        /// <summary>Souls are extra cards, on top of the deck.</summary>
        public IEnumerable<SoulState> Souls => _data.souls.Where(s => s.fate == SoulFate.Held);

        public bool Carries(string soulId) => !_leftBehind.Contains(soulId);

        public void ToggleSoul(string soulId)
        {
            if (!_leftBehind.Remove(soulId)) _leftBehind.Add(soulId);
        }

        public bool Commit()
        {
            if (!IsLegal) return false;
            _data.deck = _deck;
            foreach (var soul in _data.souls) soul.inDeck = Carries(soul.id);
            return true;
        }
    }
}
