using UnityEngine;
using UnityEngine.UIElements;

namespace LucidNightmares.Game
{
    /// <summary>Runs one campaign duel: opening lines, the duel, what it changes, then on to the next.</summary>
    public class NightDirector : MonoBehaviour
    {
        public DuelScreen screen;
        public DialogueBox dialogue;
        public UIDocument reward;
        public StyleSheet styles;

        /// <summary>Tests set this to repeat the same shuffles. 0 leaves the screen's own seed.</summary>
        public static int SeedOverride;

        private Campaign.Encounter _encounter;
        private CardAsset _won;

        private void Start()
        {
            UiKit.Root(reward, styles);
            if (!GameSession.Active) return;

            var progress = GameSession.Progress;
            var act = progress.Act;
            _encounter = progress.Encounter;

            var config = new DuelConfig
            {
                PlayerDeck = progress.PlayerDeck(),
                EnemyDeck = progress.OpponentDeck.ToDefinitions(),
                PlayerRules = progress.PlayerRules(),
                EnemyRules = progress.OpponentRules(),
                OpponentName = _encounter.opponentName,
                RuleText = Duel.CircleRules.Describe(act.circle),
                Tutorial = _encounter.tutorial,
                Continue = Continue
            };
            foreach (var id in progress.Data.tarot)
            {
                var tarot = Duel.Tarot.Find(id);
                var upgraded = progress.Data.upgradedTarot.Contains(id);
                var name = upgraded ? $"{tarot.Name} (upgraded)" : tarot.Name;
                config.RuleText += $"\n{name}: {tarot.Boon} {tarot.Curse}";
                if (upgraded) config.RuleText += $" {tarot.UpgradeText}";
            }

            if (SeedOverride != 0) screen.seed = SeedOverride;
            screen.Finished += OnFinished;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(act.duelMusic);
            dialogue.Play(_encounter.introKnot, () => screen.Begin(config));
        }

        private void OnDestroy()
        {
            if (screen != null) screen.Finished -= OnFinished;
        }

        /// <summary>Saved the moment the duel ends, so quitting on the result screen keeps it.</summary>
        private void OnFinished(bool won)
        {
            var progress = GameSession.Progress;
            progress.Data.playstyle.Add(screen.ThisDuel);
            if (won) _won = progress.Win();
            else progress.Lose();
            GameSession.Save();
        }

        private void Continue(bool won)
        {
            if (!won)
            {
                GameSession.GoToCurrentScene();
                return;
            }
            dialogue.Play(_encounter.winKnot, ShowReward);
        }

        private void ShowReward()
        {
            if (_won == null)
            {
                GameSession.GoToCurrentScene();
                return;
            }

            var root = UiKit.Root(reward, styles);
            var panel = UiKit.Box(root, "menu");
            UiKit.Text(panel, "A new card is yours", "heading");
            UiKit.Box(panel, "tarot-art").style.backgroundImage = new StyleBackground(_won.art);
            UiKit.Text(panel, _won.displayName, "boon");
            UiKit.Text(panel, Duel.CardText.Describe(_won.ToDefinition()), "note");
            UiKit.Button(panel, "Continue", GameSession.GoToCurrentScene).name = "reward-continue";
        }
    }
}
