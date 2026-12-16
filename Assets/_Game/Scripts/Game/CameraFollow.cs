using UnityEngine;

namespace LucidNightmares.Game
{
    /// <summary>Keeps the camera smoothly on the player.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.15f;

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null) return;
            var goal = new Vector3(target.position.x, target.position.y, transform.position.z);
            // A big jump means the player went through a door, so cut instead of gliding.
            transform.position = Vector2.Distance(goal, transform.position) > 6f
                ? goal
                : Vector3.SmoothDamp(transform.position, goal, ref _velocity, smoothTime);
        }
    }
}
