using System.Collections.Generic;

namespace LucidNightmares.Duel
{
    /// <summary>Builds the rules text on a card from its effects, so the text can never disagree with them.</summary>
    public static class CardText
    {
        public static string Describe(CardDefinition card)
        {
            var lines = new List<string>();
            foreach (var effect in card.Effects)
            {
                var prefix = card.Type == CardType.Trap ? TriggerPrefix(card.Trigger) : TimingPrefix(effect.timing);
                lines.Add(prefix + Sentence(effect) + ".");
            }
            return string.Join("\n", lines);
        }

        private static string TriggerPrefix(TrapTrigger trigger)
        {
            switch (trigger)
            {
                case TrapTrigger.EnemyAttacks: return "Enemy attacks: ";
                case TrapTrigger.EnemySummons: return "Enemy summons: ";
                case TrapTrigger.EnemyPlaysSpell: return "Enemy plays a spell: ";
                default: return "";
            }
        }

        private static string TimingPrefix(EffectTiming timing)
        {
            switch (timing)
            {
                case EffectTiming.OnSummon: return "Summoned: ";
                case EffectTiming.OnDestroyed: return "Destroyed: ";
                case EffectTiming.OnAttack: return "Attacking: ";
                case EffectTiming.OnAttacked: return "Attacked: ";
                case EffectTiming.TurnStart: return "Your turn: ";
                default: return "";
            }
        }

        private static string Sentence(CardEffect e)
        {
            switch (e.kind)
            {
                case EffectKind.Damage:
                    return e.target == EffectTarget.You ? $"lose {e.amount} Sanity" : $"enemy loses {e.amount} Sanity";
                case EffectKind.Heal:
                    return $"restore {e.amount} Sanity";
                case EffectKind.Draw:
                    return $"draw {e.amount}";
                case EffectKind.Discard:
                    return e.target == EffectTarget.You ? $"discard {e.amount}" : $"enemy discards {e.amount}";
                case EffectKind.ModifyStats:
                    var change = $"{Signed(e.amount)}/{Signed(e.guardAmount)} to {Who(e.target)}";
                    if (e.timing == EffectTiming.Continuous) return change;
                    return change + (e.duration == EffectDuration.Permanent ? "" : " this turn");
                case EffectKind.Destroy:
                    return $"destroy {Who(e.target)}";
                case EffectKind.ReturnToHand:
                    return $"return {Who(e.target)} to hand";
                case EffectKind.ChangeStance:
                    return $"change the stance of {Who(e.target)}";
                case EffectKind.TakeControl:
                    return e.duration == EffectDuration.Permanent
                        ? "take an enemy creature for the rest of the duel (needs a free zone)"
                        : "borrow an enemy creature until your turn ends (needs a free zone)";
                case EffectKind.Recover:
                    return "your strongest discarded creature returns to your hand";
                case EffectKind.Shield:
                    return "While on the board: your other creatures cannot be destroyed (you still lose Sanity)";
                case EffectKind.Substitute:
                    return "When another of your creatures would be destroyed, this is destroyed instead";
                default:
                    return "";
            }
        }

        private static string Signed(int value) => value >= 0 ? "+" + value : value.ToString();

        private static string Who(EffectTarget target)
        {
            switch (target)
            {
                case EffectTarget.ThisCreature: return "this";
                case EffectTarget.ChosenEnemyCreature: return "an enemy creature";
                case EffectTarget.ChosenOwnCreature: return "your creature";
                case EffectTarget.AllEnemyCreatures: return "all enemy creatures";
                case EffectTarget.AllOwnCreatures: return "your creatures";
                case EffectTarget.TriggeringCreature: return "that creature";
                default: return "";
            }
        }
    }
}
