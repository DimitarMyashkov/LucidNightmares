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
    public class DuelScreenTests
    {
        private static IEnumerator Load()
        {
            GameSession.Close();
            SceneManager.LoadScene("Duel");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheBoardShowsTheEngineState()
        {
            yield return Load();
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var root = screen.GetComponent<UIDocument>().rootVisualElement;

            var hand = screen.Duel.Players[DuelScreen.Human].Hand;
            Assert.AreEqual(hand.Count, root.Query(className: "in-hand").ToList().Count);
            foreach (var card in hand) Assert.IsNotNull(root.Q($"hand-{card.Id}"));
            Assert.AreEqual(2, root.Query(className: "duelist-bar").ToList().Count);
            Assert.AreEqual(12, root.Query(className: "zone").ToList().Count);
        }

        /// <summary>
        /// Plays whole duels using only the same calls that clicks and buttons make,
        /// which shows that every kind of action can be reached from the screen.
        /// </summary>
        [UnityTest]
        public IEnumerator WholeDuelsCanBePlayedThroughTheScreen()
        {
            yield return Load();
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var document = screen.GetComponent<UIDocument>();
            screen.enemyDelay = 0f;
            var ai = new SimpleAi();
            var tookPicture = false;

            for (var seed = 1; seed <= 5; seed++)
            {
                screen.seed = seed;
                screen.StartDuel();
                var frames = 0;
                while (!screen.Duel.IsOver)
                {
                    Assert.Less(frames++, 3000, $"Seed {seed} got stuck.");
                    if (screen.Duel.ActivePlayer != DuelScreen.Human)
                    {
                        yield return null;
                        continue;
                    }

                    if (!tookPicture && screen.Duel.TurnNumber >= 7)
                    {
                        tookPicture = true;
                        yield return Screenshots.Save("duel", document);
                    }

                    var before = screen.Duel.Log.Count;
                    Click(screen, ai.Choose(screen.Duel));
                    Assert.Greater(screen.Duel.Log.Count + (screen.Duel.IsOver ? 1 : 0), before, "A click did nothing.");
                    yield return null;
                }
                Assert.IsNotNull(document.rootVisualElement.Q(className: "overlay"), "No result screen.");
            }
            yield return Screenshots.Save("duel_result", document);
        }

        private static void ClickZone(DuelScreen screen, DuelAction action)
        {
            if (screen.Selection != null && screen.Selection.PickableZones().Count > 0) screen.ClickZone(action.Zone);
        }

        internal static void Click(DuelScreen screen, DuelAction action)
        {
            var legal = screen.Duel.LegalActions();
            switch (action.Type)
            {
                case ActionType.Summon:
                    screen.ClickHandCard(action.CardId);
                    screen.Choose(legal.Where(a => a.Type == ActionType.Summon && a.CardId == action.CardId &&
                                                   a.Stance == action.Stance));
                    ClickCreatures(screen, action);
                    break;
                case ActionType.SetCard:
                    screen.ClickHandCard(action.CardId);
                    screen.Choose(legal.Where(a => a.Type == ActionType.SetCard && a.CardId == action.CardId));
                    ClickZone(screen, action);
                    break;
                case ActionType.CastSpell:
                    screen.ClickHandCard(action.CardId);
                    screen.Choose(legal.Where(a => a.Type == ActionType.CastSpell && a.CardId == action.CardId));
                    ClickCreatures(screen, action);
                    break;
                case ActionType.Attack:
                    screen.ClickCreature(action.CardId);
                    if (action.TargetId == 0) Ui.Press("direct-attack");
                    else screen.ClickCreature(action.TargetId);
                    break;
                case ActionType.Discard:
                    screen.ClickHandCard(action.CardId);
                    break;
                default:
                    screen.Perform(action);
                    break;
            }
        }

        private static void ClickCreatures(DuelScreen screen, DuelAction action)
        {
            foreach (var id in action.Sacrifices)
                if (screen.Selection != null) screen.ClickCreature(id);
            ClickZone(screen, action);
            if (screen.Selection != null && action.TargetId != 0) screen.ClickCreature(action.TargetId);
        }
    }
}
