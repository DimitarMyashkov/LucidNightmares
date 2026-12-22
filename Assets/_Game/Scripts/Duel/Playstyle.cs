using System;

namespace LucidNightmares.Duel
{
    public enum Favourite { Creatures, Spells, Traps }

    /// <summary>What the player likes to play, counted over all duels. The Devil reads this.</summary>
    [Serializable]
    public class Playstyle
    {
        public int creatures;
        public int spells;
        /// <summary>Traps and Lingering Spells.</summary>
        public int traps;

        public int Total => creatures + spells + traps;

        public void Observe(DuelEvent e, int player)
        {
            if (e.Player != player) return;
            if (e.Type == DuelEventType.CreatureSummoned) creatures++;
            else if (e.Type == DuelEventType.SpellCast) spells++;
            // A set spell counts when it is cast.
            else if (e.Type == DuelEventType.CardSet && e.Card.Card.Type != CardType.Spell) traps++;
        }

        public void Add(Playstyle other)
        {
            creatures += other.creatures;
            spells += other.spells;
            traps += other.traps;
        }

        /// <summary>
        /// The type played most compared with an ordinary deck, which is mostly creatures,
        /// about a quarter spells and a few traps.
        /// </summary>
        public Favourite FavouriteType()
        {
            if (Total == 0) return Favourite.Creatures;

            var creatureLead = (double)creatures / Total - 0.65;
            var spellLead = (double)spells / Total - 0.22;
            var trapLead = (double)traps / Total - 0.13;

            if (spellLead > creatureLead && spellLead >= trapLead) return Favourite.Spells;
            return trapLead > creatureLead ? Favourite.Traps : Favourite.Creatures;
        }
    }
}
