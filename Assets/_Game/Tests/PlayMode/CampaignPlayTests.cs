using System.Collections;
using System.Linq;
using LucidNightmares.Duel;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LucidNightmares.Tests
{
    /// <summary>Plays the game from the main menu to the credits through its real screens.</summary>
    public class CampaignPlayTests
    {
        private string _previousSave;
        private int _duels;
        private bool _triedEditor;
        private bool _triedContinue;
        private bool _changedBetweenDuels;
        private int _soulsKept;
        private readonly System.Collections.Generic.HashSet<string> _pictures =
            new System.Collections.Generic.HashSet<string>();

        [SetUp]
        public void UseATemporarySave()
        {
            _previousSave = SaveSystem.PathOverride;
            SaveSystem.PathOverride = Ui.TemporarySave();
            Dream.Instant = true;
        }

        [TearDown]
        public void Restore()
        {
            SaveSystem.PathOverride = _previousSave;
            NightDirector.SeedOverride = 0;
            Dream.Instant = false;
            GameSession.Close();
            Time.timeScale = 1f;
        }

        private IEnumerator Picture(string name)
        {
            if (!_pictures.Add(name)) yield break;
            yield return Screenshots.Save(name, Object.FindAnyObjectByType<UIDocument>());
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheWholeGameCanBePlayed()
        {
            SceneManager.LoadScene("MainMenu");
            yield return Ui.WaitFor("MainMenu");
            Assert.IsNotNull(Ui.Find("close-your-eyes"), "The first launch opens on a dark screen.");
            Assert.IsNull(Ui.Find("new-game"), "There is no menu before the first dream.");
            yield return Picture("close-your-eyes");

            Object.FindAnyObjectByType<MainMenuScreen>().CloseEyes();
            yield return Ui.WaitFor("Duel");

            var steps = 0;
            while (Ui.Scene != "MainMenu")
            {
                Assert.Less(steps++, 600, $"Stuck in {Ui.Scene}, act {GameSession.Progress?.Data.act}.");
                if (Ui.Scene.StartsWith("Day")) yield return Day();
                else if (Ui.Scene == "Duel") yield return Night();
                else if (Ui.Scene == "Interlude") yield return Draw();
                else if (Ui.Scene == "Ending") yield return End();
                yield return null;
            }

            yield return null;
            yield return Picture("menu");
            Assert.IsNull(Ui.Find("continue"), "A finished game is not continued.");
            Assert.IsTrue(SaveSystem.Load().finished);
            var finished = SaveSystem.Load();
            Assert.AreEqual(3, finished.tarot.Count + finished.upgradedTarot.Count, "One pick after each act.");
            Assert.IsNotEmpty(finished.upgradedTarot);
            Assert.IsTrue(_triedEditor && _triedContinue && _changedBetweenDuels);
            Assert.AreEqual(2, finished.souls.Count, "Both souls were won.");
            Debug.Log($"Souls kept after first use: {_soulsKept}.");
            Debug.Log($"The whole game was finished after {_duels} duels.");
        }

        private IEnumerator Day()
        {
            yield return null;
            var scene = Ui.Scene;
            var player = Object.FindAnyObjectByType<PlayerInteractor>();
            var dialogue = player.dialogue;
            yield return Picture($"day_{scene}_opening");
            Ui.FinishTalking(dialogue);

            var data = GameSession.Progress.Data;
            if (data.act == 1 && !_triedContinue) yield return LeaveAndContinue(data);
            if (Ui.Scene != scene) yield break;
            player = Object.FindAnyObjectByType<PlayerInteractor>();
            dialogue = player.dialogue;

            if (data.act == 1 && !_triedEditor) yield return SwapACard(player);
            yield return Picture($"day_{scene}");

            var gate = Object.FindAnyObjectByType<NightGate>();
            yield return StandBy(player, gate);
            player.Press();
            Ui.FinishTalking(dialogue);
            yield return Ui.WaitFor("Duel");
        }

        private static IEnumerator StandBy(PlayerInteractor player, Component thing)
        {
            var side = thing.transform.position.x < 0 ? 1.1f : -1.1f;
            player.Teleport((Vector2)thing.transform.position + new Vector2(side, 0.2f));
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        private IEnumerator LeaveAndContinue(SaveData data)
        {
            _triedContinue = true;
            var before = JsonUtility.ToJson(data);
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.SetPaused(true);
            Assert.AreEqual(0f, Time.timeScale);
            yield return Screenshots.Save("pause", pause.GetComponent<UIDocument>());
            GameSession.QuitToMenu();
            yield return Ui.WaitFor("MainMenu");
            Assert.IsFalse(GameSession.Active);

            Ui.Press("continue");
            yield return Ui.WaitFor("DayLimbo");

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(before, JsonUtility.ToJson(GameSession.Progress.Data), "The same game came back.");
            Ui.FinishTalking(Object.FindAnyObjectByType<PlayerInteractor>().dialogue);
        }

        private IEnumerator SwapACard(PlayerInteractor player)
        {
            _triedEditor = true;
            var desk = Object.FindAnyObjectByType<DeckDesk>();
            yield return StandBy(player, desk);
            player.Press();
            var editor = desk.editor;
            Assert.IsTrue(editor.IsOpen, "The desk did not open the deck editor.");

            editor.Remove("night_light");
            yield return null;
            Assert.IsFalse(Ui.Find("save-deck").enabledSelf, "19 cards must not be saved.");
            Ui.Press("own-sore_loser");
            yield return null;
            yield return Screenshots.Save("deck_editor", editor.GetComponent<UIDocument>());
            Ui.Press("save-deck");

            Assert.IsFalse(editor.IsOpen);
            Assert.AreEqual(1, SaveData.Count(SaveSystem.Load().deck, "sore_loser"));
        }

        private IEnumerator Night()
        {
            NightDirector.SeedOverride = ++_duels;
            Assert.Less(_duels, 250, "The AI cannot get through the game; the balance is off.");
            // The director has already started, so the seed is set on the screen too.
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var director = Object.FindAnyObjectByType<NightDirector>();
            screen.seed = _duels;
            screen.enemyDelay = 0f;
            var data = GameSession.Progress.Data;
            var tutorial = GameSession.Progress.Encounter.tutorial;
            var added = "";
            if (Ui.Find("next-duel") != null)
            {
                Assert.IsTrue(data.encounter > 0 || data.retrying, "Offered before a night's first duel.");
                if (!_changedBetweenDuels) yield return ChangeDeckBetweenDuels(data, id => added = id);
                Ui.Press("next-duel");
                yield return null;
            }
            else Assert.IsTrue(data.encounter == 0 && !data.retrying, "No chance to change the deck.");
            Ui.FinishTalking(director.dialogue);
            yield return null;
            Assert.IsNotNull(screen.Duel, "The duel did not start.");
            if (added != "")
                Assert.IsTrue(screen.Config.PlayerDeck.Any(c => c.Id == added), "The changed deck is not used.");
            if (data.act == 1 && _triedEditor)
                Assert.IsTrue(screen.Config.PlayerDeck.Any(c => c.Id == "sore_loser"), "The edited deck is not used.");

            var ai = new SimpleAi();
            var frames = 0;
            while (!screen.Duel.IsOver)
            {
                Assert.Less(frames++, 4000, "The duel got stuck.");
                if (screen.Duel.ActivePlayer == DuelScreen.Human)
                {
                    if (tutorial && screen.Duel.TurnNumber >= 3) yield return Picture("tutorial");
                    DuelScreenTests.Click(screen, ai.Choose(screen.Duel));
                }
                yield return null;
            }

            var won = screen.Duel.Result == DuelResult.FirstWins;
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            var button = root.Q(className: "overlay")?.Q<Button>();
            Assert.IsNotNull(button, "No result screen.");
            screen.Config.Continue(won);

            if (tutorial)
            {
                for (var i = 0; i < 30 && Ui.Find("begin") == null; i++) yield return null;
                yield return Picture("title");
                Ui.Press("begin");
                yield return Picture("opening-cutscene");
            }

            if (won || tutorial) yield return Aftermath(director);
            yield return null;
            yield return null;
        }

        /// <summary>Puts a card not in the deck in place of one that is, from the screen between duels.</summary>
        private IEnumerator ChangeDeckBetweenDuels(SaveData data, System.Action<string> added)
        {
            var spare = data.collection.FirstOrDefault(c => SaveData.Count(data.deck, c.id) == 0);
            if (spare == null) yield break;

            _changedBetweenDuels = true;
            yield return Picture("between-duels");
            Ui.Press("change-deck");
            yield return null;
            var editor = Object.FindAnyObjectByType<DeckEditorScreen>();
            Assert.IsTrue(editor.IsOpen, "The deck editor did not open between duels.");
            editor.Remove(data.deck.First(c => c.id != "sore_loser").id);
            yield return null;
            Ui.Press($"own-{spare.id}");
            yield return null;
            yield return Screenshots.Save("between-duels-editor", editor.GetComponent<UIDocument>());
            Ui.Press("save-deck");
            Assert.IsFalse(editor.IsOpen);
            added(spare.id);
        }

        /// <summary>The scene after a win, then its cards and whatever happens to a soul.</summary>
        private IEnumerator Aftermath(NightDirector director)
        {
            for (var step = 0; step < 8; step++)
            {
                Ui.FinishTalking(director.dialogue);
                yield return null;
                if (Ui.Find("soul-keep") != null)
                {
                    yield return Picture("soul-choice");
                    Ui.Press("soul-keep");
                    _soulsKept++;
                }
                else if (Ui.Find("reward-continue") != null)
                {
                    var soul = GameSession.Progress.Data.pendingSoul != "";
                    yield return Picture(soul ? "soul-reward" : "reward");
                    Ui.Press("reward-continue");
                }
                else yield break;
                // The next step is either here or in a newly loaded scene.
                if (director == null) yield break;
            }
        }

        private IEnumerator Draw()
        {
            yield return null;
            Ui.Press("draw");
            yield return Picture("tarot-offer");
            // Take a card the first time, and upgrade it the second.
            if (Ui.Find("upgrade-0") == null) Ui.Press("choose-0");
            else
            {
                yield return Picture("tarot-upgrade");
                Ui.Press("upgrade-0");
            }
            yield return Picture("tarot");
            Ui.Press("continue");
            yield return null;
            yield return null;
        }

        private IEnumerator End()
        {
            yield return null;
            var ending = Object.FindAnyObjectByType<EndingScreen>();
            Ui.FinishTalking(ending.dialogue);
            yield return null;
            yield return Picture("credits");
            Ui.Press("menu");
            yield return Ui.WaitFor("MainMenu");
        }
    }
}
