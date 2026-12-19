using UnityEngine;

namespace LayerLatte
{
    public struct LiquidPoly
    {
        public Vector2 A, B, C, D, E, F, G, H;
        Vector2 ninth; // Clipping an eight-point profile can add one intersection vertex.
        public int Count;

        public Vector2 Get(int i)
        {
            switch (i)
            {
                case 0: return A;
                case 1: return B;
                case 2: return C;
                case 3: return D;
                case 4: return E;
                case 5: return F;
                case 6: return G;
                case 7: return H;
                default: return ninth;
            }
        }

        public void Set(int i, Vector2 v)
        {
            switch (i)
            {
                case 0: A = v; break;
                case 1: B = v; break;
                case 2: C = v; break;
                case 3: D = v; break;
                case 4: E = v; break;
                case 5: F = v; break;
                case 6: G = v; break;
                case 7: H = v; break;
                case 8: ninth = v; break;
            }
        }

        public void Clear() { Count = 0; }

        public void Add(Vector2 v)
        {
            if (Count >= 9) return;
            Set(Count, v);
            Count++;
        }
    }

    public static class LiquidVolume
    {
        public static LiquidPoly Quad(Vector2 bl, Vector2 br, Vector2 tr, Vector2 tl)
        {
            var poly = new LiquidPoly();
            poly.Add(bl);
            poly.Add(br);
            poly.Add(tr);
            poly.Add(tl);
            return poly;
        }

        public static float TotalArea(LiquidPoly poly)
        {
            return Area(ref poly);
        }

        public static float AreaBelow(LiquidPoly poly, float y)
        {
            LiquidPoly clipped = default;
            ClipBelow(ref poly, y, ref clipped);
            return Area(ref clipped);
        }

        public static float SurfaceY(LiquidPoly poly, float fraction)
        {
            if (poly.Count < 3) return 0f;
            float minY = poly.Get(0).y;
            float maxY = minY;
            for (int i = 1; i < poly.Count; i++)
            {
                float y = poly.Get(i).y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            float total = Area(ref poly);
            if (total < 0.0000001f) return minY;
            fraction = Mathf.Clamp01(fraction);
            float span = Mathf.Max(0.0001f, maxY - minY);
            if (fraction <= 0.0001f) return minY - span * 0.05f;
            if (fraction >= 0.9999f) return maxY + span * 0.05f;
            float target = total * fraction;
            float lo = minY;
            float hi = maxY;
            for (int i = 0; i < 14; i++)
            {
                float mid = (lo + hi) * 0.5f;
                LiquidPoly clipped = default;
                ClipBelow(ref poly, mid, ref clipped);
                if (Area(ref clipped) < target) lo = mid;
                else hi = mid;
            }
            return (lo + hi) * 0.5f;
        }

        public static bool SpanAt(LiquidPoly poly, float y, out float left, out float right)
        {
            left = right = 0f;
            bool any = false;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly.Get(i);
                Vector2 b = poly.Get((i + 1) % n);
                bool cross = (a.y <= y && b.y >= y) || (b.y <= y && a.y >= y);
                if (!cross) continue;
                float x = Cross(a, b, y).x;
                if (!any) { left = right = x; any = true; }
                else
                {
                    if (x < left) left = x;
                    if (x > right) right = x;
                }
            }
            return any;
        }

        static float Area(ref LiquidPoly poly)
        {
            float sum = 0f;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly.Get(i);
                Vector2 b = poly.Get((i + 1) % n);
                sum += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(sum) * 0.5f;
        }

        static void ClipBelow(ref LiquidPoly src, float y, ref LiquidPoly dst)
        {
            dst.Clear();
            int n = src.Count;
            if (n < 3) return;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = src.Get(i);
                Vector2 b = src.Get((i + 1) % n);
                bool ina = a.y <= y;
                bool inb = b.y <= y;
                if (ina && inb) dst.Add(b);
                else if (ina) dst.Add(Cross(a, b, y));
                else if (inb)
                {
                    dst.Add(Cross(a, b, y));
                    dst.Add(b);
                }
            }
        }

        static Vector2 Cross(Vector2 a, Vector2 b, float y)
        {
            float dy = b.y - a.y;
            float t = Mathf.Abs(dy) < 0.0000001f ? 0f : (y - a.y) / dy;
            return new Vector2(a.x + (b.x - a.x) * t, y);
        }
    }
}
