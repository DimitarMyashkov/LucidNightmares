using System.Linq;
using LucidNightmares.Duel;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Two lists: the cards the player owns and the 20 in their deck. Click to move them.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DeckEditorScreen : MonoBehaviour
    {
        public StyleSheet styles;

        public DeckBuilder Builder { get; private set; }
        public bool IsOpen => Builder != null;

        private VisualElement _detail;
        private float _ownedScroll;
        private float _deckScroll;
        private ScrollView _owned;
        private ScrollView _deck;

        private void OnEnable() => UiKit.Root(GetComponent<UIDocument>(), styles);

        private void OnDisable()
        {
            Modal.Set(this, false);
            Builder = null;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (IsOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close(false);
        }

        public void Open()
        {
            if (!GameSession.Active) return;
            Builder = new DeckBuilder(GameSession.Progress.Data);
            Modal.Set(this, true);
            _owned = _deck = null;
            _ownedScroll = _deckScroll = 0;
            Refresh();
        }

        public void Close(bool keep)
        {
            if (keep)
            {
                if (!Builder.Commit()) return;
                GameSession.Save();
            }
            Builder = null;
            Modal.Set(this, false);
            UiKit.Root(GetComponent<UIDocument>(), styles);
        }

        public void Add(string id)
        {
            Builder.Add(id);
            Refresh();
        }

        public void Remove(string id)
        {
            Builder.Remove(id);
            Refresh();
        }

        public void ToggleSoul(string id)
        {
            Builder.ToggleSoul(id);
            Refresh();
        }

        private void Refresh()
        {
            if (_owned != null) _ownedScroll = _owned.scrollOffset.y;
            if (_deck != null) _deckScroll = _deck.scrollOffset.y;

            var root = UiKit.Root(GetComponent<UIDocument>(), styles);
            var screen = UiKit.Box(root, "editor");
            var campaign = GameSession.Progress.Campaign;
            var cards = GameSession.Progress.Data.collection.Select(c => campaign.Card(c.id))
                .OrderBy(c => c.type).ThenBy(c => c.level).ThenBy(c => c.displayName).ToList();

            var left = UiKit.Box(screen, "column");
            UiKit.Text(left, "Your collection", "heading");
            _owned = UiKit.Add(left, new ScrollView(), "list");
            foreach (var card in cards)
            {
                var id = card.id;
                var spare = Builder.Owned(id) - Builder.InDeck(id);
                var button = UiKit.Button(_owned, $"{Label(card)}    spare {spare}", () => Add(id), "row-button");
                button.name = $"own-{id}";
                button.SetEnabled(Builder.CanAdd(id));
                button.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(card));
            }

            var middle = UiKit.Box(screen, "column");
            UiKit.Text(middle, $"Your deck  {Builder.Size} / {Builder.Required}", "heading");
            _deck = UiKit.Add(middle, new ScrollView(), "list");
            foreach (var card in cards.Where(c => Builder.InDeck(c.id) > 0))
            {
                var id = card.id;
                var button = UiKit.Button(_deck, $"{Builder.InDeck(id)} ×  {Label(card)}", () => Remove(id), "row-button");
                button.name = $"deck-{id}";
                button.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(card));
            }

            foreach (var soul in Builder.Souls)
            {
                var card = GameSession.Progress.CardOf(soul);
                var id = soul.id;
                var where = Builder.Carries(id) ? "extra card, comes with you" : "stays behind";
                var button = UiKit.Button(middle, $"{card.displayName}  ·  {where}", () => ToggleSoul(id), "row-button");
                button.name = $"soul-{id}";
                button.RegisterCallback<MouseEnterEvent>(_ => ShowDetail(card));
            }

            var right = UiKit.Box(screen, "column");
            _detail = UiKit.Box(right, "card-detail");
            UiKit.Text(right, "Click a card to move it. At most 2 of each.", "note");
            var done = UiKit.Button(right, "Save deck", () => Close(true));
            done.name = "save-deck";
            done.SetEnabled(Builder.IsLegal);
            UiKit.Button(right, "Cancel", () => Close(false));

            _owned.schedule.Execute(() => _owned.scrollOffset = new Vector2(0, _ownedScroll));
            _deck.schedule.Execute(() => _deck.scrollOffset = new Vector2(0, _deckScroll));
        }

        private static string Label(CardAsset card) =>
            card.type == CardType.Creature
                ? $"{card.displayName}  (Lv{card.level}  {card.attack}/{card.guard})"
                : $"{card.displayName}  ({(card.type == CardType.LingeringSpell ? "Lingering" : card.type.ToString())})";

        private void ShowDetail(CardAsset card)
        {
            _detail.Clear();
            UiKit.Text(_detail, card.displayName, "heading");
            UiKit.Box(_detail, "tarot-art").style.backgroundImage = new StyleBackground(card.art);
            UiKit.Text(_detail, CardText.Describe(card.ToDefinition()), "note");
        }
    }
}
