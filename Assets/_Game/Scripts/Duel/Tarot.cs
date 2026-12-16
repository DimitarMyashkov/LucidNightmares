using System;
using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>A card drawn between acts. It helps and hurts the player for the rest of the game.</summary>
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
            new Tarot("magician", "The Magician", "Skill and resources, paid for with effort.",
                "You start with 1 more card.", "You start with 4 less Sanity.",
                r => { r.OpeningHand += 1; r.StartingSanity -= 4; }),
            new Tarot("strength", "Strength", "Courage that forgets to be careful.",
                "Your creatures have +1 Attack.", "Your creatures have -1 Guard.",
                r => { r.CreatureAttackBonus += 1; r.CreatureGuardBonus -= 1; }),
            new Tarot("hermit", "The Hermit", "Withdrawal: safe, but with less to work with.",
                "Your creatures have +2 Guard.", "You start with 1 card fewer.",
                r => { r.CreatureGuardBonus += 2; r.OpeningHand -= 1; }),
            new Tarot("death", "Death", "An ending that makes room for something new.",
                "You need 1 sacrifice fewer to summon.", "You start with 5 less Sanity.",
                r => { r.SacrificeDiscount += 1; r.StartingSanity -= 5; }),
            new Tarot("tower", "The Tower", "Sudden collapse, for you and for them.",
                "Your traps work twice.", "You start with 5 less Sanity.",
                r => { r.TrapActivations += 1; r.StartingSanity -= 5; }),
            new Tarot("sun", "The Sun", "Warmth and confidence that drop their guard.",
                "You start with 5 more Sanity.", "Your hand limit is 2 lower.",
                r => { r.StartingSanity += 5; r.HandLimit -= 2; })
        };

        public static Tarot Find(string id) => All.FirstOrDefault(t => t.Id == id);

        public void Apply(DuelistRules rules) => _change(rules);

        /// <summary>A random card that is not already held, or null when all are held.</summary>
        public static Tarot Draw(ICollection<string> held, Random random)
        {
            var left = All.Where(t => !held.Contains(t.Id)).ToList();
            return left.Count == 0 ? null : left[random.Next(left.Count)];
        }
    }
}
