using System.Collections;
using System.IO;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace LucidNightmares.Tests
{
    /// <summary>Helpers for tests that walk through the game's screens.</summary>
    public static class Ui
    {
        public static string Scene => SceneManager.GetActiveScene().name;

        public static VisualElement Find(string name)
        {
            foreach (var document in Object.FindObjectsByType<UIDocument>())
            {
                var found = document.rootVisualElement?.Q(name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Activates a button the way the keyboard or a gamepad does.</summary>
        public static void Press(string name)
        {
            var button = Find(name);
            Assert.IsNotNull(button, $"No button '{name}' in {Scene}.");
            Assert.IsTrue(button.enabledSelf, $"Button '{name}' is switched off.");
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        public static IEnumerator WaitFor(string scene)
        {
            for (var i = 0; i < 600 && Scene != scene; i++) yield return null;
            Assert.AreEqual(scene, Scene);
            yield return null;
            yield return null;
        }

        public static void FinishTalking(DialogueBox dialogue)
        {
            for (var i = 0; i < 30 && dialogue != null && dialogue.IsOpen; i++)
            {
                if (dialogue.Runner.Choices.Count > 0) dialogue.Choose(0);
                else dialogue.Advance();
            }
        }

        public static string TemporarySave() =>
            Path.Combine(Path.GetTempPath(), $"lucid-play-{System.Guid.NewGuid()}", "save.json");
    }
}
