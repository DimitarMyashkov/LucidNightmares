using System.Collections;
using System.Collections.Generic;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LucidNightmares.Tests
{
    /// <summary>
    /// Walks each day with the real physics, without teleporting: to everything that can be used,
    /// through the doors, and to sleep. A wall or a piece of furniture in the way fails the test.
    /// </summary>
    public class DayWalkTests
    {
        private const float Step = 0.25f;

        private string _previousSave;
        private PlayerInteractor _player;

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

        private static readonly string[] Home =
            { "Card Desk", "Keepsake", "Door to Hallway", "Someone", "Door to Bedroom", "Bed" };

        [UnityTest]
        public IEnumerator ThePrologueCanBeExploredAndEndsAtTheFinal() =>
            Explore(0, "DayPrologue", "Someone", "Trophy", "Your Seat");

        [UnityTest]
        public IEnumerator LimboCanBeExploredAndEndsInSleep() => Explore(1, "DayLimbo", Home);

        [UnityTest]
        public IEnumerator GreedCanBeExploredAndEndsInSleep() => Explore(2, "DayGreed", Home);

        [UnityTest]
        public IEnumerator TheLastDayCanBeExploredAndEndsInSleep() => Explore(3, "DayDevil", Home);

        /// <param name="things">Object names in the order to visit them; the last one ends the day.</param>
        private IEnumerator Explore(int act, string scene, params string[] things)
        {
            // A new game opens in a dream, so the day is chosen by hand.
            GameSession.NewGame();
            yield return Ui.WaitFor("Duel");
            GameSession.Progress.Data.act = act;
            GameSession.Progress.Data.stage = Stage.Day;
            GameSession.GoToCurrentScene();
            yield return Ui.WaitFor(scene);

            _player = Object.FindAnyObjectByType<PlayerInteractor>();
            Ui.FinishTalking(_player.dialogue);
            yield return null;
            Time.timeScale = 3f;

            foreach (var name in things)
            {
                var thing = GameObject.Find(name);
                Assert.IsNotNull(thing, $"No '{name}' in {scene}; the active scene is {Ui.Scene}.");
                var target = thing.GetComponent<Interactable>();
                yield return WalkTo(target);

                var before = (Vector2)_player.transform.position;
                Assert.IsTrue(WouldUse(_player.transform.position, target, 0f), $"Arrived, but E would not use {name}.");
                _player.Press();
                yield return null;

                if (target is Door)
                    Assert.Greater(Vector2.Distance(before, _player.transform.position), 5f, $"{name} led nowhere.");
                else if (target is DeckDesk desk)
                {
                    Assert.IsTrue(desk.editor.IsOpen, "The desk did not open the deck editor.");
                    Ui.Press("save-deck");
                }
                else
                {
                    Assert.IsTrue(_player.dialogue.IsOpen, $"Nothing happened at {name}.");
                    Ui.FinishTalking(_player.dialogue);
                }
                yield return null;
            }

            yield return Ui.WaitFor("Duel");
        }

        /// <summary>Finds a way on a grid to a spot where the thing is what E would use, and walks it.</summary>
        private IEnumerator WalkTo(Interactable target)
        {
            var path = FindPath(_player.transform.position, target);
            Assert.IsNotNull(path, $"There is no way to walk to {target.name}.");

            var body = _player.GetComponent<Rigidbody2D>();
            var controller = _player.GetComponent<PlayerController>();
            foreach (var point in path)
            {
                var ticks = 0;
                while (Vector2.Distance(body.position, point) > 0.02f)
                {
                    Assert.Less(ticks++, 100, $"Stuck at {body.position} on the way to {target.name}.");
                    controller.MoveOverride = (point - body.position) / (controller.speed * Time.fixedDeltaTime);
                    yield return new WaitForFixedUpdate();
                }
            }
            controller.MoveOverride = Vector2.zero;
            yield return new WaitForFixedUpdate();
            controller.MoveOverride = null;
            yield return null;
        }

        private List<Vector2> FindPath(Vector2 start, Interactable target)
        {
            var origin = Vector2Int.zero;
            var from = new Dictionary<Vector2Int, Vector2Int> { [origin] = origin };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(origin);
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            while (queue.Count > 0 && from.Count < 5000)
            {
                var cell = queue.Dequeue();
                // Aim a little inside the reach, so that stopping a hair short still counts.
                if (WouldUse(start + (Vector2)cell * Step, target, 0.15f))
                {
                    var path = new List<Vector2>();
                    for (var at = cell; at != origin; at = from[at]) path.Add(start + (Vector2)at * Step);
                    path.Reverse();
                    return path;
                }

                foreach (var direction in directions)
                {
                    var next = cell + direction;
                    if (from.ContainsKey(next) || Blocked(start + (Vector2)next * Step)) continue;
                    from[next] = cell;
                    queue.Enqueue(next);
                }
            }
            return null;
        }

        /// <summary>Whether the player's feet would overlap something solid when standing here.</summary>
        private bool Blocked(Vector2 position)
        {
            var feet = _player.GetComponent<CapsuleCollider2D>();
            var hits = Physics2D.OverlapCapsuleAll(position + feet.offset, feet.size + Vector2.one * 0.05f,
                feet.direction, 0f);
            foreach (var hit in hits)
                if (!hit.isTrigger && hit != feet) return true;
            return false;
        }

        /// <summary>The same choice PlayerInteractor makes, with the reach shortened by a margin.</summary>
        private bool WouldUse(Vector2 position, Interactable target, float margin)
        {
            var centre = position + new Vector2(0f, -0.3f);
            Interactable best = null;
            var bestDistance = _player.reach - margin;
            foreach (var hit in Physics2D.OverlapCircleAll(centre, _player.reach))
            {
                if (!hit.TryGetComponent(out Interactable candidate)) continue;
                var distance = Vector2.Distance(centre, hit.ClosestPoint(centre));
                if (distance >= bestDistance) continue;
                best = candidate;
                bestDistance = distance;
            }
            return best == target;
        }
    }
}
