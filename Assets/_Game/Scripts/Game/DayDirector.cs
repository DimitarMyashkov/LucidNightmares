using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Runs a day scene: shows the act's title and plays its opening lines once.</summary>
    public class DayDirector : MonoBehaviour
    {
        public DialogueBox dialogue;
        public UIDocument hud;
        public StyleSheet styles;
        public string title;
        public string openingKnot;

        private void Start()
        {
            var root = UiKit.Root(hud, styles);
            UiKit.Text(root, title, "act-title").pickingMode = PickingMode.Ignore;
            UiKit.Text(root, "WASD move   ·   E use   ·   Esc menu", "controls").pickingMode = PickingMode.Ignore;

            if (!GameSession.Active || string.IsNullOrEmpty(openingKnot)) return;
            var seen = GameSession.Progress.Data.seenKnots;
            if (seen.Contains(openingKnot)) return;

            dialogue.Play(openingKnot, () =>
            {
                seen.Add(openingKnot);
                GameSession.Save();
            });
        }
    }
}
