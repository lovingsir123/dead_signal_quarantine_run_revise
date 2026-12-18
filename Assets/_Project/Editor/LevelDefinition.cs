using UnityEngine;

namespace DeadSignal.EditorTools
{
    /// <summary>Floor artwork available to the level builder.</summary>
    public enum FloorTile
    {
        Street,
        Maintenance,
        Corridor,
        Control,
        Extraction,
        Security
    }

    /// <summary>Extra non-colliding set dressing placed under the Props root.</summary>
    public enum DecorSprite
    {
        Pallet,
        Papers,
        Debris1,
        Debris2,
        Debris3,
        Bush,
        Bush2,
        Flat
    }

    public sealed class FloorRegion
    {
        public readonly string name;
        public readonly int x;
        public readonly int y;
        public readonly int width;
        public readonly int height;
        public readonly FloorTile tile;
        public readonly Color tint;
        public readonly int order;

        public FloorRegion(string name, int x, int y, int width, int height, FloorTile tile, Color tint, int order)
        {
            this.name = name;
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
            this.tile = tile;
            this.tint = tint;
            this.order = order;
        }
    }

    public sealed class PropDef
    {
        public readonly string name;
        public readonly DecorSprite sprite;
        public readonly Vector2 position;
        public readonly Vector2 scale;
        public readonly int order;
        public readonly Color tint;

        public PropDef(string name, DecorSprite sprite, float x, float y, float scale, int order, Color? tint = null)
        {
            this.name = name;
            this.sprite = sprite;
            position = new Vector2(x, y);
            this.scale = new Vector2(scale, scale);
            this.order = order;
            this.tint = tint ?? Color.white;
        }

        private PropDef(string name, DecorSprite sprite, float x, float y, float width, float height, Color tint, int order)
        {
            this.name = name;
            this.sprite = sprite;
            position = new Vector2(x, y);
            scale = new Vector2(width, height);
            this.order = order;
            this.tint = tint;
        }

        public static PropDef Flat(string name, float x, float y, float width, float height, Color tint, int order)
        {
            return new PropDef(name, DecorSprite.Flat, x, y, width, height, tint, order);
        }
    }

    public sealed class LabelDef
    {
        public readonly string text;
        public readonly Vector2 position;
        public readonly float size;
        public readonly Color color;

        public LabelDef(string text, float x, float y, float size, Color color)
        {
            this.text = text;
            position = new Vector2(x, y);
            this.size = size;
            this.color = color;
        }
    }

    public sealed class ZoneDef
    {
        public readonly string name;
        public readonly Vector2 center;
        public readonly Vector2 size;
        public readonly string title;
        public readonly string subtitle;

        public ZoneDef(string name, float centerX, float centerY, float width, float height, string title, string subtitle)
        {
            this.name = name;
            center = new Vector2(centerX, centerY);
            size = new Vector2(width, height);
            this.title = title;
            this.subtitle = subtitle;
        }
    }

    public sealed class LightDef
    {
        public readonly string name;
        public readonly Vector2 position;
        public readonly Color color;
        public readonly float intensity;
        public readonly float radius;
        public readonly bool flicker;

        public LightDef(string name, float x, float y, Color color, float intensity, float radius, bool flicker)
        {
            this.name = name;
            position = new Vector2(x, y);
            this.color = color;
            this.intensity = intensity;
            this.radius = radius;
            this.flicker = flicker;
        }
    }

    /// <summary>
    /// Everything the editor needs to emit one self-contained gameplay scene.
    /// Data only: runtime mechanics are untouched by level authoring.
    /// </summary>
    public sealed class LevelDefinition
    {
        public string sceneName;
        public string title;
        public string sector;
        public string summary;
        public string difficulty;
        public string introBanner;
        public string hudTag;
        public string[] mapRows;
        public Vector2 spawnPosition;
        public Vector2 keycardPosition;
        public Vector2 relayPosition;
        public Vector2 gatePosition;
        public Vector2 gateApproach;
        public Vector2[] zombieSpawns;
        public float[] zombieHearing;
        public Vector2Int[] crateCells;
        public FloorRegion[] floors;
        public PropDef[] props;
        public Vector2[] consoles;
        public LabelDef[] labels;
        public ZoneDef[] zones;
        public LightDef[] lights;
        public Color globalLight;
        public float globalIntensity;
        public Color cameraBackground;
    }
}
