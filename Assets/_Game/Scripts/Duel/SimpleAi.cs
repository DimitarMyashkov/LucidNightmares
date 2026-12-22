using System.Linq;

namespace LucidNightmares.Duel
{
    /// <summary>
    /// A greedy opponent. It only picks from the legal actions and only looks at what a player
    /// could see: its own hand and the creatures on the board, never your hand or set traps.
    /// </summary>
    public class SimpleAi
    {
        /// <summary>The next action for the active duelist, or null when the duel is over.</summary>
        public DuelAction Choose(Duel duel)
        {
            var legal = duel.LegalActions();
            if (legal.Count == 0) return null;

            if (duel.Phase == DuelPhase.End)
                return legal.OrderBy(a => CardValue(InHand(duel, a.CardId).Card)).First();

            DuelAction best = null;
            var bestScore = 0;
            foreach (var action in legal)
            {
                var score = Score(duel, action);
                if (score <= bestScore) continue;
                best = action;
                bestScore = score;
            }
            // With nothing left to attack, look for something to play before ending the turn.
            // When a rule forces an attack, go for the weakest creature.
            return best ?? legal.FirstOrDefault(a => a.Type == ActionType.EndBattle)
                ?? legal.FirstOrDefault(a => a.Type == ActionType.EndTurn)
                ?? legal.FirstOrDefault(a => a.Type == ActionType.EnterBattle)
                ?? legal.Where(a => a.Type == ActionType.Attack)
                    .OrderBy(a => a.TargetId == 0 ? 0 : BoardValue(duel, duel.FindCreature(a.TargetId)))
                    .FirstOrDefault() ?? legal[0];
        }

        private static CardInstance InHand(Duel duel, int id) => duel.Active.Hand.First(c => c.Id == id);

        private static int CardValue(CardDefinition card) =>
            card.Type == CardType.Creature ? card.Attack + card.Guard + card.Effects.Count : 4;

        private static int BoardValue(Duel duel, Creature creature) =>
            duel.AttackOf(creature) + duel.GuardOf(creature);

        private static bool CanAttackThisTurn(Duel duel) =>
            duel.Phase != DuelPhase.SecondMain && (duel.TurnNumber > 1 || duel.Rules.FirstTurnAttack);

        private int Score(Duel duel, DuelAction action)
        {
            switch (action.Type)
            {
                case ActionType.CastSpell:
                    var spellScore = SpellScore(duel, duel.Active.FindPlayable(action.CardId).Card, action.TargetId);
                    return spellScore > 0 ? 1000 + spellScore : 0;
                case ActionType.SetCard:
                    if (InHand(duel, action.CardId).Card.Type != CardType.Spell) return 900;
                    // Better face down than thrown away, as long as a zone stays free for a trap.
                    return duel.Active.Hand.Count > duel.Active.Rules.HandLimit &&
                           duel.Active.SpellTraps.Count(c => c == null) > 1 ? 100 : 0;
                case ActionType.Summon:
                    return SummonScore(duel, action);
                case ActionType.ChangeStance:
                    return ShouldChangeStance(duel, duel.FindCreature(action.CardId)) ? 700 : 0;
                case ActionType.EnterBattle:
                    return duel.Active.CreaturesOnBoard.Any(c => HasGoodAttack(duel, c)) ? 500 : 0;
                case ActionType.Attack:
                    return AttackScore(duel, duel.FindCreature(action.CardId), duel.FindCreature(action.TargetId));
                default:
                    return 0;
            }
        }

        private bool HasGoodAttack(Duel duel, Creature attacker)
        {
            if (attacker.Stance != Stance.Attack || attacker.HasAttacked) return false;
            var defenders = duel.Waiting.CreaturesOnBoard.ToList();
            return defenders.Count == 0
                ? AttackScore(duel, attacker, null) > 0
                : defenders.Any(d => AttackScore(duel, attacker, d) > 0);
        }

        private int AttackScore(Duel duel, Creature attacker, Creature target)
        {
            var attack = duel.AttackOf(attacker);
            if (target == null) return attack > 0 ? 400 + attack : 0;

            if (target.Stance == Stance.Guard)
                return attack > duel.GuardOf(target) ? 400 + BoardValue(duel, target) : 0;

            var difference = attack - duel.AttackOf(target);
            if (difference > 0) return 420 + BoardValue(duel, target);
            // Trade only when the other creature is worth at least as much.
            return difference == 0 && BoardValue(duel, target) >= BoardValue(duel, attacker) ? 401 : 0;
        }

        private int SummonScore(Duel duel, DuelAction action)
        {
            var card = InHand(duel, action.CardId).Card;
            var gain = CardValue(card) - action.Sacrifices.Sum(id => BoardValue(duel, duel.FindCreature(id)));
            if (gain <= 0) return 0;

            var enemies = duel.Waiting.CreaturesOnBoard.ToList();
            var strongestEnemy = enemies.Count == 0 ? 0 : enemies.Max(duel.AttackOf);
            var preferred = card.Attack >= strongestEnemy || card.Attack > card.Guard ? Stance.Attack : Stance.Guard;
            if (card.Attack < strongestEnemy && card.Guard >= card.Attack) preferred = Stance.Guard;

            var target = duel.FindCreature(action.TargetId);
            return 800 + gain * 4 + (action.Stance == preferred ? 3 : 0) + (target == null ? 0 : BoardValue(duel, target));
        }

        private bool ShouldChangeStance(Duel duel, Creature creature)
        {
            var attack = duel.AttackOf(creature);
            var enemies = duel.Waiting.CreaturesOnBoard.ToList();

            if (creature.Stance == Stance.Guard)
            {
                if (!CanAttackThisTurn(duel) || attack == 0) return false;
                return enemies.Count == 0 || enemies.Any(e =>
                    attack > (e.Stance == Stance.Guard ? duel.GuardOf(e) : duel.AttackOf(e)));
            }

            return enemies.Count > 0 && enemies.All(e => duel.AttackOf(e) > attack) &&
                   duel.GuardOf(creature) >= attack;
        }

        private int SpellScore(Duel duel, CardDefinition card, int targetId)
        {
            var you = duel.Active;
            var enemy = duel.Waiting;
            var target = duel.FindCreature(targetId);
            var attackers = CanAttackThisTurn(duel)
                ? you.CreaturesOnBoard.Count(c => c.Stance == Stance.Attack && !c.HasAttacked)
                : 0;

            var score = 0;
            foreach (var effect in card.Effects.Where(e => e.timing == EffectTiming.OnPlay))
            {
                switch (effect.kind)
                {
                    case EffectKind.Damage:
                        if (effect.target == EffectTarget.You) score -= effect.amount * 2;
                        else score += enemy.Sanity <= effect.amount ? 1000 : effect.amount * 3;
                        break;
                    case EffectKind.Heal:
                        if (you.Rules.CanHeal)
                            score += System.Math.Max(0, System.Math.Min(effect.amount, you.Rules.StartingSanity - you.Sanity));
                        break;
                    case EffectKind.Draw:
                        // Drawing past the last card loses, so stay well clear of it.
                        score += you.Deck.Count > effect.amount + 3 ? effect.amount * 2 : -100;
                        break;
                    case EffectKind.Discard:
                        score += System.Math.Min(effect.amount, enemy.Hand.Count) * 2;
                        break;
                    case EffectKind.Destroy:
                    case EffectKind.ReturnToHand:
                        if (effect.target == EffectTarget.ChosenEnemyCreature && target != null)
                            score += BoardValue(duel, target);
                        if (effect.target == EffectTarget.AllEnemyCreatures)
                            score += enemy.CreaturesOnBoard.Sum(c => BoardValue(duel, c));
                        break;
                    case EffectKind.ModifyStats:
                        if (effect.target == EffectTarget.ChosenOwnCreature && target != null &&
                            target.Stance == Stance.Attack && !target.HasAttacked && attackers > 0 && effect.amount > 0)
                        {
                            var attack = duel.AttackOf(target);
                            var opens = enemy.CreaturesOnBoard.Any(e =>
                            {
                                var wall = e.Stance == Stance.Guard ? duel.GuardOf(e) : duel.AttackOf(e);
                                return attack <= wall && attack + effect.amount > wall;
                            });
                            if (opens) score += 6;
                            else if (!enemy.CreaturesOnBoard.Any()) score += effect.amount;
                        }
                        break;
                    case EffectKind.ChangeStance:
                        if (effect.target == EffectTarget.AllEnemyCreatures && attackers > 0)
                        {
                            var strongest = you.CreaturesOnBoard
                                .Where(c => c.Stance == Stance.Attack && !c.HasAttacked).Max(duel.AttackOf);
                            score += enemy.CreaturesOnBoard.Count(e =>
                                e.Stance == Stance.Guard && duel.GuardOf(e) >= strongest && duel.AttackOf(e) < strongest) * 4;
                        }
                        break;
                }
            }
            return score;
        }
    }
}
