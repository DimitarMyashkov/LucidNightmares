namespace LucidNightmares.Duel
{
    public enum DuelEventType
    {
        DuelStarted,
        TurnStarted,
        PhaseChanged,
        CardDrawn,
        CreatureSummoned,
        CreatureSacrificed,
        SpellCast,
        CardSet,
        TrapFired,
        StanceChanged,
        AttackDeclared,
        AttackCancelled,
        SanityChanged,
        StatsChanged,
        CreatureDestroyed,
        ReturnedToHand,
        CardDiscarded,
        CardLost,
        DuelEnded,
        /// <summary>A creature changes side. Amount 1 means it is going back.</summary>
        ControlChanged,
        /// <summary>A creature that would have been destroyed stays.</summary>
        CreatureSaved
    }

    /// <summary>One thing that happened. The duel screen animates these and the Devil counts them.</summary>
    public readonly struct DuelEvent
    {
        public readonly DuelEventType Type;
        public readonly int Player;
        public readonly CardInstance Card;
        public readonly int TargetId;
        public readonly int Amount;

        public DuelEvent(DuelEventType type, int player, CardInstance card = null, int targetId = 0, int amount = 0)
        {
            Type = type;
            Player = player;
            Card = card;
            TargetId = targetId;
            Amount = amount;
        }

        public override string ToString() => $"{Type} p{Player} {Card} target={TargetId} amount={Amount}";
    }
}
