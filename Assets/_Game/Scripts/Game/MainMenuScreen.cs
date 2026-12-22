using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>
    /// The main menu. A new game, and the first launch, start on the "Close your eyes" screen instead, which
    /// falls asleep into the tutorial duel.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuScreen : MonoBehaviour
    {
        public StyleSheet styles;

        private VisualElement _root;
        private VisualElement _panel;
        private bool _eyesOpen;
        private int _shownFrame;

        private void OnEnable()
        {
            _root = UiKit.Root(GetComponent<UIDocument>(), styles);
            if (SaveSystem.Exists) ShowMenu();
            else ShowCloseYourEyes();
        }

        private void Update()
        {
            // Not on the frame it appears, so the key that asked for a new game does not also answer it.
            if (_eyesOpen && Time.frameCount != _shownFrame && AnythingPressed()) CloseEyes();
        }

        private static bool AnythingPressed()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            return keyboard != null && keyboard.anyKey.wasPressedThisFrame ||
                   mouse != null && mouse.leftButton.wasPressedThisFrame ||
                   pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }

        private void ShowCloseYourEyes()
        {
            _root.Clear();
            var screen = UiKit.Box(_root, "sleep-screen");
            screen.name = "close-your-eyes";
            UiKit.Text(screen, "Close your eyes", "sleep-title");
            UiKit.Text(screen, "Press any key", "note");
            _eyesOpen = true;
            _shownFrame = Time.frameCount;
        }

        public void CloseEyes()
        {
            if (!_eyesOpen) return;
            _eyesOpen = false;
            StartCoroutine(FallAsleep());
        }

        private IEnumerator FallAsleep()
        {
            yield return Dream.CloseEyes(_root);
            yield return Dream.Tunnel(_root, true);
            GameSession.NewGame();
        }

        private void ShowMenu()
        {
            _root.Clear();
            var screen = UiKit.Box(_root, "menu");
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
                ShowCloseYourEyes();
                return;
            }

            _panel.Clear();
            UiKit.Text(_panel, "This replaces your saved game.", "note");
            UiKit.Button(_panel, "Start again", ShowCloseYourEyes).name = "confirm";
            UiKit.Button(_panel, "Back", ShowMain);
        }
    }
}
