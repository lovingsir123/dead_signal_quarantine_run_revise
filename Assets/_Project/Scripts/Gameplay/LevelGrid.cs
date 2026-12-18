using UnityEngine;

namespace DeadSignal
{
    /// <summary>
    /// The authored floor mask. Rows are stored bottom-first. '#' is solid, anything else is floor.
    /// </summary>
    public class LevelGrid : MonoBehaviour
    {
        public int width = 44;
        public int height = 34;
        public float cellSize = 1f;
        public Vector2 origin = Vector2.zero;
        public string[] rows;

        public Rect WorldBounds => new Rect(origin.x, origin.y, width * cellSize, height * cellSize);

        public bool IsFloor(int x, int y)
        {
            if (rows == null || y < 0 || y >= rows.Length || y >= height)
            {
                return false;
            }

            string row = rows[y];
            return row != null && x >= 0 && x < row.Length && x < width && row[x] != '#';
        }

        public bool IsFloorWorld(Vector2 world)
        {
            int x = Mathf.FloorToInt((world.x - origin.x) / cellSize);
            int y = Mathf.FloorToInt((world.y - origin.y) / cellSize);
            return IsFloor(x, y);
        }

        public Vector2 CellCenter(int x, int y)
        {
            return origin + new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);
        }

        private void OnDrawGizmosSelected()
        {
            if (rows == null)
            {
                return;
            }

            Gizmos.color = new Color(0.2f, 0.8f, 0.3f, 0.18f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (IsFloor(x, y))
                    {
                        Gizmos.DrawCube(CellCenter(x, y), Vector3.one * (cellSize * 0.9f));
                    }
                }
            }
        }
    }
}
