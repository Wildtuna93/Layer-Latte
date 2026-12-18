using System.Collections.Generic;
using UnityEngine;

namespace LayerLatte
{
    public static class LiquidPaint
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Fill(char code, bool revealed, bool top)
        {
            string key = "f" + code + (revealed ? "1" : "0") + (top ? "t" : "b");
            Sprite found;
            if (Cache.TryGetValue(key, out found)) return found;
            var look = Palette.Look(code);
            const int w = 96;
            const int h = 140;
            var px = new Color[w * h];
            Color body = revealed ? look.Base : Palette.Velvet;
            Color edge = revealed ? look.Edge : Palette.Velvet;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float side = Mathf.Abs(u - 0.5f) * 2f;
                Color c = Color.Lerp(body, edge, side * side * 0.85f);
                if (x < 10) c = Color.Lerp(c, Color.white, 0.22f * (1f - x / 10f));
                px[y * w + x] = c;
            }
            if (revealed) Decorate(px, w, h, code, top);
            if (top) SoftTop(px, w, h, code);
            else Seam(px, w, h, edge);
            var sprite = Bake(px, w, h);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite Icon(char code)
        {
            string key = "i" + code;
            Sprite found;
            if (Cache.TryGetValue(key, out found)) return found;
            const int n = 48;
            var px = new Color[n * n];
            Clear(px);
            var look = Palette.Look(code);
            switch (code)
            {
                case 'E':
                    Disc(px, n, 24f, 26f, 10f, look.Base);
                    Disc(px, n, 24f, 22f, 6f, look.Accent);
                    break;
                case 'M':
                    Disc(px, n, 24f, 30f, 12f, look.Base);
                    for (int y = 8; y < 22; y++)
                    {
                        float t = (y - 8) / 14f;
                        float half = Mathf.Lerp(1.5f, 8f, t);
                        for (int x = (int)(24 - half); x <= 24 + half; x++)
                            Plot(px, n, x, y, Color.Lerp(Color.white, look.Base, t));
                    }
                    break;
                case 'F':
                    Disc(px, n, 16f, 26f, 9f, Color.white);
                    Disc(px, n, 28f, 24f, 11f, look.Edge);
                    Disc(px, n, 22f, 18f, 8f, Color.white);
                    break;
                case 'S':
                    Box(px, n, 12, 14, 24, 20, look.Base);
                    break;
                case 'K':
                    Disc(px, n, 24f, 24f, 14f, look.Base);
                    Disc(px, n, 24f, 24f, 6f, look.Edge);
                    break;
                case 'G':
                    Disc(px, n, 24f, 22f, 12f, look.Base);
                    Disc(px, n, 24f, 30f, 5f, look.Edge);
                    break;
                default:
                    Disc(px, n, 24f, 22f, 12f, look.Base);
                    Disc(px, n, 24f, 34f, 4f, look.Edge);
                    break;
            }
            var sprite = Bake(px, n, n);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite Steps()
        {
            Sprite found;
            if (Cache.TryGetValue("steps", out found)) return found;
            const int n = 64;
            var px = new Color[n * n];
            Clear(px);
            Foot(px, n, 18f, 34f, -0.5f);
            Foot(px, n, 40f, 18f, 0.4f);
            var sprite = Bake(px, n, n);
            Cache["steps"] = sprite;
            return sprite;
        }

        static void Foot(Color[] px, int n, float cx, float cy, float tilt)
        {
            Color ink = Color.white;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float rx = dx * Mathf.Cos(tilt) - dy * Mathf.Sin(tilt);
                float ry = dx * Mathf.Sin(tilt) + dy * Mathf.Cos(tilt);
                float sole = (rx * rx) / (7f * 7f) + (ry * ry) / (12f * 12f);
                if (sole <= 1f) Plot(px, n, x, y, ink);
                if (ry > 8f && ry < 16f && Mathf.Abs(rx) < 8f)
                {
                    float toe = (rx - Mathf.Sign(rx) * 3.5f);
                    if (toe * toe + (ry - 13f) * (ry - 13f) < 4.5f) Plot(px, n, x, y, ink);
                }
            }
        }

        public static Sprite MaskShape(bool cup)
        {
            string key = cup ? "maskC" : "maskJ";
            Sprite found;
            if (Cache.TryGetValue(key, out found)) return found;
            const int w = 128;
            int h = cup ? 160 : 220;
            var px = new Color[w * h];
            Clear(px);
            float topW = cup ? 0.62f : 0.40f;
            float botW = cup ? 0.42f : 0.40f;
            int y0 = cup ? 16 : 18;
            int y1 = h - (cup ? 26 : 28);
            for (int y = y0; y <= y1; y++)
            {
                float u = (y - y0) / (float)(y1 - y0);
                float half = Mathf.Lerp(botW, topW, u) * w * 0.5f;
                int cx = w / 2;
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Abs(x - cx);
                    float a = Mathf.Clamp01(half - d + 0.8f);
                    if (y < y0 + 6) a *= (y - y0 + 1) / 6f;
                    if (a > 0f) px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            var sprite = Bake(px, w, h);
            Cache[key] = sprite;
            return sprite;
        }

        static void Decorate(Color[] px, int w, int h, char code, bool top)
        {
            var look = Palette.Look(code);
            if (code == 'E')
            {
                int band = h - 8;
                for (int y = band; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = Mathf.Clamp01((y - band + 1) / 5f);
                    Blend(px, w, x, y, look.Accent, a);
                }
            }
            else if (code == 'M')
            {
                // Solid cream. A single soft sheen, no bubbles and no blue wave.
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float band = Mathf.Abs(x - w * 0.28f);
                    if (band < 7f) Blend(px, w, x, y, Color.white, (1f - band / 7f) * 0.12f);
                }
            }
            else if (code == 'F')
            {
                var rng = new System.Random(17);
                int bubbles = top ? 34 : 14;
                for (int i = 0; i < bubbles; i++)
                {
                    float cx = 6f + (float)rng.NextDouble() * (w - 12f);
                    float cy = 6f + (float)rng.NextDouble() * (h - 16f);
                    if (top && cy < h * 0.45f && i % 2 == 0) cy = h * 0.55f + (float)rng.NextDouble() * h * 0.35f;
                    float r = 3.5f + (float)rng.NextDouble() * (top ? 11f : 5f);
                    Disc(px, w, cx, cy, r, new Color(1f, 1f, 1f, 0.92f));
                    Disc(px, w, cx - r * 0.28f, cy + r * 0.28f, r * 0.32f, new Color(1f, 1f, 1f, 0.75f));
                }
            }
            else if (code == 'S')
            {
                var rng = new System.Random(23);
                for (int i = 0; i < 5; i++)
                    Box(px, w, 10 + rng.Next(w - 28), 12 + rng.Next(h - 30), 8, 7, look.Accent);
            }
            else if (code == 'K')
            {
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float swirl = Mathf.Repeat(x * 0.09f + y * 0.05f, 1f);
                    if (swirl > 0.42f && swirl < 0.55f)
                        Blend(px, w, x, y, look.Edge, 0.55f);
                }
            }
            else if (code == 'G')
            {
                var rng = new System.Random(31);
                for (int i = 0; i < 16; i++)
                    Disc(px, w, rng.Next(w), rng.Next(h), 1.6f, look.Accent);
            }
            else
            {
                Disc(px, w, w * 0.32f, h * 0.35f, 7f, look.Accent);
                Disc(px, w, w * 0.62f, h * 0.58f, 6f, new Color(look.Accent.r, look.Accent.g, look.Accent.b, 0.8f));
                if (top) Disc(px, w, w * 0.48f, h * 0.78f, 5f, look.Edge);
            }
        }

        static void SoftTop(Color[] px, int w, int h, char code)
        {
            for (int x = 0; x < w; x++)
            {
                float bump = code == 'F'
                    ? 8f + Mathf.Sin(x * 0.55f) * 5f + Mathf.Sin(x * 0.19f + 1.2f) * 3.5f
                    : 1.2f + Mathf.Sin(x * 0.22f) * 1f;
                int rows = code == 'F' ? 16 : 8;
                for (int i = 0; i < rows; i++)
                {
                    int y = h - 1 - i;
                    if (y < 0) continue;
                    float a = px[y * w + x].a;
                    if (i < bump) a *= Mathf.Clamp01(bump - i);
                    else a *= 0.15f;
                    var c = px[y * w + x];
                    c.a = a;
                    px[y * w + x] = c;
                }
            }
        }

        static void Seam(Color[] px, int w, int h, Color edge)
        {
            for (int y = h - 3; y < h; y++)
            for (int x = 0; x < w; x++)
                Blend(px, w, x, y, Color.Lerp(edge, Color.white, 0.35f), 0.45f);
        }

        static void Clear(Color[] px)
        {
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
        }

        static void Plot(Color[] px, int w, int x, int y, Color c)
        {
            int h = px.Length / w;
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[y * w + x] = c;
        }

        static void Blend(Color[] px, int w, int x, int y, Color c, float a)
        {
            int h = px.Length / w;
            if (x < 0 || y < 0 || x >= w || y >= h || a <= 0f) return;
            int i = y * w + x;
            px[i] = Color.Lerp(px[i], c, Mathf.Clamp01(a));
            px[i].a = Mathf.Max(px[i].a, c.a * a);
        }

        static void Disc(Color[] px, int w, float cx, float cy, float r, Color c)
        {
            int h = px.Length / w;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1f));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + r + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1f));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + r + 1f));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float a = Mathf.Clamp01(r - d + 0.6f) * c.a;
                if (a <= 0f) continue;
                int i = y * w + x;
                Color under = px[i];
                Color over = c;
                over.a = 1f;
                px[i] = Color.Lerp(under, over, a);
                px[i].a = Mathf.Max(under.a, a);
            }
        }

        static void Box(Color[] px, int w, int x, int y, int bw, int bh, Color c)
        {
            for (int iy = 0; iy < bh; iy++)
            for (int ix = 0; ix < bw; ix++)
            {
                bool rim = ix == 0 || iy == 0 || ix == bw - 1 || iy == bh - 1;
                if (rim) continue;
                Blend(px, w, x + ix, y + iy, c, 0.9f);
            }
        }

        static Sprite Bake(Color[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
