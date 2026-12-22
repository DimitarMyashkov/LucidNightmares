using System;
using System.Collections.Generic;
using System.Linq;

namespace LucidNightmares.Duel
{
    public partial class Duel
    {
        /// <summary>Adds a card's effects for one timing to the queue, as a single step.</summary>
        private void QueueEffects(CardInstance source, int controller, EffectTiming timing, int chosenId,
            int triggerId)
        {
            if (source.Card.Effects.All(e => e.timing != timing)) return;
            _queue.Enqueue(() => RunEffects(source, controller, timing, chosenId, triggerId));
        }

        /// <summary>The second time of a spell that happens twice.</summary>
        private void QueueRepeat(CardInstance source, int controller, int chosenId)
        {
            _queue.Enqueue(() =>
            {
                foreach (var effect in source.Card.Effects)
                {
                    // Turning creatures a second time would only undo the first.
                    if (effect.timing == EffectTiming.OnPlay && effect.kind != EffectKind.ChangeStance)
                        RunEffect(source, controller, effect, chosenId, 0);
                }
            });
        }

        /// <param name="chosenId">The creature picked by the player, if the card asks for one.</param>
        /// <param name="triggerId">The creature that set this off (the attacker, or the one just summoned).</param>
        private void RunEffects(CardInstance source, int controller, EffectTiming timing, int chosenId, int triggerId)
        {
            foreach (var effect in source.Card.Effects)
            {
                if (effect.timing == timing) RunEffect(source, controller, effect, chosenId, triggerId);
            }
        }

        private void RunEffect(CardInstance source, int controller, CardEffect effect, int chosenId, int triggerId)
        {
            var you = Players[controller];
            var opponent = Players[1 - controller];

            switch (effect.kind)
            {
                case EffectKind.Damage:
                    ChangeSanity(effect.target == EffectTarget.You ? you : opponent, -effect.amount);
                    return;
                case EffectKind.Heal:
                    var healed = effect.target == EffectTarget.Opponent ? opponent : you;
                    if (healed.Rules.CanHeal) ChangeSanity(healed, effect.amount);
                    return;
                case EffectKind.Draw:
                    Draw(effect.target == EffectTarget.Opponent ? opponent : you, effect.amount);
                    return;
                case EffectKind.Discard:
                    DiscardRandom(effect.target == EffectTarget.You ? you : opponent, effect.amount);
                    return;
                case EffectKind.Recover:
                    Recover(you, source);
                    return;
            }

            foreach (var creature in CreatureTargets(source, controller, effect.target, chosenId, triggerId))
            {
                switch (effect.kind)
                {
                    case EffectKind.ModifyStats:
                        if (effect.duration == EffectDuration.Permanent)
                        {
                            creature.AttackBonus += effect.amount;
                            creature.GuardBonus += effect.guardAmount;
                        }
                        else
                        {
                            creature.TempAttack += effect.amount;
                            creature.TempGuard += effect.guardAmount;
                        }
                        Raise(DuelEventType.StatsChanged, creature.Controller, creature.Source);
                        break;
                    case EffectKind.Destroy:
                        DestroyCreature(creature);
                        break;
                    case EffectKind.ReturnToHand:
                        Remove(creature);
                        Players[creature.Source.Owner].Hand.Add(creature.Source);
                        Raise(DuelEventType.ReturnedToHand, creature.Source.Owner, creature.Source);
                        break;
                    case EffectKind.ChangeStance:
                        Flip(creature);
                        break;
                    case EffectKind.TakeControl:
                        TakeControl(creature, controller, effect.duration == EffectDuration.Permanent);
                        break;
                }
            }
        }

        private List<Creature> CreatureTargets(CardInstance source, int controller, EffectTarget target, int chosenId,
            int triggerId)
        {
            IEnumerable<Creature> found;
            switch (target)
            {
                case EffectTarget.ThisCreature:
                    found = new[] { FindCreature(source.Id) };
                    break;
                case EffectTarget.ChosenEnemyCreature:
                case EffectTarget.ChosenOwnCreature:
                    found = new[] { FindCreature(chosenId) };
                    break;
                case EffectTarget.TriggeringCreature:
                    found = new[] { FindCreature(triggerId) };
                    break;
                case EffectTarget.AllEnemyCreatures:
                    found = Players[1 - controller].CreaturesOnBoard;
                    break;
                case EffectTarget.AllOwnCreatures:
                    found = Players[controller].CreaturesOnBoard;
                    break;
                default:
                    found = Enumerable.Empty<Creature>();
                    break;
            }
            return found.Where(c => c != null).ToList();
        }

        private void FireTrap(Duelist owner, TrapTrigger trigger, int triggerId)
        {
            // Nothing to react to if the creature has already left the board.
            if (triggerId != 0 && FindCreature(triggerId) == null) return;

            for (var zone = 0; zone < owner.SpellTraps.Length; zone++)
            {
                var card = owner.SpellTraps[zone];
                if (card == null || card.Card.Type != CardType.Trap || card.Card.Trigger != trigger) continue;

                owner.SpellTraps[zone] = null;
                Raise(DuelEventType.TrapFired, owner.Index, card, triggerId);
                for (var i = 0; i < owner.Rules.TrapActivations; i++)
                    RunEffects(card, owner.Index, EffectTiming.OnPlay, 0, triggerId);
                if (owner.Rules.TrapsReturnToHand)
                {
                    owner.Hand.Add(card);
                    Raise(DuelEventType.ReturnedToHand, owner.Index, card);
                }
                else owner.Discard.Add(card);
                return;
            }
        }

        private void QueueTurnStartEffects(Duelist player)
        {
            var sources = player.CreaturesOnBoard.Select(c => c.Source)
                .Concat(player.SpellTraps.Where(c => c != null && c.Card.Type == CardType.LingeringSpell));
            foreach (var source in sources.ToList())
                QueueEffects(source, player.Index, EffectTiming.TurnStart, 0, 0);
        }

        // ---------------------------------------------------------------- Basic moves

        private void ChangeSanity(Duelist player, int amount)
        {
            if (amount == 0) return;
            player.Sanity += amount;
            Raise(DuelEventType.SanityChanged, player.Index, amount: amount);
        }

        private void Draw(Duelist player, int count)
        {
            for (var i = 0; i < count; i++)
            {
                if (player.Deck.Count == 0)
                {
                    player.DeckedOut = true;
                    return;
                }
                var card = player.Deck[player.Deck.Count - 1];
                player.Deck.RemoveAt(player.Deck.Count - 1);
                player.Hand.Add(card);
                Raise(DuelEventType.CardDrawn, player.Index, card);
            }
        }

        private void DiscardRandom(Duelist player, int count)
        {
            for (var i = 0; i < count && player.Hand.Count > 0; i++)
                DiscardFromHand(player, player.Hand[_random.Next(player.Hand.Count)]);
        }

        private void DiscardFromHand(Duelist player, CardInstance card)
        {
            player.Hand.Remove(card);
            player.Discard.Add(card);
            Raise(DuelEventType.CardDiscarded, player.Index, card);
        }

        private void TakeSanityForLostCreature(Duelist owner) =>
            ChangeSanity(Players[1 - owner.Index], -owner.Rules.SanityTakenPerLostCreature);

        /// <summary>Moves cards from the deck straight to the discard pile. Only drawing can lose the duel.</summary>
        private void LoseTopCards(Duelist player, int count)
        {
            for (var i = 0; i < count && player.Deck.Count > 0; i++)
            {
                var card = player.Deck[player.Deck.Count - 1];
                player.Deck.RemoveAt(player.Deck.Count - 1);
                player.Discard.Add(card);
                Raise(DuelEventType.CardLost, player.Index, card);
            }
        }

        private void Flip(Creature creature)
        {
            creature.Stance = creature.Stance == Stance.Attack ? Stance.Guard : Stance.Attack;
            Raise(DuelEventType.StanceChanged, creature.Controller, creature.Source, amount: (int)creature.Stance);
        }

        private void Remove(Creature creature)
        {
            var zones = Players[creature.Controller].Creatures;
            var zone = Array.IndexOf(zones, creature);
            if (zone >= 0) zones[zone] = null;
        }

        /// <returns>False when something kept the creature on the board.</returns>
        private bool DestroyCreature(Creature creature)
        {
            if (FindCreature(creature.Id) != creature) return false;

            var side = Players[creature.Controller];
            if (OtherWith(side, creature, EffectKind.Shield) != null)
            {
                Raise(DuelEventType.CreatureSaved, creature.Controller, creature.Source);
                return false;
            }
            var substitute = OtherWith(side, creature, EffectKind.Substitute);
            if (substitute != null)
            {
                Raise(DuelEventType.CreatureSaved, creature.Controller, creature.Source);
                Discard(substitute);
                return false;
            }
            Discard(creature);
            return true;
        }

        private static Creature OtherWith(Duelist side, Creature than, EffectKind kind) =>
            side.CreaturesOnBoard.FirstOrDefault(c => c != than && c.Card.Effects.Any(e =>
                e.timing == EffectTiming.Continuous && e.kind == kind));

        /// <summary>A destroyed creature leaves the board for its owner's discard pile.</summary>
        private void Discard(Creature creature)
        {
            var side = Players[creature.Controller];
            Remove(creature);
            Players[creature.Source.Owner].Discard.Add(creature.Source);
            Raise(DuelEventType.CreatureDestroyed, creature.Controller, creature.Source);
            LoseTopCards(side, side.Rules.CardsLostPerDestroyedCreature);
            TakeSanityForLostCreature(side);
            QueueEffects(creature.Source, creature.Controller, EffectTiming.OnDestroyed, 0, 0);
        }

        /// <summary>The creature moves over in Attack stance, ready to fight. Needs a free zone.</summary>
        private void TakeControl(Creature creature, int controller, bool forGood)
        {
            var zone = Array.IndexOf(Players[controller].Creatures, null);
            if (zone < 0 || creature.Controller == controller) return;

            Remove(creature);
            creature.Controller = controller;
            creature.Stance = Stance.Attack;
            creature.HasAttacked = false;
            creature.StanceChanged = false;
            creature.ReturnsAtTurnEnd = !forGood;
            Players[controller].Creatures[zone] = creature;
            Raise(DuelEventType.ControlChanged, controller, creature.Source);
        }

        private void ReturnBorrowed()
        {
            foreach (var creature in Players.SelectMany(p => p.CreaturesOnBoard).Where(c => c.ReturnsAtTurnEnd).ToList())
            {
                var owner = Players[creature.Source.Owner];
                Remove(creature);
                creature.ReturnsAtTurnEnd = false;
                creature.Controller = owner.Index;
                var zone = Array.IndexOf(owner.Creatures, null);
                if (zone >= 0) owner.Creatures[zone] = creature;
                else owner.Hand.Add(creature.Source);
                Raise(DuelEventType.ControlChanged, owner.Index, creature.Source, amount: 1);
            }
        }

        private void Recover(Duelist player, CardInstance source)
        {
            // The strongest, and of equals the one discarded last.
            var found = player.Discard
                .Where(c => c != source && c.Card.Type == CardType.Creature)
                .Reverse<CardInstance>()
                .OrderByDescending(c => c.Card.Attack + c.Card.Guard)
                .FirstOrDefault();
            if (found == null) return;

            player.Discard.Remove(found);
            player.Hand.Add(found);
            Raise(DuelEventType.ReturnedToHand, player.Index, found);
        }
    }
}
