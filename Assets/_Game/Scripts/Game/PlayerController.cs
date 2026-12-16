using UnityEngine;
using UnityEngine.InputSystem;

namespace LucidNightmares.Game
{
    /// <summary>Top-down walking during the day.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public InputActionAsset actions;
        public float speed = 4f;

        /// <summary>Menus and cutscenes switch this off.</summary>
        public bool CanMove { get; set; } = true;

        /// <summary>Set while a conversation is open, separately from CanMove.</summary>
        public bool IsTalking { get; set; }

        /// <summary>Lets tests and cutscenes walk the player without a keyboard.</summary>
        public Vector2? MoveOverride { get; set; }

        /// <summary>The last direction walked, used to decide what the player is facing.</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;

        private Rigidbody2D _body;
        private InputAction _move;
        private SpriteRenderer _sprite;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _sprite = GetComponent<SpriteRenderer>();
            _move = actions.FindAction("Player/Move", true);
        }

        private void OnEnable() => _move.Enable();

        private void OnDisable()
        {
            _move.Disable();
            _body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            var input = CanMove && !IsTalking ? MoveOverride ?? _move.ReadValue<Vector2>() : Vector2.zero;
            input = Vector2.ClampMagnitude(input, 1f);
            _body.linearVelocity = input * speed;

            if (input.sqrMagnitude < 0.01f) return;
            Facing = input.normalized;
            if (_sprite != null && Mathf.Abs(input.x) > 0.1f) _sprite.flipX = input.x < 0;
        }
    }
}
