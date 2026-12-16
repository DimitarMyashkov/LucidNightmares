using System.Collections;
using System.Linq;
using LucidNightmares.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LucidNightmares.Tests
{
    public class InteractionTests
    {
        private PlayerInteractor _player;
        private DialogueBox _dialogue;

        private IEnumerator Load()
        {
            SceneManager.LoadScene("DayTest");
            yield return null;
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerInteractor>();
            _dialogue = _player.dialogue;
        }

        private IEnumerator StandAt(float x, float y)
        {
            _player.Teleport(new Vector2(x, y));
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        private void FinishTalking()
        {
            for (var i = 0; i < 20 && _dialogue.IsOpen; i++) _player.Press();
            Assert.IsFalse(_dialogue.IsOpen, "The conversation did not end.");
        }

        [UnityTest]
        public IEnumerator ExaminingShowsLinesAndHoldsThePlayerStill()
        {
            yield return Load();
            yield return StandAt(-3.3f, 2.3f);

            _player.Press();

            Assert.IsTrue(_dialogue.IsOpen);
            StringAssert.Contains("bed", _dialogue.Runner.Text);
            Assert.IsTrue(_player.GetComponent<PlayerController>().IsTalking);

            _player.Press();
            StringAssert.Contains("second line", _dialogue.Runner.Text);
            FinishTalking();
            Assert.IsFalse(_player.GetComponent<PlayerController>().IsTalking);
        }

        [UnityTest]
        public IEnumerator ConversationsBranchAndAreRemembered()
        {
            yield return Load();
            yield return StandAt(1.4f, 1.6f);

            _player.Press();
            Assert.AreEqual("Test character", _dialogue.Runner.Speaker);
            CollectionAssert.AreEqual(new[] { "Answer A", "Answer B" }, _dialogue.Runner.Choices);
            yield return Screenshots.Save("dialogue", _dialogue.GetComponent<UIDocument>());

            _player.Press();
            Assert.AreEqual(2, _dialogue.Runner.Choices.Count, "Continuing must not skip a choice.");
            _dialogue.Choose(1);
            StringAssert.Contains("picked B", _dialogue.Runner.Text);
            FinishTalking();

            _player.Press();
            StringAssert.Contains("already talked", _dialogue.Runner.Text);
            FinishTalking();
        }

        [UnityTest]
        public IEnumerator TheKeyOpensTheDoorBetweenTheTwoRooms()
        {
            yield return Load();

            yield return StandAt(4.6f, 0f);
            _player.Press();
            StringAssert.Contains("locked", _dialogue.Runner.Text);
            FinishTalking();

            yield return StandAt(-3f, -1.8f);
            _player.Press();
            Assert.IsTrue(_player.Inventory.Has("test_key"));
            Assert.IsNull(GameObject.Find("Key"), "The key is still in the room.");
            FinishTalking();

            yield return StandAt(4.6f, 0f);
            _player.Press();
            yield return null;
            Assert.Greater(_player.transform.position.x, 14f, "Not in the second room.");
            Assert.Greater(Camera.main.transform.position.x, 13f, "The camera did not follow.");

            _player.Press();
            yield return null;
            Assert.Less(_player.transform.position.x, 6f, "The door back did not work.");
        }

        [UnityTest]
        public IEnumerator TheInteractKeyWorks()
        {
            var settings = InputSystem.settings;
            var previous = settings.backgroundBehavior;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var previousEditor = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return Load();
                yield return StandAt(-3.3f, 2.3f);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;

                Assert.IsTrue(_dialogue.IsOpen, "Pressing E did nothing.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = previous;
                settings.editorInputBehaviorInPlayMode = previousEditor;
            }
        }
    }
}
