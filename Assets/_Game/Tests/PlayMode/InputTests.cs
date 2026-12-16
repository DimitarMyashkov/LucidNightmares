using System.Collections;
using System.Linq;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LucidNightmares.Tests
{
    /// <summary>Clicks and key presses, rather than calls to the screens' methods.</summary>
    public class InputTests
    {
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editor;
        private Keyboard _keyboard;
        private string _previousSave;

        [SetUp]
        public void AddDevices()
        {
            _background = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _previousSave = SaveSystem.PathOverride;
            SaveSystem.PathOverride = Ui.TemporarySave();
        }

        [TearDown]
        public void RemoveDevices()
        {
            GameSession.Close();
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
            SaveSystem.PathOverride = _previousSave;
            Time.timeScale = 1f;
        }

        /// <summary>
        /// Presses and releases on whatever is on top at the element's centre. Unity only forwards the
        /// real mouse to a focused window, so this is as close as a test without one can get.
        /// </summary>
        private static IEnumerator Click(VisualElement element)
        {
            var centre = element.worldBound.center;
            var picked = element.panel.Pick(centre);
            Assert.IsTrue(picked != null && (picked == element || element.Contains(picked)),
                $"Something covers {element.name}: {picked?.name} {string.Join(" ", picked?.GetClasses() ?? new string[0])}");

            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = centre }))
            {
                down.target = picked;
                picked.SendEvent(down);
            }
            yield return null;
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = centre }))
            {
                up.target = picked;
                picked.SendEvent(up);
            }
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClickingWorksOnTheMainMenu()
        {
            SceneManager.LoadScene("MainMenu");
            yield return Ui.WaitFor("MainMenu");

            yield return Click(Ui.Find("settings"));

            var menu = Object.FindAnyObjectByType<MainMenuScreen>().GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNotNull(menu.Q<Slider>(), "Clicking Settings did nothing.");
        }

        [UnityTest]
        public IEnumerator ClickingPlaysACardInADuel()
        {
            SceneManager.LoadScene("Duel");
            yield return null;
            yield return null;
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            var first = screen.Duel.Players[DuelScreen.Human].Hand[0];

            yield return Click(root.Q($"hand-{first.Id}"));

            Assert.AreEqual(first.Id, screen.SelectedCard, "Clicking a card did not select it.");

            var end = root.Query<Button>().ToList().First(b => b.text == "End turn");
            var turn = screen.Duel.TurnNumber;
            yield return Click(end);
            Assert.IsTrue(screen.Duel.TurnNumber > turn || screen.Duel.Phase == Duel.DuelPhase.End,
                "Clicking End turn did nothing.");
        }

        [UnityTest]
        public IEnumerator ClickingAChoiceDoesNotSkipTheAnswer()
        {
            SceneManager.LoadScene("DayTest");
            yield return null;
            yield return null;
            var dialogue = Object.FindAnyObjectByType<DialogueBox>();
            dialogue.StartDialogue("character");
            yield return null;
            var choices = dialogue.GetComponent<UIDocument>().rootVisualElement.Query(className: "choice").ToList();

            yield return Click(choices[1]);

            StringAssert.Contains("picked B", dialogue.Runner.Text);
        }

        [UnityTest]
        public IEnumerator EscapePausesAndResumes()
        {
            SceneManager.LoadScene("DayLimbo");
            yield return null;
            yield return null;
            var pause = Object.FindAnyObjectByType<PauseMenu>();

            yield return Tap(Key.Escape);
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);

            yield return Tap(Key.Escape);
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
