using System;
using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>
    /// A card chosen between acts. It helps and hurts the player for the rest of the game, and can be
    /// upgraded once, at the end of a later act, instead of taking a new one.
    /// </summary>
    public class Tarot
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Meaning;
        public readonly string Boon;
        public readonly string Curse;
        /// <summary>The rule an upgrade adds. The boon and the curse stay as they are.</summary>
        public readonly string UpgradeText;
        private readonly Action<DuelistRules> _change;
        private readonly Action<DuelistRules> _upgrade;

        private Tarot(string id, string name, string meaning, string boon, string curse, Action<DuelistRules> change,
            string upgradeText, Action<DuelistRules> upgrade)
        {
            Id = id;
            Name = name;
            Meaning = meaning;
            Boon = boon;
            Curse = curse;
            _change = change;
            UpgradeText = upgradeText;
            _upgrade = upgrade;
        }

        public static readonly IReadOnlyList<Tarot> All = new[]
        {
            new Tarot("magician", "The Magician", "Every trick takes effort.",
                "You start with 1 more card.", "You can play only 1 spell each turn.",
                r => { r.OpeningHand += 1; r.SpellsPerTurn = 1; },
                "The spell you cast each turn happens twice.", r => r.SpellsHappenTwice = true),
            new Tarot("strength", "Strength", "Courage that never backs down.",
                "Your creature that destroys another in battle gets +1 Attack for good.",
                "Your creatures in Attack stance must attack if they can.",
                r => { r.AttackGainedPerBattleWin += 1; r.MustAttack = true; },
                "Your attacks break through Guard: the difference comes off your opponent's Sanity.",
                r => r.BreaksThroughGuard = true),
            new Tarot("hermit", "The Hermit", "The hermit acts alone.",
                "Your creatures have +2 Guard.", "Only 1 of your creatures can attack each turn.",
                r => { r.CreatureGuardBonus += 2; r.AttacksPerTurn = 1; },
                "While you have only one creature, it has +3 Attack and +3 Guard.",
                r => r.LoneCreatureBonus += 3),
            new Tarot("death", "Death", "Every ending takes something with it.",
                "You need 1 sacrifice fewer to summon.",
                "When your creature is destroyed, you lose the top 3 cards of your deck.",
                r => { r.SacrificeDiscount += 1; r.CardsLostPerDestroyedCreature += 3; },
                "Each creature you lose, sacrificed or destroyed, costs your opponent 2 Sanity.",
                r => r.SanityTakenPerLostCreature += 2),
            new Tarot("tower", "The Tower", "The tower loses a floor.",
                "Your traps work twice.", "You have only 2 creature zones.",
                r => { r.TrapActivations += 1; r.LostCreatureZones += 1; },
                "A trap that fires returns to your hand, so you can set it again.",
                r => r.TrapsReturnToHand = true),
            new Tarot("sun", "The Sun", "Overconfidence drops your guard.",
                "You start with 5 more Sanity.", "You cannot put your creatures in Guard stance.",
                r => { r.StartingSanity += 5; r.CanChooseGuard = false; },
                "Your creature that destroys another by attacking can attack again.",
                r => r.AttacksAgainAfterKill = true)
        };

        public static Tarot Find(string id) => All.FirstOrDefault(t => t.Id == id);

        public void Apply(DuelistRules rules, bool upgraded = false)
        {
            _change(rules);
            if (upgraded) _upgrade(rules);
        }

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
