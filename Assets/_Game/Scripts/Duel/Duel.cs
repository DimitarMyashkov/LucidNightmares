using System;
using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>
    /// The whole rules engine for one duel. See Docs/DuelRules.md.
    /// Set it up, call Start, then keep calling Apply with one of LegalActions.
    /// </summary>
    public partial class Duel
    {
        public readonly DuelRules Rules;
        public readonly Duelist[] Players;
        public readonly List<DuelEvent> Log = new List<DuelEvent>();
        public event Action<DuelEvent> EventRaised;

        public int ActivePlayer { get; private set; }
        public int TurnNumber { get; private set; }
        public DuelPhase Phase { get; private set; } = DuelPhase.NotStarted;
        public DuelResult Result { get; private set; } = DuelResult.None;
        public bool IsOver => Result != DuelResult.None;

        public Duelist Active => Players[ActivePlayer];
        public Duelist Waiting => Players[1 - ActivePlayer];

        private readonly Random _random;
        private readonly Queue<Action> _queue = new Queue<Action>();
        private int _nextId = 1;

        /// <param name="shuffle">Tests turn this off to control the draw order: the first card listed is drawn first.</param>
        public Duel(DuelRules rules, DuelistSetup first, DuelistSetup second, int seed, bool shuffle = true)
        {
            Rules = rules;
            _random = new Random(seed);
            Players = new[] { CreateDuelist(0, first, shuffle), CreateDuelist(1, second, shuffle) };
        }

        private Duelist CreateDuelist(int index, DuelistSetup setup, bool shuffle)
        {
            var duelist = new Duelist(index, setup.Rules, Rules);
            var cards = setup.Deck.Select(card => new CardInstance(_nextId++, card, index)).ToList();

            if (shuffle)
            {
                for (var i = cards.Count - 1; i > 0; i--)
                {
                    var j = _random.Next(i + 1);
                    (cards[i], cards[j]) = (cards[j], cards[i]);
                }
            }
            else
            {
                cards.Reverse();
            }

            duelist.Deck.AddRange(cards);
            return duelist;
        }

        public void Start()
        {
            if (Phase != DuelPhase.NotStarted) throw new InvalidOperationException("The duel has already started.");

            Raise(DuelEventType.DuelStarted, 0);
            foreach (var player in Players) Draw(player, player.Rules.OpeningHand);
            CheckForWinner();
            if (!IsOver) BeginTurn(0);
        }

        // ---------------------------------------------------------------- Turn flow

        private void BeginTurn(int playerIndex)
        {
            ActivePlayer = playerIndex;
            TurnNumber++;
            Active.HasSummoned = false;
            Active.SpellsPlayedThisTurn = 0;
            Active.AttacksThisTurn = 0;
            foreach (var creature in Active.CreaturesOnBoard)
            {
                creature.HasAttacked = false;
                creature.StanceChanged = false;
            }
            Raise(DuelEventType.TurnStarted, ActivePlayer, amount: TurnNumber);

            if (TurnNumber > 1 || Rules.FirstTurnDraw)
            {
                Draw(Active, Active.Rules.CardsPerDraw);
                CheckForWinner();
                if (IsOver) return;
            }

            SetPhase(DuelPhase.Main);
            QueueTurnStartEffects(Active);
            Resolve();
        }

        private void EndTurn()
        {
            if (Active.Hand.Count > Active.Rules.HandLimit)
            {
                SetPhase(DuelPhase.End);
                return;
            }
            FinishTurn();
        }

        private void FinishTurn()
        {
            foreach (var creature in Players.SelectMany(p => p.CreaturesOnBoard))
            {
                creature.TempAttack = 0;
                creature.TempGuard = 0;
            }
            ReturnBorrowed();
            BeginTurn(1 - ActivePlayer);
        }

        private void SetPhase(DuelPhase phase)
        {
            Phase = phase;
            Raise(DuelEventType.PhaseChanged, ActivePlayer, amount: (int)phase);
        }

        // ---------------------------------------------------------------- Queries

        public Creature FindCreature(int id) =>
            id == 0 ? null : Players.SelectMany(p => p.CreaturesOnBoard).FirstOrDefault(c => c.Id == id);

        public int AttackOf(Creature creature) =>
            Math.Max(0, creature.Card.Attack + creature.AttackBonus + creature.TempAttack + AuraFor(creature, false) +
                        Players[creature.Controller].Rules.CreatureAttackBonus + LoneBonus(creature));

        public int GuardOf(Creature creature) =>
            Math.Max(0, creature.Card.Guard + creature.GuardBonus + creature.TempGuard + AuraFor(creature, true) +
                        Players[creature.Controller].Rules.CreatureGuardBonus + LoneBonus(creature));

        private int LoneBonus(Creature creature)
        {
            var owner = Players[creature.Controller];
            return owner.CreaturesOnBoard.Count() == 1 ? owner.Rules.LoneCreatureBonus : 0;
        }

        private int AuraFor(Creature creature, bool guard)
        {
            var total = 0;
            foreach (var player in Players)
            {
                var wanted = player.Index == creature.Controller ? EffectTarget.AllOwnCreatures : EffectTarget.AllEnemyCreatures;
                foreach (var source in player.SpellTraps)
                {
                    if (source == null || source.Card.Type != CardType.LingeringSpell) continue;
                    foreach (var effect in source.Card.Effects)
                    {
                        if (effect.timing == EffectTiming.Continuous && effect.kind == EffectKind.ModifyStats &&
                            effect.target == wanted)
                        {
                            total += guard ? effect.guardAmount : effect.amount;
                        }
                    }
                }
            }
            return total;
        }

        // ---------------------------------------------------------------- Events and winning

        private void Raise(DuelEventType type, int player, CardInstance card = null, int targetId = 0, int amount = 0)
        {
            var duelEvent = new DuelEvent(type, player, card, targetId, amount);
            Log.Add(duelEvent);
            EventRaised?.Invoke(duelEvent);
        }

        private void CheckForWinner()
        {
            if (IsOver) return;

            var firstLost = Players[0].Sanity <= 0 || Players[0].DeckedOut;
            var secondLost = Players[1].Sanity <= 0 || Players[1].DeckedOut;
            if (!firstLost && !secondLost) return;

            Result = firstLost && secondLost ? DuelResult.Draw
                : firstLost ? DuelResult.SecondWins
                : DuelResult.FirstWins;
            _queue.Clear();
            Phase = DuelPhase.Finished;
            Raise(DuelEventType.DuelEnded, ActivePlayer, amount: (int)Result);
        }

        /// <summary>Runs waiting effects in order. A winner is checked after each whole card.</summary>
        private void Resolve()
        {
            CheckForWinner();
            while (_queue.Count > 0 && !IsOver)
            {
                _queue.Dequeue().Invoke();
                CheckForWinner();
            }
        }
    }
}
