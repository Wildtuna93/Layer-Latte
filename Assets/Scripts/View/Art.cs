using System.Collections.Generic;
using UnityEngine;

namespace LayerLatte
{
    public static class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Rounded(int width, int height, int radius, Color color)
        {
            string key = width + "x" + height + "r" + radius + color;
            Sprite found;
            if (Cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float a = InsideRound(x + 0.5f, y + 0.5f, width, height, r);
                tex.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * a));
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite Circle(int diameter, Color color)
        {
            return Rounded(diameter, diameter, diameter, color);
        }

        public static Sprite Disc(int diameter)
        {
            string key = "disc" + diameter;
            Sprite found;
            if (Cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float radius = diameter * 0.5f;
            for (int y = 0; y < diameter; y++)
            for (int x = 0; x < diameter; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, diameter, diameter), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite Gradient(Color top, Color bottom)
        {
            string key = "g" + top + bottom;
            Sprite found;
            if (Cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            {
                Color c = Color.Lerp(bottom, top, y / 127f);
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite Dash()
        {
            Sprite found;
            if (Cache.TryGetValue("dash", out found)) return found;
            var tex = new Texture2D(32, 8, TextureFormat.RGBA32, false);
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 32; x++)
            {
                bool on = x < 16;
                tex.SetPixel(x, y, on ? Palette.Caramel : Color.clear);
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            var sprite = Sprite.Create(tex, new Rect(0, 0, 32, 8), new Vector2(0f, 0.5f), 100f);
            Cache["dash"] = sprite;
            return sprite;
        }

        static float InsideRound(float x, float y, float w, float h, float r)
        {
            float dx = 0f;
            float dy = 0f;
            if (x < r) dx = r - x;
            else if (x > w - r) dx = x - (w - r);
            if (y < r) dy = r - y;
            else if (y > h - r) dy = y - (h - r);
            if (dx == 0f && dy == 0f) return 1f;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(r - dist + 0.75f);
        }
    }
}
