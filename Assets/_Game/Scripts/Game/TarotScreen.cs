using System;
using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Between two acts the player takes one of three tarot cards, or upgrades a held one.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class TarotScreen : MonoBehaviour
    {
        public StyleSheet styles;
        [Tooltip("Card pictures, matched by id: magician, strength, hermit, death, tower, sun.")]
        public List<DialogueBox.Picture> art = new List<DialogueBox.Picture>();
        public Sprite cardBack;

        private VisualElement _panel;

        private void Start()
        {
            var root = UiKit.Root(GetComponent<UIDocument>(), styles);
            _panel = UiKit.Box(root, "menu");

            var data = GameSession.Active ? GameSession.Progress.Data : null;
            if (data != null && !string.IsNullOrEmpty(data.drawnTarot)) ShowChosen(Tarot.Find(data.drawnTarot));
            else if (data != null && data.offeredTarot.Count > 0) Draw();
            else ShowDeck();
        }

        private void ShowDeck()
        {
            _panel.Clear();
            UiKit.Text(_panel, "Three cards wait for you.", "heading");
            Picture(_panel, cardBack);
            UiKit.Button(_panel, "Draw", Draw).name = "draw";
        }

        /// <summary>Lays out the cards to choose from.</summary>
        public void Draw()
        {
            if (!GameSession.Active) return;
            var offer = GameSession.Progress.OfferTarot(new System.Random(Environment.TickCount));
            if (offer.Count == 0)
            {
                Continue();
                return;
            }
            GameSession.Save();
            AudioManager.Play(Sfx.Tarot);

            var upgrades = GameSession.Progress.UpgradeableTarot();
            _panel.Clear();
            UiKit.Text(_panel, upgrades.Count > 0 ? "Take a new card, or upgrade one you carry." : "Choose one card.",
                "heading");
            var row = UiKit.Box(_panel, "tarot-offer");
            for (var i = 0; i < offer.Count; i++)
            {
                var card = offer[i];
                var column = UiKit.Box(row, "tarot-choice");
                UiKit.Text(column, card.Name, "tarot-name");
                Picture(column, Art(card));
                Describe(column, card, false);
                UiKit.Button(column, "Take", () => Choose(card.Id)).name = $"choose-{i}";
            }
            if (upgrades.Count > 0) ShowUpgrades(upgrades);
            ListUpgraded();
        }

        private void ShowUpgrades(List<Tarot> upgrades)
        {
            var row = UiKit.Box(_panel, "tarot-offer");
            for (var i = 0; i < upgrades.Count; i++)
            {
                var card = upgrades[i];
                var column = UiKit.Box(row, "tarot-upgrade");
                UiKit.Text(column, card.Name, "tarot-name");
                // Only one side changes: show what it says now above what it will say.
                if (card.UpgradedBoon != card.Boon) UiKit.Text(column, $"Now: {card.Boon}", "note");
                UiKit.Text(column, card.UpgradedBoon, "boon");
                if (card.UpgradedCurse != card.Curse) UiKit.Text(column, $"Now: {card.Curse}", "note");
                UiKit.Text(column, card.UpgradedCurse, "curse");
                UiKit.Button(column, "Upgrade", () => Upgrade(card.Id)).name = $"upgrade-{i}";
            }
        }

        /// <summary>Upgraded cards cannot be picked again, but the player should still see them.</summary>
        private void ListUpgraded()
        {
            var names = GameSession.Progress.Data.upgradedTarot.Select(id => Tarot.Find(id).Name).ToList();
            if (names.Count > 0) UiKit.Text(_panel, "Already upgraded: " + string.Join(", ", names), "note");
        }

        public void Upgrade(string id)
        {
            if (!GameSession.Active) return;
            var card = GameSession.Progress.UpgradeTarot(id);
            if (card == null) return;
            GameSession.Save();
            AudioManager.Play(Sfx.Tarot);
            ShowChosen(card);
        }

        public void Choose(string id)
        {
            if (!GameSession.Active) return;
            var card = GameSession.Progress.ChooseTarot(id);
            if (card == null) return;
            GameSession.Save();
            AudioManager.Play(Sfx.Tarot);
            ShowChosen(card);
        }

        private void ShowChosen(Tarot card)
        {
            var upgraded = GameSession.Progress.Data.upgradedTarot.Contains(card.Id);
            _panel.Clear();
            UiKit.Text(_panel, upgraded ? $"{card.Name} (upgraded)" : card.Name, "heading");
            Picture(_panel, Art(card));
            Describe(_panel, card, upgraded);
            ListHeld(_panel, card.Id);
            UiKit.Button(_panel, "Continue", Continue).name = "continue";
        }

        private Sprite Art(Tarot card) => art.Find(p => p.id == card.Id)?.sprite;

        private static void Picture(VisualElement parent, Sprite sprite)
        {
            var picture = UiKit.Box(parent, "tarot-art");
            if (sprite != null) picture.style.backgroundImage = new StyleBackground(sprite);
        }

        private static void Describe(VisualElement parent, Tarot card, bool upgraded)
        {
            UiKit.Text(parent, card.Meaning, "note");
            UiKit.Text(parent, card.BoonText(upgraded), "boon");
            UiKit.Text(parent, card.CurseText(upgraded), "curse");
        }

        private static void ListHeld(VisualElement parent, string except)
        {
            var others = GameSession.Progress.Data.tarot.Where(id => id != except)
                .Select(id => Tarot.Find(id).Name).ToList();
            if (others.Count > 0) UiKit.Text(parent, "You also carry: " + string.Join(", ", others), "note");
        }

        public void Continue()
        {
            if (!GameSession.Active) return;
            GameSession.Progress.FinishTarot();
            GameSession.Save();
            GameSession.GoToCurrentScene();
        }
    }
}
