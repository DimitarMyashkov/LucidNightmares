using System.Collections.Generic;
using LucidNightmares.Duel;
using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>A card you can edit in the Inspector. The duel engine gets a plain copy.</summary>
    [CreateAssetMenu(menuName = "Lucid Nightmares/Card", fileName = "NewCard")]
    public class CardAsset : ScriptableObject
    {
        public string id;
        public string displayName;
        public CardType type;
        [Range(1, 7)] public int level = 1;
        public int attack;
        public int guard;
        [TextArea] public string flavorText;
        public TrapTrigger trigger;
        public List<CardEffect> effects = new List<CardEffect>();
        public Sprite art;

        public CardDefinition ToDefinition() => new CardDefinition
        {
            Id = id,
            Name = displayName,
            Type = type,
            Level = type == CardType.Creature ? level : 0,
            Attack = attack,
            Guard = guard,
            FlavorText = flavorText,
            Trigger = trigger,
            Effects = new List<CardEffect>(effects)
        };
    }
}
