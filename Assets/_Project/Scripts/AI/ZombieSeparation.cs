using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// Lightweight separation steering so zombies do not stack on a single spot.
    /// The force is capped, wall-checked and only a steering adjustment; path following stays dominant.
    /// </summary>
    [NoAutoStaticsCleanup]
    public class ZombieSeparation : MonoBehaviour
    {
        private static readonly List<ZombieSeparation> All = new List<ZombieSeparation>();

        public float radius = 1.25f;
        [Range(0f, 3f)] public float strength = 0.85f;
        public LayerMask wallMask;

        private void OnEnable()
        {
            if (!All.Contains(this))
            {
                All.Add(this);
            }
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public Vector2 Calculate()
        {
            Vector2 position = transform.position;
            Vector2 force = Vector2.zero;
            int count = 0;

            for (int i = 0; i < All.Count; i++)
            {
                ZombieSeparation other = All[i];
                if (other == null || other == this || !other.isActiveAndEnabled)
                {
                    continue;
                }

                Vector2 delta = position - (Vector2)other.transform.position;
                float distance = delta.magnitude;
                if (distance < 0.001f || distance >= radius)
                {
                    continue;
                }

                // Zero at the edge of personal space, strongest at the centre.
                force += delta.normalized * (1f - distance / radius);
                count++;
            }

            if (count == 0)
            {
                return Vector2.zero;
            }

            force /= count;
            force = Vector2.ClampMagnitude(force, 1f) * strength;

            if (force.sqrMagnitude > 0.0001f && Physics2D.Linecast(position, position + force * 0.75f, wallMask))
            {
                force *= 0.25f;
            }

            return force;
        }
    }
}
