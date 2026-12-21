using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>New game, continue, settings and quit.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuScreen : MonoBehaviour
    {
        public StyleSheet styles;

        private VisualElement _panel;

        private void OnEnable()
        {
            var root = UiKit.Root(GetComponent<UIDocument>(), styles);
            var screen = UiKit.Box(root, "menu");
            UiKit.Text(screen, "Lucid Nightmares: Devil's Hand", "title");
            _panel = UiKit.Box(screen, "menu-panel");
            ShowMain();
        }

        private void ShowMain()
        {
            _panel.Clear();
            var canContinue = GameSession.CanContinue;
            if (SaveSystem.Problem != null) UiKit.Text(_panel, SaveSystem.Problem, "note").name = "save-problem";
            if (canContinue) UiKit.Button(_panel, "Continue", () => GameSession.Continue()).name = "continue";
            UiKit.Button(_panel, "New game", NewGame).name = "new-game";
            UiKit.Button(_panel, "Settings", () =>
            {
                _panel.Clear();
                SettingsPanel.Build(_panel, ShowMain);
            }).name = "settings";
            UiKit.Button(_panel, "Quit", Application.Quit).name = "quit";
        }

        public void NewGame()
        {
            if (!GameSession.CanContinue)
            {
                GameSession.NewGame();
                return;
            }

            _panel.Clear();
            UiKit.Text(_panel, "This replaces your saved game.", "note");
            UiKit.Button(_panel, "Start again", GameSession.NewGame).name = "confirm";
            UiKit.Button(_panel, "Back", ShowMain);
        }
    }
}
