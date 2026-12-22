using System.Collections;
using System.Collections.Generic;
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

        /// <summary>The buttons are laid out over the card they belong to, inside the screen.</summary>
        private static void AssertAbove(VisualElement root, string cardName)
        {
            var card = root.Q(cardName).worldBound;
            var buttons = root.Q(className: "card-buttons").Query<Button>().ToList();
            Assert.IsNotEmpty(buttons, cardName);
            var left = buttons.Min(b => b.worldBound.xMin);
            var right = buttons.Max(b => b.worldBound.xMax);
            Assert.That(buttons.Max(b => b.worldBound.yMax), Is.LessThanOrEqualTo(card.yMin + 1), cardName);
            Assert.That(buttons.Max(b => b.worldBound.yMax), Is.GreaterThan(card.yMin - 10), cardName);
            foreach (var button in buttons)
                Assert.That(button.worldBound.width, Is.EqualTo(buttons[0].worldBound.width).Within(1.5f), cardName);
            for (var i = 1; i < buttons.Count; i++)
                Assert.That(buttons[i].worldBound.yMin, Is.GreaterThanOrEqualTo(buttons[i - 1].worldBound.yMax - 1),
                    "Two buttons should stand one above the other.");
            Assert.That((left + right) / 2, Is.EqualTo(card.center.x).Within(4), cardName);
            Assert.That(left, Is.GreaterThanOrEqualTo(root.worldBound.xMin), cardName);
        }

        [UnityTest]
        public IEnumerator EveryCardHasItsButtonsAboveIt()
        {
            yield return Load();
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var document = screen.GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            var seen = new HashSet<CardType>();

            for (var seed = 1; seed <= 30 && seen.Count < 4; seed++)
            {
                screen.seed = seed;
                screen.StartDuel();
                foreach (var card in screen.Duel.Players[DuelScreen.Human].Hand.ToList())
                {
                    screen.ClickHandCard(card.Id);
                    if (root.Q(className: "card-buttons") == null || !seen.Add(card.Card.Type)) continue;
                    // The selected card lifts a little first.
                    yield return new WaitForSeconds(0.4f);
                    AssertAbove(root, $"hand-{card.Id}");
                    Assert.IsNotNull(Ui.Find(card.Card.Type == CardType.Creature ? "summon-guard" : "set"));
                    yield return Screenshots.Save($"buttons-{card.Card.Type}", document);
                }
            }
            Assert.AreEqual(4, seen.Count, "Some type of card was never offered.");
        }

        [UnityTest]
        public IEnumerator ASpellCanBeSetAndCastFromTheBoard()
        {
            yield return Load();
            var screen = Object.FindAnyObjectByType<DuelScreen>();
            var document = screen.GetComponent<UIDocument>();
            var spell = screen.playerDeck.ToDefinitions().First(c =>
                c.Type == CardType.Spell && c.Effects.All(e => !e.NeedsChosenTarget));
            screen.Begin(new DuelConfig
            {
                PlayerDeck = Enumerable.Repeat(spell, 20).ToList(),
                EnemyDeck = screen.enemyDeck.ToDefinitions()
            });
            var you = screen.Duel.Players[DuelScreen.Human];
            var card = you.Hand[0];

            screen.ClickHandCard(card.Id);
            Ui.Press("set");
            Ui.Press("cancel");
            Assert.IsNull(screen.Selection);
            screen.ClickHandCard(card.Id);
            Ui.Press("set");
            screen.ClickZone(1);
            Assert.AreSame(card, you.SpellTraps[1]);

            screen.ClickSetCard(card.Id);
            yield return new WaitForSeconds(0.4f);
            AssertAbove(document.rootVisualElement, $"set-{card.Id}");
            yield return Screenshots.Save("set-spell", document);
            Ui.Press("cast");

            Assert.IsNull(you.SpellTraps[1]);
            CollectionAssert.Contains(you.Discard, card);
        }

        private static void ClickZone(DuelScreen screen, DuelAction action)
        {
            if (screen.Selection != null && screen.Selection.PickableZones().Count > 0) screen.ClickZone(action.Zone);
        }

        internal static void Click(DuelScreen screen, DuelAction action)
        {
            switch (action.Type)
            {
                case ActionType.Summon:
                    screen.ClickHandCard(action.CardId);
                    Ui.Press(action.Stance == Stance.Attack ? "summon-attack" : "summon-guard");
                    ClickCreatures(screen, action);
                    break;
                case ActionType.SetCard:
                    screen.ClickHandCard(action.CardId);
                    Ui.Press("set");
                    ClickZone(screen, action);
                    break;
                case ActionType.CastSpell:
                    if (screen.Duel.Active.Hand.Any(c => c.Id == action.CardId)) screen.ClickHandCard(action.CardId);
                    else screen.ClickSetCard(action.CardId);
                    Ui.Press("cast");
                    ClickCreatures(screen, action);
                    break;
                case ActionType.Attack:
                    screen.ClickCreature(action.CardId);
                    if (action.TargetId == 0) Ui.Press("direct-attack");
                    else screen.ClickCreature(action.TargetId);
                    break;
                case ActionType.ChangeStance:
                    screen.ClickCreature(action.CardId);
                    Ui.Press("change-stance");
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
