using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// Configurable vision cone with wall occlusion. Hearing is handled by ZombieBrain via NoiseSystem.
    /// </summary>
    public class ZombiePerception : MonoBehaviour
    {
        public PlayerController2D player;
        public float visionRadius = 8.5f;
        [Range(10f, 360f)] public float fieldOfView = 108f;
        public LayerMask occlusionMask;
        public Vector2 facingDirection = Vector2.down;

        public bool HasVisual { get; private set; }
        public float LastSeenDistance { get; private set; }

        public bool CanSeePlayer(out float distance)
        {
            bool result = Evaluate(true, out distance);
            HasVisual = result;
            if (result)
            {
                LastSeenDistance = distance;
            }
            return result;
        }

        public bool DebugHasLineOfSight()
        {
            return Evaluate(false, out _);
        }

        private bool Evaluate(bool writeVisual, out float distance)
        {
            distance = float.MaxValue;
            if (player == null || player.GetComponent<PlayerHealth>() == null)
            {
                return false;
            }

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health.IsDead)
            {
                return false;
            }

            Vector2 eye = transform.position;
            Vector2 target = player.transform.position;
            Vector2 delta = target - eye;
            distance = delta.magnitude;

            if (distance > visionRadius)
            {
                return false;
            }

            if (distance > 1.8f)
            {
                float angle = Vector2.Angle(facingDirection.sqrMagnitude > 0.001f ? facingDirection : Vector2.down, delta);
                if (angle > fieldOfView * 0.5f)
                {
                    return false;
                }
            }

            if (Physics2D.Linecast(eye, target, occlusionMask))
            {
                return false;
            }

            return true;
        }
    }
}
