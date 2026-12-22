using UnityEngine;
using UnityEngine.SceneManagement;

namespace LucidNightmares.Game
{
    /// <summary>
    /// The game being played, kept while scenes change. Scenes opened directly in the editor have no
    /// session and work on their own.
    /// </summary>
    public static class GameSession
    {
        public const string MenuScene = "MainMenu";
        public const string DuelScene = "Duel";
        public const string TarotScene = "Interlude";
        public const string EndingScene = "Ending";

        public static CampaignProgress Progress { get; private set; }
        public static bool Active => Progress != null;

        public static Campaign LoadCampaign() => Resources.Load<Campaign>("Campaign");

        public static bool CanContinue
        {
            get
            {
                var data = SaveSystem.Load();
                return data != null && !data.finished;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => Close();

        public static void NewGame()
        {
            var campaign = LoadCampaign();
            Progress = new CampaignProgress(campaign, CampaignProgress.NewSave(campaign));
            Save();
            GoToCurrentScene();
        }

        public static bool Continue()
        {
            var data = SaveSystem.Load();
            if (data == null) return false;
            Progress = new CampaignProgress(LoadCampaign(), data);
            GoToCurrentScene();
            return true;
        }

        public static void Save()
        {
            if (Active) SaveSystem.Save(Progress.Data);
        }

        public static void BeginNight()
        {
            if (!Active) return;
            Progress.BeginNight();
            Save();
            GoToCurrentScene();
        }

        public static void GoToCurrentScene()
        {
            if (!Active) return;
            // A win that has not finished showing is finished first, in the duel scene.
            if (Progress.HasAftermath)
            {
                Load(DuelScene);
                return;
            }
            switch (Progress.Data.stage)
            {
                case Stage.Day: Load(Progress.Act.dayScene); break;
                case Stage.Night: Load(DuelScene); break;
                case Stage.Tarot: Load(TarotScene); break;
                default: Load(EndingScene); break;
            }
        }

        public static void QuitToMenu()
        {
            Save();
            Close();
            Load(MenuScene);
        }

        /// <summary>Drops the running game without saving it.</summary>
        public static void Close() => Progress = null;

        private static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }
}
