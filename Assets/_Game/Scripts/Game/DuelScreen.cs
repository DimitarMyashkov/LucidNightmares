using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>
    /// The playable duel. You are the first duelist and SimpleAi is the second.
    /// The whole screen is rebuilt from the engine state after every action.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DuelScreen : MonoBehaviour
    {
        public const int Human = 0;
        private const int Fiend = 1;

        public DeckAsset playerDeck;
        public DeckAsset enemyDeck;
        public StyleSheet styles;
        public Sprite cardBack;
        [Tooltip("0 gives a new shuffle every time.")] public int seed;
        [Tooltip("Pause between the fiend's moves, in seconds.")] public float enemyDelay = 0.9f;

        /// <summary>Raised once when a duel ends; true when the player won.</summary>
        public event Action<bool> Finished;

        public Duel.Duel Duel { get; private set; }
        public DuelSelection Selection { get; private set; }
        public int SelectedCard { get; private set; }

        private readonly SimpleAi _ai = new SimpleAi();
        private readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();
        private readonly List<string> _messages = new List<string>();
        private readonly HashSet<int> _fresh = new HashSet<int>();
        private readonly int[] _sanityChange = new int[2];
        private Coroutine _enemyTurn;
        private VisualElement _root;
        private VisualElement _detail;

        private bool PlayersMove => !Duel.IsOver && Duel.ActivePlayer == Human;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.styleSheets.Add(styles);
            playerDeck.CollectArt(_art);
            enemyDeck.CollectArt(_art);
            StartDuel();
        }

        public void StartDuel()
        {
            if (_enemyTurn != null) StopCoroutine(_enemyTurn);
            _enemyTurn = null;
            _messages.Clear();
            ClearSelection();

            var usedSeed = seed != 0 ? seed : Environment.TickCount;
            Duel = new Duel.Duel(new DuelRules(),
                new DuelistSetup(playerDeck.ToDefinitions()),
                new DuelistSetup(enemyDeck.ToDefinitions()), usedSeed);
            Duel.EventRaised += OnDuelEvent;
            Duel.Start();
            Refresh();
        }

        private void OnDuelEvent(DuelEvent e)
        {
            var line = DuelMessages.Describe(e, Duel, Human);
            if (line != null) _messages.Add(line);
            if (e.Type == DuelEventType.CreatureSummoned) _fresh.Add(e.Card.Id);
            if (e.Type == DuelEventType.SanityChanged) _sanityChange[e.Player] += e.Amount;
        }

        // ---------------------------------------------------------------- Input

        public void ClickHandCard(int cardId)
        {
            if (!PlayersMove) return;
            if (Duel.Phase == DuelPhase.End)
            {
                Perform(DuelAction.Discard(cardId));
                return;
            }
            var again = SelectedCard == cardId;
            ClearSelection();
            if (!again) SelectedCard = cardId;
            Refresh();
        }

        public void ClickCreature(int creatureId)
        {
            if (!PlayersMove) return;

            if (Selection != null && Selection.Pickable().Contains(creatureId))
            {
                Selection.Pick(creatureId);
                if (Selection.Ready != null) Perform(Selection.Ready);
                else Refresh();
                return;
            }

            var creature = Duel.FindCreature(creatureId);
            if (creature == null || creature.Owner != Human) return;

            var again = SelectedCard == creatureId;
            ClearSelection();
            if (!again)
            {
                SelectedCard = creatureId;
                // In battle, a selected attacker goes straight to choosing a target.
                var attacks = Legal(ActionType.Attack, creatureId).Where(a => a.TargetId != 0).ToList();
                if (attacks.Count > 0) Selection = new DuelSelection(attacks, clickTarget: true);
            }
            Refresh();
        }

        /// <summary>Starts an action that may still need clicks, such as a summon with sacrifices.</summary>
        public void Choose(IEnumerable<DuelAction> options)
        {
            Selection = new DuelSelection(options);
            if (Selection.Ready != null) Perform(Selection.Ready);
            else Refresh();
        }

        public void Perform(DuelAction action)
        {
            if (!PlayersMove) return;
            ClearSelection();
            Duel.Apply(action);
            Refresh();
        }

        private void ClearSelection()
        {
            Selection = null;
            SelectedCard = 0;
        }

        private List<DuelAction> Legal(ActionType type, int cardId) =>
            Duel.LegalActions().Where(a => a.Type == type && a.CardId == cardId).ToList();

        private IEnumerator EnemyTurn()
        {
            while (!Duel.IsOver && Duel.ActivePlayer == Fiend)
            {
                yield return new WaitForSeconds(enemyDelay);
                Duel.Apply(_ai.Choose(Duel));
                Refresh();
            }
            _enemyTurn = null;
            Refresh();
        }

        // ---------------------------------------------------------------- Drawing the screen

        private void Refresh()
        {
            _root.Clear();
            var screen = Box(_root, "screen");
            var board = Box(screen, "board");
            var side = Box(screen, "side");

            DrawDuelistBar(board, Duel.Players[Fiend], "The Fiend");
            DrawSpellTraps(board, Duel.Players[Fiend]);
            DrawCreatures(board, Duel.Players[Fiend]);
            DrawMiddle(board);
            DrawCreatures(board, Duel.Players[Human]);
            DrawSpellTraps(board, Duel.Players[Human]);
            DrawHand(board);
            DrawDuelistBar(board, Duel.Players[Human], "You");

            _detail = Box(side, "detail");
            var selectedInHand = Duel.Players[Human].Hand.FirstOrDefault(c => c.Id == SelectedCard);
            var selectedOnBoard = Duel.FindCreature(SelectedCard);
            if (selectedInHand != null) ShowDetail(selectedInHand.Card);
            else if (selectedOnBoard != null) ShowDetail(selectedOnBoard.Card);
            DrawActions(side);
            DrawLog(side);

            if (Duel.IsOver) DrawResult();

            _fresh.Clear();
            _sanityChange[0] = _sanityChange[1] = 0;

            if (!Duel.IsOver && Duel.ActivePlayer == Fiend && _enemyTurn == null)
                _enemyTurn = StartCoroutine(EnemyTurn());

            if (Duel.IsOver && !_reported)
            {
                _reported = true;
                Finished?.Invoke(Duel.Result == DuelResult.FirstWins);
            }
            else if (!Duel.IsOver)
            {
                _reported = false;
            }
        }

        private bool _reported;

        private void DrawDuelistBar(VisualElement parent, Duelist duelist, string label)
        {
            var bar = Box(parent, "duelist-bar");
            Text(bar, label, "duelist-name");
            var sanity = Text(bar, $"Sanity {duelist.Sanity}", "sanity");
            var change = _sanityChange[duelist.Index];
            if (change != 0)
            {
                sanity.AddToClassList(change < 0 ? "hurt" : "healed");
                Text(bar, change.ToString("+0;-0"), change < 0 ? "hurt-number" : "healed-number");
            }
            Text(bar, $"Hand {duelist.Hand.Count}", "counter");
            Text(bar, $"Deck {duelist.Deck.Count}", "counter");
            Text(bar, $"Discard {duelist.Discard.Count}", "counter");
        }

        private void DrawCreatures(VisualElement parent, Duelist duelist)
        {
            var row = Box(parent, "row");
            var pickable = Selection?.Pickable() ?? new HashSet<int>();
            foreach (var creature in duelist.Creatures)
            {
                if (creature == null)
                {
                    Box(row, "zone");
                    continue;
                }

                var card = CardElement(row, creature.Card, Duel.AttackOf(creature), Duel.GuardOf(creature));
                card.name = $"creature-{creature.Id}";
                if (creature.Stance == Stance.Guard)
                {
                    card.AddToClassList("guarding");
                    Text(card, "GUARD", "badge");
                }
                if (creature.Id == SelectedCard) card.AddToClassList("selected");
                if (pickable.Contains(creature.Id)) card.AddToClassList("pickable");
                if (Selection != null && Selection.Sacrifices.Contains(creature.Id)) card.AddToClassList("sacrifice");
                if (_fresh.Contains(creature.Id)) PopIn(card);

                var id = creature.Id;
                var definition = creature.Card;
                card.RegisterCallback<ClickEvent>(_ => ClickCreature(id));
                card.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(definition));
            }
        }

        private void DrawSpellTraps(VisualElement parent, Duelist duelist)
        {
            var row = Box(parent, "row");
            foreach (var instance in duelist.SpellTraps)
            {
                if (instance == null)
                {
                    Box(row, "zone").AddToClassList("small");
                    continue;
                }

                var hidden = duelist.Index != Human && instance.Card.Type == CardType.Trap;
                var slot = Box(row, "slot");
                if (hidden)
                {
                    slot.style.backgroundImage = new StyleBackground(cardBack);
                    continue;
                }
                Text(slot, instance.Card.Name, "slot-name");
                Text(slot, instance.Card.Type == CardType.Trap ? "Trap" : "Lingering", "slot-type");
                var definition = instance.Card;
                slot.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(definition));
            }
        }

        private void DrawMiddle(VisualElement parent)
        {
            var middle = Box(parent, "middle");
            var whose = Duel.ActivePlayer == Human ? "Your turn" : "The fiend is thinking...";
            Text(middle, $"Turn {Duel.TurnNumber}  ·  {whose}  ·  {Duel.Phase}", "status");
            if (!PlayersMove) return;

            if (Duel.LegalActions().Contains(DuelAction.EnterBattle()))
                Button(middle, "Battle", () => Perform(DuelAction.EnterBattle()));
            if (Duel.LegalActions().Contains(DuelAction.EndTurn()))
                Button(middle, "End turn", () => Perform(DuelAction.EndTurn()));
        }

        private void DrawHand(VisualElement parent)
        {
            var row = Box(parent, "hand");
            var playable = new HashSet<int>(PlayersMove
                ? Duel.LegalActions().Where(a => a.Type == ActionType.Summon || a.Type == ActionType.CastSpell ||
                                                 a.Type == ActionType.SetCard || a.Type == ActionType.Discard)
                    .Select(a => a.CardId)
                : Enumerable.Empty<int>());

            foreach (var instance in Duel.Players[Human].Hand)
            {
                var definition = instance.Card;
                var card = CardElement(row, definition, definition.Attack, definition.Guard);
                card.name = $"hand-{instance.Id}";
                card.AddToClassList("in-hand");
                if (instance.Id == SelectedCard) card.AddToClassList("selected");
                if (!playable.Contains(instance.Id)) card.AddToClassList("unplayable");

                var id = instance.Id;
                card.RegisterCallback<ClickEvent>(_ => ClickHandCard(id));
                card.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(definition));
            }
        }

        private void DrawActions(VisualElement parent)
        {
            var panel = Box(parent, "actions");
            if (!PlayersMove) return;

            if (Duel.Phase == DuelPhase.End)
            {
                Text(panel, $"Too many cards. Click one to discard (limit {Duel.Active.Rules.HandLimit}).", "hint");
                return;
            }

            if (Selection != null)
            {
                Text(panel, Selection.SacrificesLeft > 0
                    ? $"Click {Selection.SacrificesLeft} of your creatures to sacrifice."
                    : "Click a target.", "hint");
                Button(panel, "Cancel", () =>
                {
                    ClearSelection();
                    Refresh();
                });
            }

            if (SelectedCard == 0)
            {
                if (Selection == null) Text(panel, "Click a card in your hand or one of your creatures.", "hint");
                return;
            }

            if (Selection == null)
            {
                AddSummonButtons(panel);
                var casts = Legal(ActionType.CastSpell, SelectedCard);
                if (casts.Count > 0) Button(panel, "Cast", () => Choose(casts));
                if (Legal(ActionType.SetCard, SelectedCard).Count > 0)
                    Button(panel, "Place", () => Perform(DuelAction.SetCard(SelectedCard)));
                if (Legal(ActionType.ChangeStance, SelectedCard).Count > 0)
                    Button(panel, "Change stance", () => Perform(DuelAction.ChangeStance(SelectedCard)));
            }

            var direct = DuelAction.Attack(SelectedCard);
            if (Duel.LegalActions().Contains(direct)) Button(panel, "Attack directly", () => Perform(direct));
        }

        private void AddSummonButtons(VisualElement panel)
        {
            var summons = Legal(ActionType.Summon, SelectedCard);
            foreach (var stance in new[] { Stance.Attack, Stance.Guard })
            {
                var options = summons.Where(a => a.Stance == stance).ToList();
                if (options.Count > 0) Button(panel, $"Summon in {stance}", () => Choose(options));
            }
        }

        private void ShowDetail(CardDefinition card)
        {
            if (_detail == null) return;
            _detail.Clear();
            Text(_detail, card.Name, "detail-name");
            var art = Box(_detail, "detail-art");
            if (_art.TryGetValue(card.Id, out var sprite)) art.style.backgroundImage = new StyleBackground(sprite);
            var kind = card.Type == CardType.Creature
                ? $"Creature · Level {card.Level} · {card.Attack} Attack / {card.Guard} Guard"
                : card.Type == CardType.LingeringSpell ? "Lingering Spell" : card.Type.ToString();
            Text(_detail, kind, "detail-kind");
            Text(_detail, CardText.Describe(card), "detail-text");
            Text(_detail, card.FlavorText, "detail-flavor");
        }

        private void DrawLog(VisualElement parent)
        {
            var log = Box(parent, "log");
            foreach (var line in _messages.Skip(Math.Max(0, _messages.Count - 10))) Text(log, line, "log-line");
        }

        private void DrawResult()
        {
            var overlay = Box(_root, "overlay");
            var won = Duel.Result == DuelResult.FirstWins;
            Text(overlay, won ? "You wake up." : "The nightmare keeps you.", "result-title");
            Text(overlay, won ? "The fiend is beaten." : "Fall asleep again and retry the night.", "result-text");
            Button(overlay, won ? "Duel again" : "Retry the night", StartDuel);
        }

        // ---------------------------------------------------------------- Small helpers

        private VisualElement CardElement(VisualElement parent, CardDefinition definition, int attack, int guard)
        {
            var card = Box(parent, "card");
            card.AddToClassList(definition.Type.ToString().ToLowerInvariant());
            Text(card, definition.Name, "card-name");
            var art = Box(card, "card-art");
            if (_art.TryGetValue(definition.Id, out var sprite)) art.style.backgroundImage = new StyleBackground(sprite);
            if (definition.Type == CardType.Creature)
                Text(card, $"Lv{definition.Level}   {attack} / {guard}", "card-stats");
            else
                Text(card, definition.Type == CardType.LingeringSpell ? "Lingering" : definition.Type.ToString(),
                    "card-stats");
            return card;
        }

        private static void PopIn(VisualElement element)
        {
            element.AddToClassList("arriving");
            element.schedule.Execute(() => element.RemoveFromClassList("arriving")).StartingIn(20);
        }

        private static VisualElement Box(VisualElement parent, string className)
        {
            var element = new VisualElement();
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private static Label Text(VisualElement parent, string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        private static void Button(VisualElement parent, string text, Action clicked)
        {
            var button = new Button(clicked) { text = text };
            button.AddToClassList("button");
            parent.Add(button);
        }
    }
}
