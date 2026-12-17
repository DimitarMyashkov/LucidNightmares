using System;
using System.Linq;

namespace LucidNightmares.Duel
{
    public enum ActionType { Summon, CastSpell, SetCard, ChangeStance, Attack, EnterBattle, EndBattle, EndTurn, Discard }

    /// <summary>Something the active duelist can do. Two actions with the same values are equal.</summary>
    public sealed class DuelAction : IEquatable<DuelAction>
    {
        public readonly ActionType Type;
        /// <summary>The card being played or discarded, or the creature attacking or changing stance.</summary>
        public readonly int CardId;
        /// <summary>Chosen creature. 0 means none; for attacks it means a direct attack.</summary>
        public readonly int TargetId;
        public readonly Stance Stance;
        /// <summary>
        /// The zone (0 is leftmost) a summoned or placed card goes to. -1 means no zone applies, or, when
        /// passed to Apply, "the leftmost free one".
        /// </summary>
        public readonly int Zone;
        /// <summary>Creature ids given up for a summon, in ascending order.</summary>
        public readonly int[] Sacrifices;

        private DuelAction(ActionType type, int cardId = 0, int targetId = 0, Stance stance = Stance.Attack,
            int[] sacrifices = null, int zone = -1)
        {
            Zone = zone;
            Type = type;
            CardId = cardId;
            TargetId = targetId;
            Stance = stance;
            Sacrifices = sacrifices == null ? Array.Empty<int>() : sacrifices.OrderBy(i => i).ToArray();
        }

        public static DuelAction Summon(int cardId, Stance stance, int[] sacrifices = null, int targetId = 0,
            int zone = -1) =>
            new DuelAction(ActionType.Summon, cardId, targetId, stance, sacrifices, zone);

        public static DuelAction CastSpell(int cardId, int targetId = 0) =>
            new DuelAction(ActionType.CastSpell, cardId, targetId);

        public static DuelAction SetCard(int cardId, int zone = -1) =>
            new DuelAction(ActionType.SetCard, cardId, zone: zone);

        public static DuelAction ChangeStance(int creatureId) => new DuelAction(ActionType.ChangeStance, creatureId);

        public static DuelAction Attack(int attackerId, int targetId = 0) =>
            new DuelAction(ActionType.Attack, attackerId, targetId);

        public static DuelAction EnterBattle() => new DuelAction(ActionType.EnterBattle);

        /// <summary>Leaves the battle for the second main phase.</summary>
        public static DuelAction EndBattle() => new DuelAction(ActionType.EndBattle);

        public static DuelAction EndTurn() => new DuelAction(ActionType.EndTurn);

        public static DuelAction Discard(int cardId) => new DuelAction(ActionType.Discard, cardId);

        /// <summary>The same action without saying where the card goes.</summary>
        public DuelAction WithoutZone() => new DuelAction(Type, CardId, TargetId, Stance, Sacrifices);

        public bool Equals(DuelAction other) =>
            other != null && Type == other.Type && CardId == other.CardId && TargetId == other.TargetId &&
            Stance == other.Stance && Zone == other.Zone && Sacrifices.SequenceEqual(other.Sacrifices);

        public override bool Equals(object obj) => Equals(obj as DuelAction);

        public override int GetHashCode() => ((int)Type * 397) ^ (CardId * 31) ^ TargetId ^ ((int)Stance << 20);

        public override string ToString() =>
            $"{Type} card={CardId} target={TargetId} {Stance} zone={Zone} [{string.Join(",", Sacrifices)}]";
    }
}
