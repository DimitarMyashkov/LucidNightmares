using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Escape stops the game and offers settings and the way out.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class PauseMenu : MonoBehaviour
    {
        public StyleSheet styles;

        public bool IsPaused { get; private set; }

        private void OnEnable() => UiKit.Root(GetComponent<UIDocument>(), styles);

        private void OnDisable()
        {
            // The scene may be closing, so only undo the pause and leave the UI alone.
            if (!IsPaused) return;
            IsPaused = false;
            Modal.Set(this, false);
            Time.timeScale = 1f;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            if (IsPaused) SetPaused(false);
            else if (!Modal.IsOpen && Modal.ClosedOnFrame != Time.frameCount) SetPaused(true);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Modal.Set(this, paused);
            Time.timeScale = paused ? 0f : 1f;
            var root = UiKit.Root(GetComponent<UIDocument>(), styles);
            if (paused) ShowMain(root);
        }

        private void ShowMain(VisualElement root)
        {
            root.Clear();
            var panel = UiKit.Box(root, "overlay");
            UiKit.Text(panel, "Paused", "heading");
            UiKit.Button(panel, "Resume", () => SetPaused(false));
            UiKit.Button(panel, "Settings", () =>
            {
                panel.Clear();
                SettingsPanel.Build(panel, () => ShowMain(root));
            });
            if (GameSession.Active)
                UiKit.Button(panel, "Save and go to main menu", () =>
                {
                    SetPaused(false);
                    GameSession.QuitToMenu();
                });
            UiKit.Button(panel, "Quit game", () =>
            {
                GameSession.Save();
                Application.Quit();
            });
        }
    }
}
