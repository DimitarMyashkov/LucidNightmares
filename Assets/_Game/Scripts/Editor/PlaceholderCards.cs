using System.Collections.Generic;
using System.IO;
using System.Linq;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using UnityEditor;
using UnityEngine;

namespace LucidNightmares.EditorTools
{
    /// <summary>
    /// The first 30 cards and two decks. Only missing assets are created, so edits
    /// made in the Inspector afterwards are kept.
    /// </summary>
    public static class PlaceholderCards
    {
        private const string CardFolder = "Assets/_Game/Data/Cards";
        private const string DeckFolder = "Assets/_Game/Data/Decks";

        private static readonly Color CreatureColor = new Color32(150, 92, 60, 255);
        private static readonly Color SpellColor = new Color32(52, 128, 118, 255);
        private static readonly Color LingeringColor = new Color32(72, 100, 168, 255);
        private static readonly Color TrapColor = new Color32(146, 58, 118, 255);

        [MenuItem("Lucid Nightmares/Create Missing Placeholder Cards")]
        public static void Build()
        {
            Directory.CreateDirectory(CardFolder);
            Directory.CreateDirectory(DeckFolder);
            AssetDatabase.Refresh();

            // Level 1-3: no sacrifice.
            Creature("candle_wisp", "Candle Wisp", 1, 1, 2, "It stays lit while you stay awake.");
            Creature("gnawing_doubt", "Gnawing Doubt", 1, 2, 1, "Did you really earn that trophy?");
            Creature("pillow_mite", "Pillow Mite", 1, 1, 1, "Small enough to live in your ear.",
                E(EffectTiming.OnDestroyed, EffectKind.Draw, EffectTarget.You, 1));
            Creature("hollow_usher", "Hollow Usher", 2, 2, 2, "This way, champion.");
            Creature("lost_umpire", "Lost Umpire", 2, 1, 3, "Still looking for the rule you broke.");
            Creature("clockwork_insomniac", "Clockwork Insomniac", 2, 2, 1, "Tick. Tick. Still awake?",
                E(EffectTiming.OnSummon, EffectKind.Damage, EffectTarget.Opponent, 1));
            Creature("weeping_lantern", "Weeping Lantern", 2, 1, 3, "Its light is warm, at least.",
                E(EffectTiming.OnSummon, EffectKind.Heal, EffectTarget.You, 2));
            Creature("paper_shade", "Paper Shade", 3, 3, 2, "Folded from old score sheets.");
            Creature("drowsy_bailiff", "Drowsy Bailiff", 3, 2, 4, "Sleeps on his feet, mostly.");
            Creature("card_cutter", "Card Cutter Imp", 3, 3, 1, "It was only a little cheating.",
                E(EffectTiming.OnAttack, EffectKind.ModifyStats, EffectTarget.ThisCreature, 1));
            Creature("grudge_hound", "Grudge Hound", 3, 2, 2, "It remembers every loss.",
                E(EffectTiming.OnSummon, EffectKind.ModifyStats, EffectTarget.ChosenEnemyCreature, -1, -1));
            Creature("threadbare_jester", "Threadbare Jester", 3, 3, 3, "Laughs a second too late.");

            // Level 4-5: one sacrifice. Level 6-7: two.
            Creature("night_mare", "Night Mare", 4, 4, 3, "She always finds the way to your bed.");
            Creature("sore_loser", "The Sore Loser", 4, 5, 2, "Best of three. Best of five. Best of...",
                E(EffectTiming.OnSummon, EffectKind.ChangeStance, EffectTarget.ChosenEnemyCreature));
            Creature("toll_keeper", "Toll Keeper", 5, 5, 4, "Everyone pays to cross.");
            Creature("mirror_duelist", "Mirror Duelist", 5, 4, 5, "Your moves, your face, not your eyes.",
                E(EffectTiming.OnSummon, EffectKind.Draw, EffectTarget.You, 1));
            Creature("runner_up", "The Runner-Up", 6, 6, 5, "Second place, every single time.",
                E(EffectTiming.OnSummon, EffectKind.Destroy, EffectTarget.ChosenEnemyCreature));
            Creature("sleep_ferryman", "Ferryman of Sleep", 7, 7, 6, "No one rows back.",
                E(EffectTiming.OnSummon, EffectKind.ReturnToHand, EffectTarget.AllEnemyCreatures));

            Spell("cold_sweat", "Cold Sweat", "You wake, but not quite.",
                E(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 2));
            Spell("warm_milk", "Warm Milk", "Mum's recipe.",
                E(EffectTiming.OnPlay, EffectKind.Heal, EffectTarget.You, 3));
            Spell("night_reading", "Night Reading", "Just one more page.",
                E(EffectTiming.OnPlay, EffectKind.Draw, EffectTarget.You, 2));
            Spell("sudden_fall", "Sudden Fall", "The floor is gone.",
                E(EffectTiming.OnPlay, EffectKind.Destroy, EffectTarget.ChosenEnemyCreature));
            Spell("second_wind", "Second Wind", "Not finished yet.",
                E(EffectTiming.OnPlay, EffectKind.ModifyStats, EffectTarget.ChosenOwnCreature, 3));
            Spell("toss_and_turn", "Toss and Turn", "Nobody can settle.",
                E(EffectTiming.OnPlay, EffectKind.ChangeStance, EffectTarget.AllEnemyCreatures));

            Card("night_light", "Night Light", CardType.LingeringSpell, "A small brave glow.", TrapTrigger.None,
                E(EffectTiming.Continuous, EffectKind.ModifyStats, EffectTarget.AllOwnCreatures, 0, 1));
            Card("restless_dream", "Restless Dream", CardType.LingeringSpell, "Round and round.", TrapTrigger.None,
                E(EffectTiming.TurnStart, EffectKind.Damage, EffectTarget.Opponent, 1));

            Card("falling_sensation", "Falling Sensation", CardType.Trap, "Your leg kicks.", TrapTrigger.EnemyAttacks,
                E(EffectTiming.OnPlay, EffectKind.Destroy, EffectTarget.TriggeringCreature));
            Card("alarm_clock", "Alarm Clock", CardType.Trap, "Not now!", TrapTrigger.EnemyAttacks,
                E(EffectTiming.OnPlay, EffectKind.ModifyStats, EffectTarget.TriggeringCreature, -2));
            Card("sleep_paralysis", "Sleep Paralysis", CardType.Trap, "You cannot move.", TrapTrigger.EnemySummons,
                new CardEffect(EffectTiming.OnPlay, EffectKind.ModifyStats, EffectTarget.TriggeringCreature, -2, 0,
                    EffectDuration.Permanent));
            Card("sleep_talking", "Talking in Your Sleep", CardType.Trap, "What did you just admit?",
                TrapTrigger.EnemyPlaysSpell,
                E(EffectTiming.OnPlay, EffectKind.Damage, EffectTarget.Opponent, 2));

            // Each soul's card at its three stages: the same creature, with a different and weaker power.
            Soul("soul_limbo_1", "Soul of Limbo", 4, 4, 1f,
                E(EffectTiming.Continuous, EffectKind.Shield, EffectTarget.You));
            Soul("soul_limbo_2", "Soul of Limbo, fraying", 4, 4, 0.7f,
                E(EffectTiming.Continuous, EffectKind.Substitute, EffectTarget.You));
            Soul("soul_limbo_3", "Soul of Limbo, hollow", 4, 4, 0.45f,
                E(EffectTiming.OnDestroyed, EffectKind.Recover, EffectTarget.You, 1));
            Soul("soul_greed_1", "Soul of Greed", 4, 3, 1f,
                new CardEffect(EffectTiming.OnSummon, EffectKind.TakeControl, EffectTarget.ChosenEnemyCreature, 0, 0,
                    EffectDuration.Permanent));
            Soul("soul_greed_2", "Soul of Greed, fraying", 4, 3, 0.7f,
                E(EffectTiming.OnSummon, EffectKind.TakeControl, EffectTarget.ChosenEnemyCreature));
            Soul("soul_greed_3", "Soul of Greed, hollow", 4, 3, 0.45f,
                E(EffectTiming.OnSummon, EffectKind.Discard, EffectTarget.Opponent, 1));

            Deck("starter", "The Champion's Deck",
                ("candle_wisp", 2), ("hollow_usher", 2), ("lost_umpire", 1), ("weeping_lantern", 1),
                ("paper_shade", 2), ("drowsy_bailiff", 1), ("night_mare", 2), ("mirror_duelist", 1),
                ("runner_up", 1), ("cold_sweat", 1), ("night_reading", 1), ("sudden_fall", 1),
                ("second_wind", 1), ("night_light", 1), ("alarm_clock", 2));
            Deck("limbo_fiends", "Fiends of Limbo",
                ("gnawing_doubt", 2), ("pillow_mite", 2), ("clockwork_insomniac", 2), ("card_cutter", 2),
                ("grudge_hound", 2), ("threadbare_jester", 1), ("sore_loser", 1), ("toll_keeper", 1),
                ("cold_sweat", 2), ("toss_and_turn", 1), ("restless_dream", 1), ("sleep_paralysis", 1),
                ("sleep_talking", 1), ("falling_sensation", 1));

            Deck("tutorial_rival", "The Rival's Deck",
                ("candle_wisp", 2), ("pillow_mite", 2), ("gnawing_doubt", 2), ("hollow_usher", 2), ("lost_umpire", 2),
                ("weeping_lantern", 2), ("paper_shade", 2), ("warm_milk", 2), ("night_reading", 2),
                ("second_wind", 2));
            Deck("limbo_wanderers", "Wanderers of Limbo",
                ("candle_wisp", 2), ("lost_umpire", 2), ("drowsy_bailiff", 2), ("weeping_lantern", 2),
                ("night_mare", 2), ("threadbare_jester", 2), ("night_light", 2), ("sleep_paralysis", 2),
                ("cold_sweat", 2), ("night_reading", 2));
            Deck("limbo_soul", "A Soul of Limbo",
                ("hollow_usher", 2), ("paper_shade", 2), ("grudge_hound", 2), ("night_mare", 2), ("toll_keeper", 2),
                ("mirror_duelist", 2), ("sudden_fall", 2), ("second_wind", 2), ("falling_sensation", 2),
                ("night_light", 2));
            Deck("greed_hoarders", "The Hoarders",
                ("gnawing_doubt", 2), ("card_cutter", 2), ("clockwork_insomniac", 2), ("paper_shade", 2),
                ("sore_loser", 2), ("toll_keeper", 2), ("night_reading", 2), ("cold_sweat", 2),
                ("alarm_clock", 2), ("toss_and_turn", 2));
            Deck("greed_collectors", "The Collectors",
                ("pillow_mite", 2), ("threadbare_jester", 2), ("card_cutter", 2), ("night_mare", 2),
                ("mirror_duelist", 2), ("runner_up", 2), ("second_wind", 2), ("sudden_fall", 2),
                ("sleep_talking", 2), ("falling_sensation", 2));
            Deck("greed_soul", "A Soul of Greed",
                ("paper_shade", 2), ("grudge_hound", 2), ("night_mare", 2), ("sore_loser", 2), ("toll_keeper", 2),
                ("runner_up", 2), ("sleep_ferryman", 2), ("sudden_fall", 2), ("cold_sweat", 2), ("restless_dream", 2));
            // The Devil answers the way you play.
            Deck("devil_vs_creatures", "The Devil: No Army Stands",
                ("card_cutter", 2), ("night_mare", 2), ("sore_loser", 2), ("toll_keeper", 2), ("runner_up", 2),
                ("sleep_ferryman", 2), ("sudden_fall", 2), ("falling_sensation", 2), ("alarm_clock", 2),
                ("sleep_paralysis", 2));
            Deck("devil_vs_spells", "The Devil: Not a Word",
                ("paper_shade", 2), ("threadbare_jester", 2), ("night_mare", 2), ("toll_keeper", 2),
                ("mirror_duelist", 2), ("runner_up", 2), ("sleep_talking", 2), ("night_light", 2),
                ("cold_sweat", 2), ("night_reading", 2));
            Deck("devil_vs_traps", "The Devil: Nothing to Catch",
                ("clockwork_insomniac", 2), ("card_cutter", 2), ("night_mare", 2), ("toll_keeper", 2),
                ("runner_up", 2), ("cold_sweat", 2), ("restless_dream", 2), ("sudden_fall", 2),
                ("toss_and_turn", 2), ("sore_loser", 2));

            AssetDatabase.SaveAssets();
        }

        private static CardEffect E(EffectTiming timing, EffectKind kind, EffectTarget target, int amount = 0,
            int guard = 0) => new CardEffect(timing, kind, target, amount, guard);

        private static void Creature(string id, string name, int level, int attack, int guard, string flavor,
            params CardEffect[] effects)
        {
            Save(id, name, CardType.Creature, flavor, TrapTrigger.None, CreatureColor, effects, card =>
            {
                card.level = level;
                card.attack = attack;
                card.guard = guard;
            });
        }

        private static void Soul(string id, string name, int attack, int guard, float strength,
            params CardEffect[] effects)
        {
            var colour = Color.Lerp(new Color32(74, 70, 82, 255), new Color32(190, 170, 235, 255), strength);
            Save(id, name, CardType.Creature, "", TrapTrigger.None, colour, effects, card =>
            {
                card.level = 4;
                card.attack = attack;
                card.guard = guard;
            });
        }

        private static void Spell(string id, string name, string flavor, params CardEffect[] effects) =>
            Save(id, name, CardType.Spell, flavor, TrapTrigger.None, SpellColor, effects, null);

        private static void Card(string id, string name, CardType type, string flavor, TrapTrigger trigger,
            params CardEffect[] effects) =>
            Save(id, name, type, flavor, trigger, type == CardType.Trap ? TrapColor : LingeringColor, effects, null);

        private static void Save(string id, string name, CardType type, string flavor, TrapTrigger trigger, Color color,
            IEnumerable<CardEffect> effects, System.Action<CardAsset> extra)
        {
            var art = PlaceholderArt.CardArt(id, color);
            var path = $"{CardFolder}/{id}.asset";
            if (File.Exists(path)) return;

            var card = ScriptableObject.CreateInstance<CardAsset>();
            card.id = id;
            card.displayName = name;
            card.type = type;
            card.flavorText = flavor;
            card.trigger = trigger;
            card.effects = effects.ToList();
            card.art = art;
            extra?.Invoke(card);
            AssetDatabase.CreateAsset(card, path);
        }

        private static void Deck(string file, string name, params (string id, int count)[] cards)
        {
            var path = $"{DeckFolder}/{file}.asset";
            if (File.Exists(path)) return;

            var deck = ScriptableObject.CreateInstance<DeckAsset>();
            deck.displayName = name;
            deck.entries = cards.Select(c => new DeckAsset.Entry
            {
                card = AssetDatabase.LoadAssetAtPath<CardAsset>($"{CardFolder}/{c.id}.asset"),
                count = c.count
            }).ToList();
            AssetDatabase.CreateAsset(deck, path);
        }
    }
}
