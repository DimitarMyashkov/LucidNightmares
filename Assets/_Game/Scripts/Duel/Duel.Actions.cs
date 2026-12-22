using System;
using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    public partial class Duel
    {
        /// <summary>Everything the active duelist may do right now.</summary>
        public List<DuelAction> LegalActions()
        {
            var actions = new List<DuelAction>();
            if (IsOver) return actions;

            switch (Phase)
            {
                case DuelPhase.Main:
                case DuelPhase.SecondMain:
                    AddMainPhaseActions(actions);
                    break;
                case DuelPhase.Battle:
                    AddAttacks(actions);
                    if (MustStillAttack) break;
                    actions.Add(DuelAction.EndBattle());
                    actions.Add(DuelAction.EndTurn());
                    break;
                case DuelPhase.End:
                    actions.AddRange(Active.Hand.Select(card => DuelAction.Discard(card.Id)));
                    break;
            }
            return actions;
        }

        private bool CanAttackThisTurn => TurnNumber > 1 || Rules.FirstTurnAttack;

        private bool HasReadyAttacker => CanAttackThisTurn && Active.CanStillAttack &&
                                         Active.CreaturesOnBoard.Any(c => c.Stance == Stance.Attack && !c.HasAttacked);

        /// <summary>True while a rule keeps the active duelist from leaving Main phase 1 or Battle.</summary>
        public bool MustStillAttack => !IsOver && Active.Rules.MustAttack &&
                                       (Phase == DuelPhase.Main || Phase == DuelPhase.Battle) && HasReadyAttacker;

        private void AddMainPhaseActions(List<DuelAction> actions)
        {
            foreach (var card in Active.Hand)
            {
                switch (card.Card.Type)
                {
                    case CardType.Creature:
                        AddSummons(actions, card);
                        break;
                    case CardType.Spell:
                        if (Active.CanPlaySpell) AddSpell(actions, card);
                        AddPlaces(actions, card);
                        break;
                    case CardType.LingeringSpell:
                        if (Active.CanPlaySpell) AddPlaces(actions, card);
                        break;
                    default:
                        AddPlaces(actions, card);
                        break;
                }
            }

            if (Active.CanPlaySpell)
                foreach (var card in Active.SpellTraps)
                    if (card != null && card.Card.Type == CardType.Spell) AddSpell(actions, card);

            foreach (var creature in Active.CreaturesOnBoard)
            {
                if (!creature.StanceChanged && !creature.HasAttacked && creature.SummonedTurn != TurnNumber &&
                    (creature.Stance == Stance.Guard || Active.Rules.CanChooseGuard))
                    actions.Add(DuelAction.ChangeStance(creature.Id));
            }

            if (Phase == DuelPhase.Main && HasReadyAttacker) actions.Add(DuelAction.EnterBattle());

            if (!MustStillAttack) actions.Add(DuelAction.EndTurn());
        }

        private void AddSummons(List<DuelAction> actions, CardInstance card)
        {
            if (Active.HasSummoned) return;

            var needed = Math.Max(0, Rules.SacrificesFor(card.Card.Level) - Active.Rules.SacrificeDiscount);
            // With a full board, a small creature may still take the place of one that is given up.
            if (needed == 0 && !Active.HasFreeCreatureZone) needed = 1;

            var onBoard = Active.CreaturesOnBoard.Select(c => c.Id).ToList();
            foreach (var sacrifices in Combinations(onBoard, needed))
            {
                var targets = ChosenTargets(card.Card, EffectTiming.OnSummon, sacrifices);
                // A creature can still be summoned when its effect has nothing to aim at.
                if (targets == null || targets.Count == 0) targets = new List<int> { 0 };
                // Taking a creature needs a zone for it, besides the one the summoned creature fills.
                var room = Active.Creatures.Count(c => c == null) + sacrifices.Length - 1;
                if (room < 1 && card.Card.Effects.Any(e =>
                        e.timing == EffectTiming.OnSummon && e.kind == EffectKind.TakeControl))
                    targets = new List<int> { 0 };
                // Free zones, counting the ones the sacrifices are about to leave.
                var zones = Enumerable.Range(0, Active.Creatures.Length)
                    .Where(z => Active.Creatures[z] == null || sacrifices.Contains(Active.Creatures[z].Id))
                    .ToList();

                foreach (var target in targets)
                {
                    var stances = Active.Rules.CanChooseGuard
                        ? new[] { Stance.Attack, Stance.Guard }
                        : new[] { Stance.Attack };
                    foreach (var stance in stances)
                        actions.AddRange(zones.Select(zone =>
                            DuelAction.Summon(card.Id, stance, sacrifices, target, zone)));
                }
            }
        }

        private void AddPlaces(List<DuelAction> actions, CardInstance card)
        {
            for (var zone = 0; zone < Active.SpellTraps.Length; zone++)
                if (Active.SpellTraps[zone] == null) actions.Add(DuelAction.SetCard(card.Id, zone));
        }

        private void AddSpell(List<DuelAction> actions, CardInstance card)
        {
            var targets = ChosenTargets(card.Card, EffectTiming.OnPlay, null);
            if (targets == null)
                actions.Add(DuelAction.CastSpell(card.Id));
            else
                actions.AddRange(targets.Select(target => DuelAction.CastSpell(card.Id, target)));
        }

        /// <summary>Null when the card asks for no target; otherwise the creatures that can be picked.</summary>
        private List<int> ChosenTargets(CardDefinition card, EffectTiming timing, int[] excluded)
        {
            var effect = card.Effects.FirstOrDefault(e => e.timing == timing && e.NeedsChosenTarget);
            if (effect == null) return null;

            var side = effect.target == EffectTarget.ChosenEnemyCreature ? Waiting : Active;
            return side.CreaturesOnBoard
                .Select(c => c.Id)
                .Where(id => excluded == null || !excluded.Contains(id))
                .ToList();
        }

        private void AddAttacks(List<DuelAction> actions)
        {
            if (!CanAttackThisTurn || !Active.CanStillAttack) return;

            var defenders = Waiting.CreaturesOnBoard.ToList();
            foreach (var attacker in Active.CreaturesOnBoard)
            {
                if (attacker.Stance != Stance.Attack || attacker.HasAttacked) continue;

                if (defenders.Count == 0)
                    actions.Add(DuelAction.Attack(attacker.Id));
                else
                    actions.AddRange(defenders.Select(d => DuelAction.Attack(attacker.Id, d.Id)));
            }
        }

        private static IEnumerable<int[]> Combinations(List<int> items, int size)
        {
            if (size == 0)
            {
                yield return Array.Empty<int>();
                yield break;
            }

            for (var i = 0; i <= items.Count - size; i++)
            {
                foreach (var rest in Combinations(items.Skip(i + 1).ToList(), size - 1))
                    yield return new[] { items[i] }.Concat(rest).ToArray();
            }
        }

        /// <summary>Performs one legal action and everything it sets off.</summary>
        public void Apply(DuelAction action)
        {
            var legal = LegalActions();
            var chosen = action.Zone < 0
                ? legal.FirstOrDefault(a => a.WithoutZone().Equals(action))
                : legal.Contains(action) ? action : null;
            action = chosen ?? throw new InvalidOperationException($"Illegal action in {Phase} phase: {action}");

            switch (action.Type)
            {
                case ActionType.Summon:
                    Summon(action);
                    break;
                case ActionType.CastSpell:
                    CastSpell(action);
                    break;
                case ActionType.SetCard:
                    SetCard(action);
                    break;
                case ActionType.ChangeStance:
                    var creature = FindCreature(action.CardId);
                    creature.StanceChanged = true;
                    Flip(creature);
                    break;
                case ActionType.Attack:
                    DeclareAttack(action);
                    break;
                case ActionType.EnterBattle:
                    SetPhase(DuelPhase.Battle);
                    break;
                case ActionType.EndBattle:
                    SetPhase(DuelPhase.SecondMain);
                    break;
                case ActionType.EndTurn:
                    EndTurn();
                    break;
                case ActionType.Discard:
                    DiscardFromHand(Active, Active.Hand.First(c => c.Id == action.CardId));
                    if (Active.Hand.Count <= Active.Rules.HandLimit) FinishTurn();
                    break;
            }
        }

        private void Summon(DuelAction action)
        {
            var player = Active;
            var card = player.Hand.First(c => c.Id == action.CardId);

            foreach (var id in action.Sacrifices)
            {
                var given = FindCreature(id);
                Remove(given);
                Players[given.Source.Owner].Discard.Add(given.Source);
                Raise(DuelEventType.CreatureSacrificed, player.Index, given.Source);
                TakeSanityForLostCreature(player);
            }

            player.Hand.Remove(card);
            player.HasSummoned = true;
            var zone = action.Zone;
            var creature = new Creature(card, action.Stance, TurnNumber);
            player.Creatures[zone] = creature;
            Raise(DuelEventType.CreatureSummoned, player.Index, card, amount: zone);

            QueueEffects(card, player.Index, EffectTiming.OnSummon, action.TargetId, creature.Id);
            _queue.Enqueue(() => FireTrap(Players[1 - player.Index], TrapTrigger.EnemySummons, creature.Id));
            Resolve();
        }

        /// <summary>From the hand, or from the zone it was set in.</summary>
        private void CastSpell(DuelAction action)
        {
            var player = Active;
            var card = player.FindPlayable(action.CardId);
            var setIn = Array.IndexOf(player.SpellTraps, card);
            if (setIn >= 0) player.SpellTraps[setIn] = null;
            else player.Hand.Remove(card);
            player.Discard.Add(card);
            player.SpellsPlayedThisTurn++;
            Raise(DuelEventType.SpellCast, player.Index, card, action.TargetId);

            QueueEffects(card, player.Index, EffectTiming.OnPlay, action.TargetId, 0);
            if (player.Rules.SpellsHappenTwice) QueueRepeat(card, player.Index, action.TargetId);
            _queue.Enqueue(() => FireTrap(Players[1 - player.Index], TrapTrigger.EnemyPlaysSpell, 0));
            Resolve();
        }

        private void SetCard(DuelAction action)
        {
            var player = Active;
            var card = player.Hand.First(c => c.Id == action.CardId);
            player.Hand.Remove(card);
            var zone = action.Zone;
            player.SpellTraps[zone] = card;
            Raise(DuelEventType.CardSet, player.Index, card, amount: zone);

            // A Lingering Spell is played face up, so it counts as playing a spell. Setting a card does not.
            if (card.Card.Type == CardType.LingeringSpell)
            {
                player.SpellsPlayedThisTurn++;
                _queue.Enqueue(() => FireTrap(Players[1 - player.Index], TrapTrigger.EnemyPlaysSpell, 0));
            }
            Resolve();
        }

        private void DeclareAttack(DuelAction action)
        {
            var attacker = FindCreature(action.CardId);
            attacker.HasAttacked = true;
            Active.AttacksThisTurn++;
            var attackerId = attacker.Id;
            var targetId = action.TargetId;
            var attackingPlayer = ActivePlayer;
            var defendingPlayer = 1 - ActivePlayer;
            Raise(DuelEventType.AttackDeclared, attackingPlayer, attacker.Source, targetId);

            _queue.Enqueue(() => FireTrap(Players[defendingPlayer], TrapTrigger.EnemyAttacks, attackerId));
            _queue.Enqueue(() =>
            {
                var current = FindCreature(attackerId);
                if (current != null)
                    RunEffects(current.Source, attackingPlayer, EffectTiming.OnAttack, targetId, attackerId);
            });
            _queue.Enqueue(() =>
            {
                var target = FindCreature(targetId);
                if (target != null)
                    RunEffects(target.Source, defendingPlayer, EffectTiming.OnAttacked, attackerId, targetId);
            });
            _queue.Enqueue(() => Battle(attackerId, targetId));
            Resolve();
        }

        private void Battle(int attackerId, int targetId)
        {
            var attacker = FindCreature(attackerId);
            var target = FindCreature(targetId);

            // A trap or effect may have removed either side, or turned the attacker to Guard.
            if (attacker == null || attacker.Stance != Stance.Attack || (targetId != 0 && target == null))
            {
                Raise(DuelEventType.AttackCancelled, ActivePlayer, attacker?.Source, targetId);
                return;
            }

            var attack = AttackOf(attacker);
            if (target == null)
            {
                ChangeSanity(Players[1 - attacker.Controller], -attack);
            }
            else if (target.Stance == Stance.Attack)
            {
                var difference = attack - AttackOf(target);
                if (difference > 0)
                {
                    var fell = DestroyCreature(target);
                    ChangeSanity(Players[target.Controller], -difference);
                    if (fell) WonBattle(attacker, attacking: true);
                }
                else if (difference < 0)
                {
                    var fell = DestroyCreature(attacker);
                    ChangeSanity(Players[attacker.Controller], difference);
                    if (fell) WonBattle(target, attacking: false);
                }
                else
                {
                    DestroyCreature(target);
                    DestroyCreature(attacker);
                }
            }
            else
            {
                var difference = attack - GuardOf(target);
                if (difference > 0)
                {
                    if (!DestroyCreature(target)) return;
                    if (Players[attacker.Controller].Rules.BreaksThroughGuard)
                        ChangeSanity(Players[target.Controller], -difference);
                    WonBattle(attacker, attacking: true);
                }
                else if (difference < 0) ChangeSanity(Players[attacker.Controller], difference);
            }
        }

        /// <summary>For a creature that destroyed the other one and is still on the board.</summary>
        private void WonBattle(Creature winner, bool attacking)
        {
            var owner = Players[winner.Controller];
            if (owner.Rules.AttackGainedPerBattleWin != 0)
            {
                winner.AttackBonus += owner.Rules.AttackGainedPerBattleWin;
                Raise(DuelEventType.StatsChanged, winner.Controller, winner.Source);
            }
            if (attacking && owner.Rules.AttacksAgainAfterKill)
            {
                winner.HasAttacked = false;
                owner.AttacksThisTurn--;
            }
        }
    }
}
