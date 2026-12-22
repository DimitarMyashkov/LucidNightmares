using System;
using System.Collections.Generic;

namespace LucidNightmares.Duel
{
    public enum CardType { Creature, Spell, LingeringSpell, Trap }

    public enum Stance { Attack, Guard }

    /// <summary>When an effect happens. OnPlay is used by spells and traps.</summary>
    public enum EffectTiming { OnPlay, OnSummon, OnDestroyed, OnAttack, OnAttacked, TurnStart, Continuous }

    /// <summary>Cards store these as numbers, so new kinds go at the end.</summary>
    public enum EffectKind
    {
        Damage, Heal, Draw, Discard, ModifyStats, Destroy, ReturnToHand, ChangeStance,
        /// <summary>The target joins your side: for good, or until the turn ends.</summary>
        TakeControl,
        /// <summary>Your strongest discarded creature returns to your hand.</summary>
        Recover,
        /// <summary>Continuous: your other creatures cannot be destroyed.</summary>
        Shield,
        /// <summary>Continuous: this is destroyed in place of another creature of yours.</summary>
        Substitute
    }

    /// <summary>Who or what an effect applies to, seen from the card's controller.</summary>
    public enum EffectTarget
    {
        You,
        Opponent,
        ThisCreature,
        ChosenEnemyCreature,
        ChosenOwnCreature,
        AllEnemyCreatures,
        AllOwnCreatures,
        TriggeringCreature
    }

    public enum EffectDuration { EndOfTurn, Permanent }

    public enum TrapTrigger { None, EnemyAttacks, EnemySummons, EnemyPlaysSpell }

    /// <summary>One building block of a card's effect. Public fields so Unity can serialize it.</summary>
    [Serializable]
    public class CardEffect
    {
        public EffectTiming timing;
        public EffectKind kind;
        public EffectTarget target;
        /// <summary>Damage, heal, card count, or Attack change.</summary>
        public int amount;
        /// <summary>Guard change, only used by ModifyStats.</summary>
        public int guardAmount;
        public EffectDuration duration;

        public CardEffect() { }

        public CardEffect(EffectTiming timing, EffectKind kind, EffectTarget target, int amount = 0,
            int guardAmount = 0, EffectDuration duration = EffectDuration.EndOfTurn)
        {
            this.timing = timing;
            this.kind = kind;
            this.target = target;
            this.amount = amount;
            this.guardAmount = guardAmount;
            this.duration = duration;
        }

        public bool NeedsChosenTarget =>
            target == EffectTarget.ChosenEnemyCreature || target == EffectTarget.ChosenOwnCreature;
    }

    /// <summary>The printed card. Never changes during a duel.</summary>
    public class CardDefinition
    {
        public string Id;
        public string Name;
        public CardType Type;
        public int Level;
        public int Attack;
        public int Guard;
        public string FlavorText = "";
        public TrapTrigger Trigger;
        public List<CardEffect> Effects = new List<CardEffect>();

        public override string ToString() => Name;
    }
}
