using System;
using System.Collections.Generic;
using System.Linq;
using LucidNightmares.Duel;
using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Between two acts the player draws a tarot card.</summary>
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

            if (GameSession.Active && !string.IsNullOrEmpty(GameSession.Progress.Data.drawnTarot)) Draw();
            else ShowDeck();
        }

        private void ShowDeck()
        {
            _panel.Clear();
            UiKit.Text(_panel, "A card waits for you.", "heading");
            var back = UiKit.Box(_panel, "tarot-art");
            back.style.backgroundImage = new StyleBackground(cardBack);
            UiKit.Button(_panel, "Draw", Draw).name = "draw";
        }

        public void Draw()
        {
            if (!GameSession.Active) return;
            var card = GameSession.Progress.DrawTarot(new System.Random(Environment.TickCount));
            if (card == null)
            {
                Continue();
                return;
            }
            GameSession.Save();
            AudioManager.Play(Sfx.Tarot);

            _panel.Clear();
            UiKit.Text(_panel, card.Name, "heading");
            var picture = art.Find(p => p.id == card.Id);
            if (picture != null) UiKit.Box(_panel, "tarot-art").style.backgroundImage = new StyleBackground(picture.sprite);
            UiKit.Text(_panel, card.Meaning, "note");
            UiKit.Text(_panel, card.Boon, "boon");
            UiKit.Text(_panel, card.Curse, "curse");

            var others = GameSession.Progress.Data.tarot.Where(id => id != card.Id)
                .Select(id => Tarot.Find(id).Name).ToList();
            if (others.Count > 0) UiKit.Text(_panel, "You also carry: " + string.Join(", ", others), "note");
            UiKit.Button(_panel, "Continue", Continue).name = "continue";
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
