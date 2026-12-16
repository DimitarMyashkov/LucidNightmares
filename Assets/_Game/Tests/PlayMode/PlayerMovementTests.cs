using System.Collections;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LucidNightmares.Tests
{
    public class PlayerMovementTests
    {
        private static IEnumerator Walk(PlayerController player, Vector2 direction, float seconds)
        {
            player.MoveOverride = direction;
            yield return new WaitForSeconds(seconds);
            player.MoveOverride = Vector2.zero;
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator ThePlayerWalksAndWallsStopThem()
        {
            SceneManager.LoadScene("DayTest");
            yield return null;
            var player = Object.FindAnyObjectByType<PlayerController>();
            yield return Screenshots.Save("day");

            // Only a short way: the test character stands further to the right.
            yield return Walk(player, Vector2.right, 0.2f);
            Assert.Greater(player.transform.position.x, 0.5f);

            yield return Walk(player, Vector2.up, 3f);
            Assert.Less(player.transform.position.y, 4.6f, "Walked through the north wall.");
            Assert.Greater(player.transform.position.y, 3.5f, "Did not reach the north wall.");

            player.CanMove = false;
            var held = player.transform.position;
            yield return Walk(player, Vector2.left, 0.3f);
            Assert.AreEqual(held.x, player.transform.position.x, 0.05f);
        }
    }
}
