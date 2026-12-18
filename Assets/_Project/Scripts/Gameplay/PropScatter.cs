using System.Collections.Generic;
using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// Scatters loose crates and clutter over the authored floor on every run.
    /// Runs before GridPathfinder2D builds its grid so the moved crate colliders are included.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PropScatter : MonoBehaviour
    {
        public LevelGrid grid;
        public Vector2[] avoidPoints;

        private const float SolidKeyPointClearance = 2.2f;
        private const float SolidSpacing = 1.4f;
        private const float ClutterKeyPointClearance = 1.3f;
        private const float ClutterSpacing = 0.6f;

        private readonly List<Vector2> _placed = new List<Vector2>();
        private readonly List<Vector2> _blockers = new List<Vector2>();

        private void Awake()
        {
            if (grid == null)
            {
                return;
            }

            CacheBlockers();

            foreach (Transform prop in transform)
            {
                bool solid = prop.name.StartsWith("Crate_");
                if (!solid && !IsClutter(prop.name))
                {
                    continue;
                }

                float clearance = solid ? SolidKeyPointClearance : ClutterKeyPointClearance;
                float spacing = solid ? SolidSpacing : ClutterSpacing;
                if (!TryFindSpot(clearance, spacing, out Vector2 spot))
                {
                    continue;
                }

                prop.localPosition = new Vector3(spot.x, spot.y, prop.localPosition.z);
                float scale = prop.localScale.x * Random.Range(solid ? 0.82f : 0.72f, solid ? 1.14f : 1.28f);
                prop.localScale = new Vector3(scale, scale, 1f);
                _placed.Add(spot);
            }
        }

        private void CacheBlockers()
        {
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Crate_") || IsClutter(child.name))
                {
                    continue;
                }

                Collider2D collider = child.GetComponent<Collider2D>();
                if (collider != null)
                {
                    _blockers.Add(collider.bounds.center);
                }
            }
        }

        private bool TryFindSpot(float clearance, float spacing, out Vector2 spot)
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                int x = Random.Range(1, grid.width - 1);
                int y = Random.Range(1, grid.height - 1);
                if (!IsOpen(x, y))
                {
                    continue;
                }

                Vector2 candidate = grid.CellCenter(x, y);
                if (TooClose(candidate, clearance, spacing))
                {
                    continue;
                }

                spot = candidate;
                return true;
            }

            spot = Vector2.zero;
            return false;
        }

        private bool IsOpen(int x, int y)
        {
            return grid.IsFloor(x, y) && grid.IsFloor(x - 1, y) && grid.IsFloor(x + 1, y)
                && grid.IsFloor(x, y - 1) && grid.IsFloor(x, y + 1);
        }

        private bool TooClose(Vector2 candidate, float clearance, float spacing)
        {
            if (avoidPoints != null)
            {
                foreach (Vector2 point in avoidPoints)
                {
                    if ((point - candidate).sqrMagnitude < clearance * clearance)
                    {
                        return true;
                    }
                }
            }

            float blockerClearance = clearance + 0.6f;
            foreach (Vector2 point in _blockers)
            {
                if ((point - candidate).sqrMagnitude < blockerClearance * blockerClearance)
                {
                    return true;
                }
            }

            foreach (Vector2 point in _placed)
            {
                if ((point - candidate).sqrMagnitude < spacing * spacing)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsClutter(string name)
        {
            return name.StartsWith("Pallet") || name.StartsWith("Papers")
                || name.StartsWith("Debris") || name.StartsWith("Moss");
        }
    }
}
