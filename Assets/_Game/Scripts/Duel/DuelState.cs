using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    public enum DuelPhase { NotStarted, Main, Battle, SecondMain, End, Finished }

    public enum DuelResult { None, FirstWins, SecondWins, Draw }

    /// <summary>One physical copy of a card in this duel. Ids start at 1; 0 means "no card".</summary>
    public class CardInstance
    {
        public readonly int Id;
        public readonly CardDefinition Card;
        public readonly int Owner;

        public CardInstance(int id, CardDefinition card, int owner)
        {
            Id = id;
            Card = card;
            Owner = owner;
        }

        /// <summary>In a Spell/Trap zone only a Lingering Spell lies face up.</summary>
        public bool IsSetFaceDown => Card.Type != CardType.LingeringSpell;

        public override string ToString() => $"{Card.Name}#{Id}";
    }

    /// <summary>A creature on the board. Stat changes live here, not on the card.</summary>
    public class Creature
    {
        public readonly CardInstance Source;
        public Stance Stance;
        public int SummonedTurn;
        public bool HasAttacked;
        public bool StanceChanged;
        public int AttackBonus;
        public int GuardBonus;
        public int TempAttack;
        public int TempGuard;
        /// <summary>The side it fights for. The card's owner is <c>Source.Owner</c>.</summary>
        public int Controller;
        /// <summary>Borrowed creatures go back to their owner when the turn ends.</summary>
        public bool ReturnsAtTurnEnd;

        public Creature(CardInstance source, Stance stance, int turn)
        {
            Source = source;
            Stance = stance;
            SummonedTurn = turn;
            Controller = source.Owner;
        }

        public int Id => Source.Id;
        public CardDefinition Card => Source.Card;
    }

    public class Duelist
    {
        public readonly int Index;
        public readonly DuelistRules Rules;
        public int Sanity;
        public bool HasSummoned;
        public bool DeckedOut;
        public int SpellsPlayedThisTurn;
        public int AttacksThisTurn;

        /// <summary>The top of the deck is the end of the list.</summary>
        public readonly List<CardInstance> Deck = new List<CardInstance>();
        public readonly List<CardInstance> Hand = new List<CardInstance>();
        public readonly List<CardInstance> Discard = new List<CardInstance>();
        public readonly Creature[] Creatures;
        /// <summary>Traps and spells set face down, and Lingering Spells face up.</summary>
        public readonly CardInstance[] SpellTraps;

        public Duelist(int index, DuelistRules rules, DuelRules shared)
        {
            Index = index;
            Rules = rules;
            Sanity = rules.StartingSanity;
            Creatures = new Creature[shared.CreatureZones - rules.LostCreatureZones];
            SpellTraps = new CardInstance[shared.SpellTrapZones];
        }

        public IEnumerable<Creature> CreaturesOnBoard => Creatures.Where(c => c != null);
        public bool HasFreeCreatureZone => Creatures.Any(c => c == null);
        public bool HasFreeSpellTrapZone => SpellTraps.Any(c => c == null);
        /// <summary>A card in hand or in a Spell/Trap zone, or null.</summary>
        public CardInstance FindPlayable(int id) =>
            Hand.Concat(SpellTraps).FirstOrDefault(c => c != null && c.Id == id);
        public bool CanPlaySpell => SpellsPlayedThisTurn < Rules.SpellsPerTurn;
        public bool CanStillAttack => AttacksThisTurn < Rules.AttacksPerTurn;
    }
}
