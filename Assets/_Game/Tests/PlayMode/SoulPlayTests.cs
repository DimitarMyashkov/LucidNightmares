using System.Collections;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LucidNightmares.Tests
{
    /// <summary>The screens a soul brings, reached the way a returning player reaches them.</summary>
    public class SoulPlayTests
    {
        private string _previousSave;

        [SetUp]
        public void UseATemporarySave()
        {
            _previousSave = SaveSystem.PathOverride;
            SaveSystem.PathOverride = Ui.TemporarySave();
        }

        [TearDown]
        public void Restore()
        {
            SaveSystem.PathOverride = _previousSave;
            GameSession.Close();
            Time.timeScale = 1f;
        }

        private static NightDirector Director => Object.FindAnyObjectByType<NightDirector>();

        private static IEnumerator Return()
        {
            GameSession.Save();
            GameSession.GoToCurrentScene();
            yield return null;
            yield return Ui.WaitFor("Duel");
        }

        [UnityTest]
        public IEnumerator ASoulIsShownChosenAndSeenToFadeAfterReturning()
        {
            var campaign = GameSession.LoadCampaign();
            var saved = new CampaignProgress(campaign, CampaignProgress.NewSave(campaign));
            saved.Data.act = 1;
            saved.Data.encounter = 2;
            saved.Data.stage = Stage.Night;
            saved.Win();
            // Quit before the scene after the win.
            SaveSystem.Save(saved.Data);

            GameSession.Continue();
            yield return Ui.WaitFor("Duel");
            Assert.IsTrue(Director.dialogue.IsOpen, "The scene after the win was not played.");
            Ui.FinishTalking(Director.dialogue);
            yield return null;
            yield return Screenshots.Save("soul-reward", Director.reward);
            Ui.Press("reward-continue");
            yield return Ui.WaitFor("Interlude");

            var data = GameSession.Progress.Data;
            data.souls[0].choosing = true;
            yield return Return();
            yield return Screenshots.Save("soul-choice", Director.reward);
            Ui.Press("soul-keep");
            yield return Ui.WaitFor("Interlude");
            Assert.IsTrue(data.souls[0].kept);
            Assert.AreEqual(1, data.souls[0].stage);

            data.pendingFaded.Add("limbo");
            yield return Return();
            yield return Screenshots.Save("soul-faded", Director.reward);
            Ui.Press("reward-continue");
            yield return Ui.WaitFor("Interlude");

            data.act = 2;
            data.stage = Stage.Day;
            GameSession.GoToCurrentScene();
            yield return Ui.WaitFor("DayGreed");
            Ui.FinishTalking(Object.FindAnyObjectByType<PlayerInteractor>().dialogue);
            var editor = Object.FindAnyObjectByType<DeckDesk>().editor;
            editor.Open();
            yield return null;
            yield return Screenshots.Save("soul-deck", editor.GetComponent<UIDocument>());
            Ui.Press("soul-limbo");
            yield return null;
            Ui.Press("save-deck");
            Assert.IsFalse(data.souls[0].inDeck);
        }
    }
}
