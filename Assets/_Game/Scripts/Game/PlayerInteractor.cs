using UnityEngine;
using UnityEngine.InputSystem;

namespace LucidNightmares.Game
{
    /// <summary>
    /// Finds what the player can use and reads the Interact key. It is the only reader of that key,
    /// so one press can never both open a conversation and skip its first line.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Rigidbody2D))]
    public class PlayerInteractor : MonoBehaviour
    {
        public DialogueBox dialogue;
        public float reach = 1.1f;

        public Inventory Inventory { get; private set; }

        private PlayerController _controller;
        private Rigidbody2D _body;
        private InputAction _interact;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _body = GetComponent<Rigidbody2D>();
            _interact = _controller.actions.FindAction("Player/Interact", true);
            Inventory = new Inventory(GameSession.Active ? GameSession.Progress.Data.items : null);
        }

        private void OnEnable() => _interact.Enable();

        private void OnDisable() => _interact.Disable();

        private void Update()
        {
            _controller.IsTalking = dialogue.IsOpen || Modal.IsOpen;
            if (Modal.IsOpen)
            {
                dialogue.ShowPrompt(null);
                return;
            }

            var nearby = dialogue.IsOpen ? null : Nearest();
            dialogue.ShowPrompt(nearby == null ? null : $"E   {nearby.prompt}");

            if (_interact.WasPressedThisFrame()) Press();

            var keyboard = Keyboard.current;
            if (!dialogue.IsOpen || keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) dialogue.Choose(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) dialogue.Choose(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) dialogue.Choose(2);
        }

        /// <summary>What pressing Interact does: continue the conversation, or use what is nearby.</summary>
        public void Press()
        {
            if (dialogue.IsOpen) dialogue.Advance();
            else
            {
                var nearby = Nearest();
                if (nearby != null) nearby.Interact(this);
            }
            _controller.IsTalking = dialogue.IsOpen;
        }

        public void Teleport(Vector2 position)
        {
            _body.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            Physics2D.SyncTransforms();
        }

        private Interactable Nearest()
        {
            var centre = (Vector2)transform.position + new Vector2(0f, -0.3f);
            Interactable best = null;
            var bestDistance = float.MaxValue;
            foreach (var hit in Physics2D.OverlapCircleAll(centre, reach))
            {
                if (!hit.TryGetComponent(out Interactable candidate)) continue;
                var distance = Vector2.Distance(centre, hit.ClosestPoint(centre));
                if (distance >= bestDistance) continue;
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }
    }
}
