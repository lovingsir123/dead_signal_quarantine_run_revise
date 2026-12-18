using System.Collections.Generic;
using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// Grid A* over the authored floor mask plus clearance checks against wall colliders.
    /// Paths are recalculated on demand (throttled by the zombies) and smoothed with linecasts.
    /// </summary>
    public class GridPathfinder2D : MonoBehaviour
    {
        [Header("Grid")]
        public LevelGrid levelGrid;
        public float cellSize = 0.5f;
        public LayerMask wallMask;
        [Tooltip("Extra clearance around walkable cells, in cells.")]
        public float clearance = 1.1f;

        [Header("Debug")]
        public bool drawGizmos;

        public bool IsReady { get; private set; }
        public int GridWidth { get; private set; }
        public int GridHeight { get; private set; }
        public Vector2 Origin => levelGrid != null ? levelGrid.origin : Vector2.zero;

        private bool[] _walkable;

        private void Awake()
        {
            BuildGrid();
        }

        public void BuildGrid()
        {
            if (levelGrid == null)
            {
                Debug.LogError("[GridPathfinder2D] LevelGrid is not assigned.", this);
                return;
            }

            Physics2D.SyncTransforms();

            Rect bounds = levelGrid.WorldBounds;
            GridWidth = Mathf.Max(1, Mathf.RoundToInt(bounds.width / cellSize));
            GridHeight = Mathf.Max(1, Mathf.RoundToInt(bounds.height / cellSize));
            _walkable = new bool[GridWidth * GridHeight];

            Vector2 checkSize = Vector2.one * (cellSize * clearance);

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    Vector2 center = CellToWorld(x, y);
                    bool floor = levelGrid.IsFloorWorld(center);
                    bool clear = floor && Physics2D.OverlapBox(center, checkSize, 0f, wallMask) == null;
                    _walkable[y * GridWidth + x] = clear;
                }
            }

            IsReady = true;
        }

        public bool IsWalkableCell(int x, int y)
        {
            return _walkable != null && x >= 0 && y >= 0 && x < GridWidth && y < GridHeight && _walkable[y * GridWidth + x];
        }

        public bool IsWalkableWorld(Vector2 world)
        {
            WorldToCell(world, out int x, out int y);
            return IsWalkableCell(x, y);
        }

        public Vector2 CellToWorld(int x, int y)
        {
            return Origin + new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);
        }

        public void WorldToCell(Vector2 world, out int x, out int y)
        {
            x = Mathf.FloorToInt((world.x - Origin.x) / cellSize);
            y = Mathf.FloorToInt((world.y - Origin.y) / cellSize);
        }

        public List<Vector2> FindPath(Vector2 startWorld, Vector2 targetWorld)
        {
            if (!IsReady)
            {
                BuildGrid();
            }

            if (_walkable == null)
            {
                return null;
            }

            WorldToCell(startWorld, out int sx, out int sy);
            WorldToCell(targetWorld, out int tx, out int ty);

            if (!TryFindNearestWalkable(sx, sy, out sx, out sy))
            {
                return null;
            }

            if (!TryFindNearestWalkable(tx, ty, out tx, out ty))
            {
                return null;
            }

            int start = sy * GridWidth + sx;
            int goal = ty * GridWidth + tx;

            if (start == goal)
            {
                return new List<Vector2> { CellToWorld(tx, ty) };
            }

            int total = GridWidth * GridHeight;
            float[] g = new float[total];
            float[] f = new float[total];
            int[] cameFrom = new int[total];
            bool[] closed = new bool[total];
            bool[] inOpen = new bool[total];

            for (int i = 0; i < total; i++)
            {
                g[i] = float.PositiveInfinity;
                f[i] = float.PositiveInfinity;
                cameFrom[i] = -1;
            }

            var open = new List<int>(128);
            g[start] = 0f;
            f[start] = Heuristic(sx, sy, tx, ty);
            open.Add(start);
            inOpen[start] = true;

            bool found = false;
            int guard = 0;

            while (open.Count > 0 && guard++ < total * 4)
            {
                int bestIndex = 0;
                for (int i = 1; i < open.Count; i++)
                {
                    if (f[open[i]] < f[open[bestIndex]])
                    {
                        bestIndex = i;
                    }
                }

                int current = open[bestIndex];
                open.RemoveAt(bestIndex);
                inOpen[current] = false;

                if (current == goal)
                {
                    found = true;
                    break;
                }

                closed[current] = true;
                int cx = current % GridWidth;
                int cy = current / GridWidth;

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        int nx = cx + dx;
                        int ny = cy + dy;
                        if (!IsWalkableCell(nx, ny))
                        {
                            continue;
                        }

                        // Prevent squeezing diagonally through wall corners.
                        if (dx != 0 && dy != 0)
                        {
                            if (!IsWalkableCell(cx + dx, cy) || !IsWalkableCell(cx, cy + dy))
                            {
                                continue;
                            }
                        }

                        int neighbor = ny * GridWidth + nx;
                        if (closed[neighbor])
                        {
                            continue;
                        }

                        float step = (dx != 0 && dy != 0) ? 1.4142f : 1f;
                        float tentative = g[current] + step;

                        if (tentative >= g[neighbor])
                        {
                            continue;
                        }

                        cameFrom[neighbor] = current;
                        g[neighbor] = tentative;
                        f[neighbor] = tentative + Heuristic(nx, ny, tx, ty);

                        if (!inOpen[neighbor])
                        {
                            open.Add(neighbor);
                            inOpen[neighbor] = true;
                        }
                    }
                }
            }

            if (!found)
            {
                return null;
            }

            var raw = new List<Vector2>(64);
            int node = goal;
            while (node != -1)
            {
                raw.Add(CellToWorld(node % GridWidth, node / GridWidth));
                if (node == start)
                {
                    break;
                }
                node = cameFrom[node];
            }

            raw.Reverse();
            smooth(raw);
            return raw;
        }

        private static float Heuristic(int x, int y, int tx, int ty)
        {
            int dx = Mathf.Abs(x - tx);
            int dy = Mathf.Abs(y - ty);
            return (dx + dy) + (1.4142f - 2f) * Mathf.Min(dx, dy);
        }

        private bool TryFindNearestWalkable(int x, int y, out int resultX, out int resultY)
        {
            if (IsWalkableCell(x, y))
            {
                resultX = x;
                resultY = y;
                return true;
            }

            for (int radius = 1; radius <= 10; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius)
                        {
                            continue;
                        }

                        int nx = x + dx;
                        int ny = y + dy;
                        if (IsWalkableCell(nx, ny))
                        {
                            resultX = nx;
                            resultY = ny;
                            return true;
                        }
                    }
                }
            }

            resultX = x;
            resultY = y;
            return false;
        }

        private void smooth(List<Vector2> points)
        {
            if (points.Count < 3)
            {
                return;
            }

            var result = new List<Vector2>(points.Count);
            int index = 0;
            result.Add(points[0]);

            while (index < points.Count - 1)
            {
                int farthest = index + 1;
                int limit = Mathf.Min(points.Count - 1, index + 14);

                for (int j = limit; j > index + 1; j--)
                {
                    if (!Physics2D.Linecast(points[index], points[j], wallMask))
                    {
                        farthest = j;
                        break;
                    }
                }

                result.Add(points[farthest]);
                index = farthest;
            }

            points.Clear();
            points.AddRange(result);
        }

        public Vector2 GetRandomPointNear(Vector2 center, float radius)
        {
            for (int i = 0; i < 48; i++)
            {
                Vector2 candidate = center + Random.insideUnitCircle * radius;
                if (IsWalkableWorld(candidate))
                {
                    return candidate;
                }
            }

            return GetNearestWalkableWorld(center);
        }

        public Vector2 GetNearestWalkableWorld(Vector2 world)
        {
            WorldToCell(world, out int x, out int y);
            if (TryFindNearestWalkable(x, y, out int rx, out int ry))
            {
                return CellToWorld(rx, ry);
            }
            return world;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos || _walkable == null)
            {
                return;
            }

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    Gizmos.color = _walkable[y * GridWidth + x]
                        ? new Color(0.15f, 0.8f, 0.35f, 0.08f)
                        : new Color(0.9f, 0.15f, 0.1f, 0.08f);
                    Gizmos.DrawCube(CellToWorld(x, y), Vector3.one * (cellSize * 0.92f));
                }
            }
        }
    }
}
