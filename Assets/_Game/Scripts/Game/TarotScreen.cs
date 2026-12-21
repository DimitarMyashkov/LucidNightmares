using System;
using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Between two acts the player draws three tarot cards and keeps one.</summary>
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

            _panel.Clear();
            UiKit.Text(_panel, "Choose one card.", "heading");
            var row = UiKit.Box(_panel, "tarot-offer");
            for (var i = 0; i < offer.Count; i++)
            {
                var card = offer[i];
                var column = UiKit.Box(row, "tarot-choice");
                UiKit.Text(column, card.Name, "tarot-name");
                Picture(column, Art(card));
                Describe(column, card);
                UiKit.Button(column, "Choose", () => Choose(card.Id)).name = $"choose-{i}";
            }
            ListHeld(_panel, "");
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
            _panel.Clear();
            UiKit.Text(_panel, card.Name, "heading");
            Picture(_panel, Art(card));
            Describe(_panel, card);
            ListHeld(_panel, card.Id);
            UiKit.Button(_panel, "Continue", Continue).name = "continue";
        }

        private Sprite Art(Tarot card) => art.Find(p => p.id == card.Id)?.sprite;

        private static void Picture(VisualElement parent, Sprite sprite)
        {
            var picture = UiKit.Box(parent, "tarot-art");
            if (sprite != null) picture.style.backgroundImage = new StyleBackground(sprite);
        }

        private static void Describe(VisualElement parent, Tarot card)
        {
            UiKit.Text(parent, card.Meaning, "note");
            UiKit.Text(parent, card.Boon, "boon");
            UiKit.Text(parent, card.Curse, "curse");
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
