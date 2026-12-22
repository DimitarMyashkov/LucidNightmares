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

        [Tooltip("Card pictures for every card that can appear in a duel.")]
        public List<CardAsset> extraArt = new List<CardAsset>();

        /// <summary>Raised once when a duel ends; true when the player won.</summary>
        public event Action<bool> Finished;

        public Duel.Duel Duel { get; private set; }
        public DuelSelection Selection { get; private set; }
        public int SelectedCard { get; private set; }
        /// <summary>The cards the player has played in this duel.</summary>
        public Playstyle ThisDuel { get; private set; } = new Playstyle();
        public DuelConfig Config { get; private set; }
        /// <summary>Ids of the cards the player has summoned in this duel. Soul cards fade by it.</summary>
        public HashSet<string> Summoned { get; } = new HashSet<string>();

        private readonly SimpleAi _ai = new SimpleAi();
        private readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();
        private readonly List<string> _messages = new List<string>();
        private readonly HashSet<int> _fresh = new HashSet<int>();
        private readonly int[] _sanityChange = new int[2];
        private readonly HashSet<int> _attackers = new HashSet<int>();
        private string _banner;
        private Coroutine _enemyTurn;
        private VisualElement _root;
        private VisualElement _detail;

        private bool PlayersMove => Duel != null && !Duel.IsOver && Duel.ActivePlayer == Human;

        private void OnEnable()
        {
            _root = UiKit.Root(GetComponent<UIDocument>(), styles);
            playerDeck.CollectArt(_art);
            enemyDeck.CollectArt(_art);
            foreach (var card in extraArt) _art[card.id] = card.art;
            // In a campaign the NightDirector decides what is played.
            if (!GameSession.Active) StartDuel();
        }

        private void OnDisable() => _enemyTurn = null;

        public void Begin(DuelConfig config)
        {
            Config = config;
            // The scene only knows the cards that existed when it was built.
            if (GameSession.Active)
                foreach (var card in GameSession.Progress.Campaign.library) _art[card.id] = card.art;
            StartDuel();
        }

        public void StartDuel()
        {
            var config = Config ?? new DuelConfig
            {
                PlayerDeck = playerDeck.ToDefinitions(),
                EnemyDeck = enemyDeck.ToDefinitions()
            };
            Config = config;
            if (_enemyTurn != null) StopCoroutine(_enemyTurn);
            _enemyTurn = null;
            _messages.Clear();
            _attackers.Clear();
            _banner = null;
            _reported = false;
            ThisDuel = new Playstyle();
            Summoned.Clear();
            ClearSelection();

            var usedSeed = seed != 0 ? seed : Environment.TickCount;
            Duel = new Duel.Duel(new DuelRules(),
                new DuelistSetup(config.PlayerDeck, config.PlayerRules),
                new DuelistSetup(config.EnemyDeck, config.EnemyRules), usedSeed);
            Duel.EventRaised += OnDuelEvent;
            Duel.Start();
            Refresh();
        }

        private void OnDuelEvent(DuelEvent e)
        {
            var line = DuelMessages.Describe(e, Duel, Human, Config.OpponentName);
            if (line != null) _messages.Add(line);
            ThisDuel.Observe(e, Human);
            if (e.Type == DuelEventType.CreatureSummoned && e.Player == Human) Summoned.Add(e.Card.Card.Id);

            var sound = SoundFor(e);
            if (sound.HasValue) AudioManager.Play(sound.Value);
            if (e.Type == DuelEventType.CardDrawn && e.Player == Human) _fresh.Add(e.Card.Id);
            if (e.Type == DuelEventType.AttackDeclared) _attackers.Add(e.Card.Id);
            if (e.Type == DuelEventType.TrapFired || e.Type == DuelEventType.SpellCast ||
                e.Type == DuelEventType.AttackDeclared || e.Type == DuelEventType.CreatureSummoned)
                _banner = e.Type == DuelEventType.TrapFired || _banner == null ? line : _banner;
            if (e.Type == DuelEventType.CreatureSummoned) _fresh.Add(e.Card.Id);
            if (e.Type == DuelEventType.SanityChanged) _sanityChange[e.Player] += e.Amount;
        }

        private Sfx? SoundFor(DuelEvent e)
        {
            switch (e.Type)
            {
                case DuelEventType.CardDrawn: return e.Player == Human ? Sfx.Draw : (Sfx?)null;
                case DuelEventType.CreatureSummoned: return Sfx.Summon;
                case DuelEventType.SpellCast: return Sfx.Spell;
                case DuelEventType.TrapFired: return Sfx.Trap;
                case DuelEventType.AttackDeclared: return Sfx.Attack;
                case DuelEventType.CreatureDestroyed: return Sfx.Destroy;
                case DuelEventType.SanityChanged: return e.Amount < 0 ? Sfx.Damage : Sfx.Heal;
                case DuelEventType.DuelEnded: return Duel.Result == DuelResult.FirstWins ? Sfx.Win : Sfx.Lose;
                default: return null;
            }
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
            if (creature == null || creature.Controller != Human) return;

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

        /// <summary>Selects a spell you have set, to cast it.</summary>
        public void ClickSetCard(int cardId)
        {
            if (!PlayersMove) return;
            var again = SelectedCard == cardId;
            ClearSelection();
            if (!again) SelectedCard = cardId;
            Refresh();
        }

        /// <summary>Puts the card being played into this zone of yours.</summary>
        public void ClickZone(int zone)
        {
            if (!PlayersMove || Selection == null || !Selection.PickableZones().Contains(zone)) return;
            Selection.PickZone(zone);
            if (Selection.Ready != null) Perform(Selection.Ready);
            else Refresh();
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

            DrawDuelistBar(board, Duel.Players[Fiend], Config.OpponentName);
            DrawSpellTraps(board, Duel.Players[Fiend]);
            DrawCreatures(board, Duel.Players[Fiend]);
            DrawMiddle(board);
            DrawCreatures(board, Duel.Players[Human]);
            DrawSpellTraps(board, Duel.Players[Human]);
            DrawHand(board);
            DrawDuelistBar(board, Duel.Players[Human], "You");
            var pickingZone = Selection != null && Selection.PickableZones().Count > 0;

            var selectedToPlay = Duel.Players[Human].FindPlayable(SelectedCard);
            if (Config.Tutorial && !Duel.IsOver)
                Text(side, TutorialHints.For(Duel, Human, selectedToPlay, Selection != null,
                    pickingZone), "tutorial");
            if (!string.IsNullOrEmpty(Config.RuleText)) Text(side, Config.RuleText, "rule-text");

            _detail = Box(side, "detail");
            var selectedOnBoard = Duel.FindCreature(SelectedCard);
            if (selectedToPlay != null) ShowDetail(selectedToPlay.Card);
            else if (selectedOnBoard != null) ShowDetail(selectedOnBoard.Card);
            DrawHints(side);
            DrawLog(side);

            if (_banner != null && !Duel.IsOver)
            {
                var banner = Text(_root, _banner, "banner");
                banner.pickingMode = PickingMode.Ignore;
                banner.schedule.Execute(() => banner.AddToClassList("fading")).StartingIn(900);
            }
            if (Duel.IsOver) DrawResult();

            _banner = null;
            _attackers.Clear();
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
            if (_sanityChange[duelist.Index] < 0)
            {
                bar.AddToClassList("flash");
                bar.schedule.Execute(() => bar.RemoveFromClassList("flash")).StartingIn(250);
            }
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
            var zones = PickableZones(duelist, ActionType.Summon);
            for (var index = 0; index < duelist.Creatures.Length; index++)
            {
                var zone = Zone(row, duelist, "creature", index, zones.Contains(index));
                var creature = duelist.Creatures[index];
                if (creature == null) continue;

                var card = CardElement(zone, creature.Card, Duel.AttackOf(creature), Duel.GuardOf(creature));
                card.name = $"creature-{creature.Id}";
                if (creature.Stance == Stance.Guard)
                {
                    card.AddToClassList("guarding");
                    // Upright, so the number that matters can be read while the card lies sideways.
                    Text(zone, $"GUARD {Duel.GuardOf(creature)}", "badge").pickingMode = PickingMode.Ignore;
                }
                if (creature.Id == SelectedCard) card.AddToClassList("selected");
                if (pickable.Contains(creature.Id)) card.AddToClassList("pickable");
                if (Selection != null && Selection.Sacrifices.Contains(creature.Id)) card.AddToClassList("sacrifice");
                if (_fresh.Contains(creature.Id)) PopIn(card);
                if (_attackers.Contains(creature.Id))
                {
                    var lunge = creature.Controller == Human ? "lunge-up" : "lunge-down";
                    card.schedule.Execute(() => card.AddToClassList(lunge)).StartingIn(20);
                    card.schedule.Execute(() => card.RemoveFromClassList(lunge)).StartingIn(300);
                }

                var id = creature.Id;
                var definition = creature.Card;
                // A creature about to be sacrificed stands in a zone that can be picked.
                var place = index;
                if (zones.Contains(index)) card.RegisterCallback<ClickEvent>(_ => ClickZone(place));
                else card.RegisterCallback<ClickEvent>(_ => ClickCreature(id));
                card.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(definition));
                if (id == SelectedCard) DrawCardButtons(zone);
            }
        }

        private void DrawSpellTraps(VisualElement parent, Duelist duelist)
        {
            var row = Box(parent, "row");
            var zones = PickableZones(duelist, ActionType.SetCard);
            for (var index = 0; index < duelist.SpellTraps.Length; index++)
            {
                var zone = Zone(row, duelist, "spell", index, zones.Contains(index));
                var instance = duelist.SpellTraps[index];
                if (instance == null) continue;

                if (duelist.Index != Human && instance.IsSetFaceDown)
                {
                    var back = Box(zone, "card");
                    back.name = "face-down";
                    back.style.backgroundImage = new StyleBackground(cardBack);
                    continue;
                }
                var definition = instance.Card;
                var card = CardElement(zone, definition, definition.Attack, definition.Guard);
                card.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(definition));
                if (instance.IsSetFaceDown) Text(zone, "SET", "badge").pickingMode = PickingMode.Ignore;
                if (duelist.Index != Human || definition.Type != CardType.Spell) continue;

                var id = instance.Id;
                card.name = $"set-{id}";
                card.RegisterCallback<ClickEvent>(_ => ClickSetCard(id));
                if (id != SelectedCard) continue;
                card.AddToClassList("selected");
                DrawCardButtons(zone);
            }
        }

        /// <summary>One place on the board. Empty ones that can take the card being played are clickable.</summary>
        private VisualElement Zone(VisualElement row, Duelist duelist, string kind, int index, bool pickable)
        {
            var zone = Box(row, "zone");
            zone.name = $"zone-{(duelist.Index == Human ? "you" : "fiend")}-{kind}-{index}";
            if (pickable)
            {
                zone.AddToClassList("pickable-zone");
                var occupied = kind == "creature" && duelist.Creatures[index] != null;
                if (!occupied) zone.RegisterCallback<ClickEvent>(_ => ClickZone(index));
            }
            return zone;
        }

        private HashSet<int> PickableZones(Duelist duelist, ActionType type) =>
            duelist.Index == Human && Selection != null && Selection.Type == type
                ? Selection.PickableZones()
                : new HashSet<int>();

        private void DrawMiddle(VisualElement parent)
        {
            var middle = Box(parent, "middle");
            var whose = Duel.ActivePlayer == Human ? "Your turn" : $"{Config.OpponentName} is thinking...";
            Text(middle, $"Turn {Duel.TurnNumber}  ·  {whose}  ·  {PhaseName(Duel.Phase)}", "status");
            var buttons = Box(middle, "turn-buttons");
            if (!PlayersMove) return;

            if (Duel.LegalActions().Contains(DuelAction.EnterBattle()))
                Button(buttons, "Battle", () => Perform(DuelAction.EnterBattle()));
            if (Duel.LegalActions().Contains(DuelAction.EndBattle()))
                Button(buttons, "Main phase 2", () => Perform(DuelAction.EndBattle()));
            if (Duel.LegalActions().Contains(DuelAction.EndTurn()))
                Button(buttons, "End turn", () => Perform(DuelAction.EndTurn()));
        }

        private static string PhaseName(DuelPhase phase)
        {
            switch (phase)
            {
                case DuelPhase.Main: return "Main phase 1";
                case DuelPhase.SecondMain: return "Main phase 2";
                case DuelPhase.End: return "End phase";
                default: return phase.ToString();
            }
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
                var slot = Box(row, "hand-slot");
                var card = CardElement(slot, definition, definition.Attack, definition.Guard);
                card.name = $"hand-{instance.Id}";
                card.AddToClassList("in-hand");
                if (instance.Id == SelectedCard) card.AddToClassList("selected");
                if (!playable.Contains(instance.Id)) card.AddToClassList("unplayable");
                if (_fresh.Contains(instance.Id)) PopIn(card);

                var id = instance.Id;
                card.RegisterCallback<ClickEvent>(_ => ClickHandCard(id));
                card.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(definition));
                if (id == SelectedCard) DrawCardButtons(slot);
            }
        }

        /// <summary>What to do next, in words. The buttons themselves are above the selected card.</summary>
        private void DrawHints(VisualElement parent)
        {
            var panel = Box(parent, "actions");
            if (!PlayersMove) return;

            if (Duel.Phase == DuelPhase.End)
            {
                Text(panel, $"Too many cards. Click one to discard (limit {Duel.Active.Rules.HandLimit}).", "hint");
                return;
            }

            if (Duel.MustStillAttack)
                Text(panel, "Strength: your creatures in Attack stance have to attack before the turn can end.", "hint");

            if (Selection != null)
                Text(panel, Selection.SacrificesLeft > 0
                    ? $"Click {Selection.SacrificesLeft} of your creatures to sacrifice."
                    : Selection.PickableZones().Count > 0 ? "Click a glowing zone to put the card there."
                    : "Click a target.", "hint");
            else if (SelectedCard == 0)
                Text(panel, "Click a card in your hand or on your side of the board.", "hint");
            else if (_root.Q(className: "card-buttons") == null)
                Text(panel, "This card cannot do anything right now.", "hint");
        }

        /// <summary>Everything the selected card can do, right above it.</summary>
        /// <param name="place">The zone or hand slot the card is in.</param>
        private void DrawCardButtons(VisualElement place)
        {
            if (!PlayersMove || Duel.Phase == DuelPhase.End) return;

            var buttons = new List<(string name, string text, Action clicked)>();
            if (Selection != null)
            {
                buttons.Add(("cancel", "Cancel", () =>
                {
                    ClearSelection();
                    Refresh();
                }));
            }
            else
            {
                var id = SelectedCard;
                void Offer(string name, string text, List<DuelAction> options)
                {
                    if (options.Count > 0) buttons.Add((name, text, () => Choose(options)));
                }

                var summons = Legal(ActionType.Summon, id);
                Offer("summon-attack", "Attack", summons.Where(a => a.Stance == Stance.Attack).ToList());
                Offer("summon-guard", "Guard", summons.Where(a => a.Stance == Stance.Guard).ToList());
                Offer("cast", "Cast", Legal(ActionType.CastSpell, id));
                var lingering = Duel.Players[Human].FindPlayable(id)?.Card.Type == CardType.LingeringSpell;
                Offer("set", lingering ? "Place" : "Set", Legal(ActionType.SetCard, id));
                Offer("change-stance", "Change stance", Legal(ActionType.ChangeStance, id));
                Offer("direct-attack", "Attack directly",
                    Legal(ActionType.Attack, id).Where(a => a.TargetId == 0).ToList());
            }
            if (buttons.Count == 0) return;

            var stack = Box(place, "card-buttons");
            stack.pickingMode = PickingMode.Ignore;
            foreach (var (name, text, clicked) in buttons) UiKit.Button(stack, text, clicked).name = name;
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
            var next = Config.Continue;
            if (Config.Tutorial && next != null)
            {
                // The opening dream ends the same way however it went.
                Text(overlay, won ? $"You beat {Config.OpponentName}." : $"{Config.OpponentName} beat you.",
                    "result-title");
                Button(overlay, "Wake up", () => next(won));
                return;
            }
            Text(overlay, won ? "You wake up." : "The nightmare keeps you.", "result-title");
            Text(overlay, won ? $"You beat {Config.OpponentName}." : "Fall asleep again and retry the night.",
                "result-text");
            if (next == null) Button(overlay, won ? "Duel again" : "Retry the night", StartDuel);
            else Button(overlay, won ? "Continue" : "Retry the night", () => next(won));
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

        private static VisualElement Box(VisualElement parent, string className) => UiKit.Box(parent, className);

        private static Label Text(VisualElement parent, string text, string className) =>
            UiKit.Text(parent, text, className);

        private static void Button(VisualElement parent, string text, Action clicked) =>
            UiKit.Button(parent, text, clicked);
    }
}
