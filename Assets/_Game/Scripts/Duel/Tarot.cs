using System;
using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>A card chosen between acts. It helps and hurts the player for the rest of the game.</summary>
    public class Tarot
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Meaning;
        public readonly string Boon;
        public readonly string Curse;
        private readonly Action<DuelistRules> _change;

        private Tarot(string id, string name, string meaning, string boon, string curse, Action<DuelistRules> change)
        {
            Id = id;
            Name = name;
            Meaning = meaning;
            Boon = boon;
            Curse = curse;
            _change = change;
        }

        public static readonly IReadOnlyList<Tarot> All = new[]
        {
            new Tarot("magician", "The Magician", "Every trick takes effort.",
                "You start with 1 more card.", "You can play only 1 spell each turn.",
                r => { r.OpeningHand += 1; r.SpellsPerTurn = 1; }),
            new Tarot("strength", "Strength", "Courage that forgets to be careful.",
                "Your creatures have +1 Attack.", "Your creatures have -1 Guard.",
                r => { r.CreatureAttackBonus += 1; r.CreatureGuardBonus -= 1; }),
            new Tarot("hermit", "The Hermit", "The hermit acts alone.",
                "Your creatures have +2 Guard.", "Only 1 of your creatures can attack each turn.",
                r => { r.CreatureGuardBonus += 2; r.AttacksPerTurn = 1; }),
            new Tarot("death", "Death", "Every ending takes something with it.",
                "You need 1 sacrifice fewer to summon.",
                "When your creature is destroyed, you lose the top 3 cards of your deck.",
                r => { r.SacrificeDiscount += 1; r.CardsLostPerDestroyedCreature += 3; }),
            new Tarot("tower", "The Tower", "The tower loses a floor.",
                "Your traps work twice.", "You have only 2 creature zones.",
                r => { r.TrapActivations += 1; r.LostCreatureZones += 1; }),
            new Tarot("sun", "The Sun", "Overconfidence drops your guard.",
                "You start with 5 more Sanity.", "You cannot put your creatures in Guard stance.",
                r => { r.StartingSanity += 5; r.CanChooseGuard = false; })
        };

        public static Tarot Find(string id) => All.FirstOrDefault(t => t.Id == id);

        public void Apply(DuelistRules rules) => _change(rules);

        /// <summary>How many cards are laid out to choose from.</summary>
        public const int OfferSize = 3;

        /// <summary>Different random cards that are not already held. Fewer when not enough are left.</summary>
        public static List<Tarot> Offer(ICollection<string> held, Random random)
        {
            var left = All.Where(t => !held.Contains(t.Id)).ToList();
            var offer = new List<Tarot>();
            while (offer.Count < OfferSize && left.Count > 0)
            {
                var index = random.Next(left.Count);
                offer.Add(left[index]);
                left.RemoveAt(index);
            }
            return offer;
        }
    }
}
