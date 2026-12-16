using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>The closing lines, then the credits.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class EndingScreen : MonoBehaviour
    {
        public StyleSheet styles;
        public DialogueBox dialogue;
        public TextAsset credits;
        public string knot = "ending";

        private void Start()
        {
            UiKit.Root(GetComponent<UIDocument>(), styles);
            dialogue.Play(knot, ShowCredits);
        }

        private void ShowCredits()
        {
            if (GameSession.Active)
            {
                GameSession.Progress.Data.finished = true;
                GameSession.Save();
            }

            var root = UiKit.Root(GetComponent<UIDocument>(), styles);
            var panel = UiKit.Box(root, "menu");
            UiKit.Text(panel, credits == null ? "" : credits.text, "credits");
            UiKit.Button(panel, "Main menu", GameSession.QuitToMenu).name = "menu";
        }
    }
}
