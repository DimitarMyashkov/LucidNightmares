using System.Collections;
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
        private bool _waking;
        private DeckEditorScreen _editor;

        private void Start()
        {
            UiKit.Root(reward, styles);
            if (!GameSession.Active) return;

            var progress = GameSession.Progress;
            // Left between a win and what comes after it: carry on from there.
            if (progress.HasAftermath)
            {
                Aftermath();
                return;
            }

            _encounter = progress.Encounter;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(progress.Act.duelMusic);
            if (progress.BetweenDuels) ShowBreak();
            else PrepareDuel();
        }

        /// <summary>Between the duels of a night, where the deck can be changed.</summary>
        private void ShowBreak()
        {
            var progress = GameSession.Progress;
            var panel = UiKit.Box(UiKit.Root(reward, styles), "menu");
            UiKit.Text(panel, progress.Data.retrying ? "The night starts again" : "Before the next duel", "heading");
            UiKit.Text(panel,
                $"Duel {progress.Data.encounter + 1} of {progress.Act.encounters.Count}: {_encounter.opponentName}",
                "note");
            UiKit.Button(panel, "Change your deck", () => Editor().Open()).name = "change-deck";
            UiKit.Button(panel, "Start the duel", () =>
            {
                UiKit.Root(reward, styles);
                PrepareDuel();
            }).name = "next-duel";
        }

        /// <summary>The same editor as at the card desk, laid over this scene when first asked for.</summary>
        private DeckEditorScreen Editor()
        {
            if (_editor != null) return _editor;

            var holder = new GameObject("Deck Editor");
            // Its styles have to be set before it wakes.
            holder.SetActive(false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = reward.panelSettings;
            document.sortingOrder = 20;
            _editor = holder.AddComponent<DeckEditorScreen>();
            _editor.styles = styles;
            holder.SetActive(true);
            return _editor;
        }

        /// <summary>Takes the deck as it is now, plays the opening lines and starts the duel.</summary>
        private void PrepareDuel()
        {
            var progress = GameSession.Progress;
            var act = progress.Act;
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
            dialogue.Play(_encounter.introKnot, () => screen.Begin(config));
        }

        private void OnDestroy()
        {
            if (screen != null) screen.Finished -= OnFinished;
        }

        /// <summary>Saved the moment the duel ends, so quitting on the result screen keeps it.</summary>
        private void OnFinished(bool won)
        {
            // The opening dream only counts once its cutscene has played, so quitting before then replays it.
            if (_encounter.tutorial) return;

            var progress = GameSession.Progress;
            progress.Data.playstyle.Add(screen.ThisDuel);
            if (won)
            {
                progress.FadeSouls(screen.Summoned);
                progress.Win();
            }
            else progress.Lose();
            GameSession.Save();
        }

        private void Continue(bool won)
        {
            // Winning or losing, the opening dream ends with waking up.
            if (_encounter.tutorial)
            {
                if (!_waking) StartCoroutine(WakeUp());
                _waking = true;
                return;
            }
            if (won) Aftermath();
            else GameSession.GoToCurrentScene();
        }

        /// <summary>
        /// Everything a win still owes the player: its scene, its cards and what happens to any soul.
        /// Each step is saved as it is done.
        /// </summary>
        private void Aftermath()
        {
            var progress = GameSession.Progress;
            var data = progress.Data;
            if (data.pendingKnot != "")
            {
                // With no duel behind it, the scene plays on black.
                if (screen.Duel == null) UiKit.Box(UiKit.Root(reward, styles), "sleep-screen");
                dialogue.Play(data.pendingKnot, () =>
                {
                    data.pendingKnot = "";
                    Next();
                });
            }
            else if (data.pendingSoul != "" || data.pendingReward != "") ShowReward();
            else if (data.pendingFaded.Count > 0) ShowFaded();
            else if (progress.SoulToChoose != null) ShowChoice(progress.SoulToChoose);
            else GameSession.GoToCurrentScene();
        }

        private void Next()
        {
            GameSession.Save();
            Aftermath();
        }

        /// <summary>Back through the tunnel, eyes open on the name of the game.</summary>
        private IEnumerator WakeUp()
        {
            var root = UiKit.Root(reward, styles);
            yield return Dream.CloseEyes(root);
            yield return Dream.Tunnel(root, false);
            root.Clear();
            ShowTitle(root);
            yield return Dream.OpenEyes(root);
        }

        private void ShowTitle(VisualElement root)
        {
            var screen = UiKit.Box(root, "menu");
            UiKit.Text(screen, "Lucid Nightmares: Devil's Hand", "title");
            var panel = UiKit.Box(screen, "menu-panel");

            void Buttons()
            {
                panel.Clear();
                UiKit.Button(panel, "Begin", () =>
                {
                    root.Clear();
                    UiKit.Box(root, "sleep-screen");
                    dialogue.Play(_encounter.winKnot, FinishOpening);
                }).name = "begin";
                UiKit.Button(panel, "Settings", () =>
                {
                    panel.Clear();
                    SettingsPanel.Build(panel, Buttons);
                }).name = "settings";
                UiKit.Button(panel, "Quit", Application.Quit).name = "quit";
            }

            Buttons();
        }

        private void FinishOpening()
        {
            var progress = GameSession.Progress;
            progress.Data.playstyle.Add(screen.ThisDuel);
            progress.Win();
            // This win's scene is the one that has just played.
            progress.Data.pendingKnot = "";
            Next();
        }

        private void ShowReward()
        {
            var progress = GameSession.Progress;
            var data = progress.Data;
            var card = progress.Campaign.Card(data.pendingReward);
            var soul = data.souls.Find(s => s.id == data.pendingSoul);

            var panel = CardPanel(soul != null ? "A soul is yours" : "A new card is yours",
                soul != null ? progress.CardOf(soul) : card);
            if (soul != null)
            {
                UiKit.Text(panel, "It comes with you as an extra card. You can leave it out when you change your deck.", "note");
                if (card != null) UiKit.Text(panel, $"You also win {card.displayName}.", "note");
            }
            UiKit.Button(panel, "Continue", () =>
            {
                data.pendingSoul = data.pendingReward = "";
                Next();
            }).name = "reward-continue";
        }

        private void ShowFaded()
        {
            var progress = GameSession.Progress;
            var data = progress.Data;
            var soul = data.souls.Find(s => s.id == data.pendingFaded[0]);
            var card = progress.CardOf(soul);
            var gone = soul.fate == SoulFate.Destroyed;

            var panel = CardPanel(gone ? "A soul is destroyed" : "A soul has faded", card);
            if (gone) UiKit.Text(panel, "It had nothing left to give. The card is gone.", "curse");
            UiKit.Button(panel, "Continue", () =>
            {
                data.pendingFaded.RemoveAt(0);
                Next();
            }).name = "reward-continue";
        }

        private void ShowChoice(SoulState soul)
        {
            var progress = GameSession.Progress;
            var stages = progress.Campaign.FindSoul(soul.id).stages;

            var panel = CardPanel("Free this soul, or keep it?", progress.CardOf(soul));
            UiKit.Text(panel, "Free it: the card is gone, and the soul goes home.", "boon");
            UiKit.Text(panel, "Keep it: it can never be freed, and its power fades to this.", "curse");
            UiKit.Text(panel, Duel.CardText.Describe(stages[1].ToDefinition()), "note");

            void Choose(bool keep)
            {
                progress.ChooseSoul(soul.id, keep);
                Next();
            }

            UiKit.Button(panel, "Free the soul", () => Choose(false)).name = "soul-free";
            UiKit.Button(panel, "Keep it", () => Choose(true)).name = "soul-keep";
        }

        private VisualElement CardPanel(string heading, CardAsset card)
        {
            var root = UiKit.Root(reward, styles);
            var panel = UiKit.Box(root, "menu");
            UiKit.Text(panel, heading, "heading");
            UiKit.Box(panel, "tarot-art").style.backgroundImage = new StyleBackground(card.art);
            UiKit.Text(panel, card.displayName, "boon");
            UiKit.Text(panel, Duel.CardText.Describe(card.ToDefinition()), "note");
            return panel;
        }
    }
}
