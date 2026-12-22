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
            SaveSystem.Save(new SaveData());
            SceneManager.LoadScene("MainMenu");
            yield return Ui.WaitFor("MainMenu");

            yield return Click(Ui.Find("settings"));

            var menu = Object.FindAnyObjectByType<MainMenuScreen>().GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNotNull(menu.Q<Slider>(), "Clicking Settings did nothing.");
        }

        [UnityTest]
        public IEnumerator PressingAKeyClosesYourEyesIntoTheTutorial()
        {
            SceneManager.LoadScene("MainMenu");
            yield return Ui.WaitFor("MainMenu");

            yield return Tap(Key.Space);
            yield return new WaitForSecondsRealtime(1.6f);
            var document = Object.FindAnyObjectByType<MainMenuScreen>().GetComponent<UIDocument>();
            Assert.IsNotNull(Ui.Find("tunnel"), "Falling asleep goes through the tunnel.");
            yield return Screenshots.Save("tunnel", document);

            for (var start = Time.realtimeSinceStartup;
                 Ui.Scene != "Duel" && Time.realtimeSinceStartup - start < 10f;)
                yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual("Duel", Ui.Scene);
            Assert.IsTrue(Object.FindAnyObjectByType<DuelScreen>().Config.Tutorial);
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
        public IEnumerator ClickingAZonePutsTheCardThere()
        {
            GameSession.Close();
            SceneManager.LoadScene("Duel");
            yield return null;
            yield return null;
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var document = screen.GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            screen.seed = 1;
            screen.StartDuel();
            yield return null;
            var human = screen.Duel.Players[DuelScreen.Human];
            var card = human.Hand.First(c => c.Card.Type == Duel.CardType.Creature && c.Card.Level <= 3);

            yield return Click(root.Q($"hand-{card.Id}"));
            yield return Click(root.Q("summon-guard"));
            yield return Screenshots.Save("duel_pick_zone", document);
            yield return Click(root.Q("zone-you-creature-2"));

            Assert.IsNotNull(human.Creatures[2], "The creature did not go to the clicked zone.");
            Assert.AreEqual(card.Id, human.Creatures[2].Id);
            var shown = root.Q($"creature-{card.Id}");
            Assert.IsTrue(shown.ClassListContains("guarding"));
            yield return null;
            Assert.Greater(shown.worldBound.width, shown.worldBound.height, "A guarding card should lie sideways.");

            var zones = root.Query(className: "zone").ToList();
            // Layout snaps to whole screen pixels, so allow a pixel or so of difference.
            var first = zones[0].layout.size;
            foreach (var zone in zones)
                Assert.Less(Vector2.Distance(first, zone.layout.size), 4f,
                    $"Zones differ in size: {zone.name} is {zone.layout.size}, {zones[0].name} is {first}.");
            Assert.LessOrEqual(root.Q(className: "board").Query(className: "duelist-bar").Last().worldBound.yMax,
                root.worldBound.yMax + 1f, "The board does not fit on the screen.");
            yield return Screenshots.Save("duel_guard", document);
        }

        [UnityTest]
        public IEnumerator ClickingTheButtonAboveACardAttacksDirectly()
        {
            GameSession.Close();
            SceneManager.LoadScene("Duel");
            yield return null;
            yield return null;
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var document = screen.GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            screen.enemyDelay = 0f;
            screen.seed = 1;
            // An enemy holding only Level 7 creatures can never summon, so the way stays open.
            var giant = new Duel.CardDefinition
                { Id = "giant", Name = "Giant", Type = Duel.CardType.Creature, Level = 7, Attack = 7, Guard = 7 };
            screen.Begin(new DuelConfig
            {
                PlayerDeck = screen.playerDeck.ToDefinitions(),
                EnemyDeck = Enumerable.Repeat(giant, 20).ToList()
            });
            var human = screen.Duel.Players[DuelScreen.Human];
            var fiend = screen.Duel.Players[1];
            var card = human.Hand.First(c => c.Card.Type == Duel.CardType.Creature && c.Card.Level <= 3);
            screen.Perform(Duel.DuelAction.Summon(card.Id, Duel.Stance.Attack, zone: 1));
            screen.Perform(Duel.DuelAction.EndTurn());

            // Wait out the fiend's turn.
            for (var i = 0; i < 600 && screen.Duel.ActivePlayer != DuelScreen.Human; i++) yield return null;
            screen.Perform(Duel.DuelAction.EnterBattle());
            yield return null;

            yield return Click(root.Q($"creature-{card.Id}"));
            var button = root.Q("direct-attack");
            Assert.IsNotNull(button, "No direct attack button.");
            yield return null;
            Assert.LessOrEqual(button.worldBound.yMax, root.Q($"creature-{card.Id}").worldBound.yMin + 1f,
                "The button should sit above the card.");
            var text = button.Q<Button>().MeasureTextSize("Attack directly", 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined);
            Assert.Less(text.x, button.contentRect.width, "Attack directly has to fit on its button.");
            yield return Screenshots.Save("duel_direct_attack", document);

            var sanity = fiend.Sanity;
            yield return Click(button);
            Assert.Less(fiend.Sanity, sanity, "Clicking the button did not attack.");

            yield return Click(root.Query<Button>().ToList().First(b => b.text == "Main phase 2"));
            Assert.AreEqual(Duel.DuelPhase.SecondMain, screen.Duel.Phase);
            var second = human.Hand.First(c => c.Card.Type == Duel.CardType.Creature && c.Card.Level <= 3);
            yield return Click(root.Q($"hand-{second.Id}"));
            Assert.IsNotNull(root.Q("summon-guard"),
                "Nothing to summon with in the second main phase.");
            yield return Screenshots.Save("duel_main_phase_2", document);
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
