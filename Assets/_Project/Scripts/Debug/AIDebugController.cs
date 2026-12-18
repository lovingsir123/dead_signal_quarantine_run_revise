using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadSignal
{
    /// <summary>
    /// Runtime AI debugging, rendered with IMGUI so it is visible in Game view and builds.
    /// F3 toggles all overlays. It is read-only: no gameplay state is modified.
    /// </summary>
    public class AIDebugController : MonoBehaviour
    {
        public Camera worldCamera;
        public PlayerController2D player;
        public ZombieBrain[] zombies;

        public bool debugEnabled;
        public bool drawHearing = true;
        public bool drawVision = true;
        public bool drawPaths = true;

        private Texture2D _white;
        private GUIStyle _labelStyle;
        private GUIStyle _legendStyle;
        private Texture2D _labelBackground;

        private void Start()
        {
            if (worldCamera == null)
            {
                worldCamera = Camera.main;
            }

            RefreshZombieCache();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                debugEnabled = !debugEnabled;
                if (debugEnabled)
                {
                    RefreshZombieCache();
                }
            }
        }

        private void RefreshZombieCache()
        {
            zombies = FindObjectsByType<ZombieBrain>();
        }

        private void OnGUI()
        {
            if (!debugEnabled)
            {
                return;
            }

            EnsureResources();

            if (worldCamera == null)
            {
                return;
            }

            DrawLegend();

            for (int i = 0; i < zombies.Length; i++)
            {
                ZombieBrain brain = zombies[i];
                if (brain == null)
                {
                    continue;
                }

                DrawZombieDebug(brain, i);
            }

            DrawLastNoise();
        }

        private void DrawZombieDebug(ZombieBrain brain, int index)
        {
            Vector2 zombieWorld = brain.transform.position;
            Vector2 zombieGui = WorldToGui(zombieWorld);
            ZombiePerception perception = brain.Perception;

            if (drawHearing)
            {
                DrawCircle(zombieGui, brain.hearingRadius * PixelsPerWorldUnit(), new Color(0.25f, 0.78f, 1f, 0.35f), 32);
            }

            if (drawVision && perception != null)
            {
                DrawVisionCone(zombieGui, perception.facingDirection, perception.visionRadius * PixelsPerWorldUnit(), perception.fieldOfView, new Color(1f, 0.87f, 0.2f, 0.6f));
            }

            if (player != null && perception != null)
            {
                Vector2 playerGui = WorldToGui(player.transform.position);
                bool los = perception.DebugHasLineOfSight();
                DrawLine(zombieGui, playerGui, los ? new Color(0.3f, 1f, 0.4f, 0.85f) : new Color(1f, 0.3f, 0.25f, 0.45f), los ? 2.5f : 1.2f);
            }

            if (drawPaths && brain.CurrentPath != null)
            {
                Vector2 previous = zombieGui;
                for (int p = 0; p < brain.CurrentPath.Count; p++)
                {
                    Vector2 point = WorldToGui(brain.CurrentPath[p]);
                    DrawLine(previous, point, new Color(1f, 0.72f, 0.1f, 0.8f), 1.8f);
                    previous = point;
                }

                if (brain.HasDestination)
                {
                    Vector2 destination = WorldToGui(brain.CurrentDestination);
                    DrawCircle(destination, 7f, new Color(1f, 0.6f, 0.1f, 0.9f), 8);
                }
            }

            if (brain.LastKnownPlayerPosition != Vector2.zero)
            {
                Vector2 lastKnown = WorldToGui(brain.LastKnownPlayerPosition);
                DrawX(lastKnown, 8f, new Color(1f, 0.22f, 0.2f, 0.95f), 2f);
            }

            float memoryAge = brain.MemoryAge;
            string memoryText = memoryAge < 0f ? "--" : $"{memoryAge:0.0}s";
            string text =
                $"{brain.Id}   {brain.State.ToString().ToUpperInvariant()}   {(brain.IsLunging ? "LUNGE" : "")}\n" +
                $"VIS {(brain.HasVisual ? "YES" : "NO")}   MEM {memoryText}   AGE {brain.StateAge:0.0}s\n" +
                $"LAST {(int)brain.LastKnownPlayerPosition.x},{(int)brain.LastKnownPlayerPosition.y}   FLANK {brain.FlankSign:+#;-#;0}\n" +
                $"HEAR {brain.hearingRadius:0.0}   VISION {(perception != null ? perception.visionRadius : 0f):0.0}/{(perception != null ? perception.fieldOfView : 0f):0}\n" +
                $"{brain.TransitionInfo}\n" +
                $"PATH {(brain.CurrentPath != null ? brain.CurrentPath.Count : 0)}   TGT {(int)brain.NextWaypoint.x},{(int)brain.NextWaypoint.y}";

            float x = Mathf.Clamp(zombieGui.x + 14f, 4f, Screen.width - 320f);
            float y = Mathf.Clamp(zombieGui.y - 108f - (index % 2) * 12f, 4f, Screen.height - 130f);
            GUI.Label(new Rect(x, y, 315f, 125f), text, _labelStyle);
        }

        private void DrawLastNoise()
        {
            NoiseEvent noise = NoiseSystem.LastNoise;
            if (Time.time - noise.Time > 3f || noise.Radius <= 0f)
            {
                return;
            }

            Vector2 position = WorldToGui(noise.Position);
            float age = Time.time - noise.Time;
            float alpha = Mathf.Clamp01(1f - age / 3f);
            DrawCircle(position, noise.Radius * PixelsPerWorldUnit(), new Color(0.2f, 0.95f, 1f, alpha * 0.45f), 28);
            GUI.Label(new Rect(position.x + 8f, position.y + 8f, 220f, 24f), $"NOISE: {noise.Source}  r={noise.Radius:0.0}", _legendStyle);
        }

        private void DrawLegend()
        {
            string text =
                "AI DEBUG MODE  [F3]  //  READ-ONLY OVERLAY\n" +
                "yellow = vision cone + FOV     blue = hearing radius\n" +
                "orange = A* path / destination   red X = last known player\n" +
                "green/red line = current line of sight";
            GUI.Label(new Rect(12f, 12f, 430f, 70f), text, _legendStyle);
        }

        private void DrawVisionCone(Vector2 origin, Vector2 facing, float radius, float fov, Color color)
        {
            if (facing.sqrMagnitude < 0.001f)
            {
                facing = Vector2.down;
            }

            float baseAngle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
            float half = fov * 0.5f;

            Vector2 left = origin + AngleToGuiVector(baseAngle - half) * radius;
            Vector2 right = origin + AngleToGuiVector(baseAngle + half) * radius;
            DrawLine(origin, left, color, 1.6f);
            DrawLine(origin, right, color, 1.6f);

            int segments = 18;
            Vector2 previous = left;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = baseAngle - half + fov * t;
                Vector2 point = origin + AngleToGuiVector(angle) * radius;
                DrawLine(previous, point, color, 1.4f);
                previous = point;
            }
        }

        private static Vector2 AngleToGuiVector(float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            // GUI Y grows downward, so invert the Y component of a world-space direction.
            return new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
        }

        private Vector2 WorldToGui(Vector2 world)
        {
            Vector3 screen = worldCamera.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private float PixelsPerWorldUnit()
        {
            if (worldCamera == null)
            {
                return 40f;
            }

            float worldHeight = worldCamera.orthographicSize * 2f;
            return Screen.height / Mathf.Max(0.01f, worldHeight);
        }

        private void DrawCircle(Vector2 center, float radius, Color color, int segments)
        {
            Vector2 previous = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                DrawLine(previous, point, color, 1.4f);
                previous = point;
            }
        }

        private void DrawX(Vector2 center, float radius, Color color, float width)
        {
            DrawLine(center + new Vector2(-radius, -radius), center + new Vector2(radius, radius), color, width);
            DrawLine(center + new Vector2(-radius, radius), center + new Vector2(radius, -radius), color, width);
        }

        private void DrawLine(Vector2 from, Vector2 to, Color color, float width)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.color = color;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, from);
            GUI.DrawTexture(new Rect(from.x, from.y - width * 0.5f, length, width), _white);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private void EnsureResources()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }

            if (_labelBackground == null)
            {
                _labelBackground = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _labelBackground.SetPixel(0, 0, new Color(0.02f, 0.04f, 0.03f, 0.86f));
                _labelBackground.Apply();
            }

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    richText = true,
                    wordWrap = true,
                    padding = new RectOffset(6, 6, 5, 5),
                    normal = { textColor = new Color(0.9f, 0.96f, 0.85f), background = _labelBackground }
                };
            }

            if (_legendStyle == null)
            {
                _legendStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    richText = true,
                    wordWrap = true,
                    padding = new RectOffset(7, 7, 6, 6),
                    normal = { textColor = new Color(0.8f, 0.9f, 0.8f), background = _labelBackground }
                };
            }
        }

        private void OnDestroy()
        {
            if (_white != null)
            {
                Destroy(_white);
            }

            if (_labelBackground != null)
            {
                Destroy(_labelBackground);
            }
        }
    }
}
