using NUnit.Framework;
using UnityEngine;

namespace LayerLatte
{
    public class LiquidVolumeTests
    {
        static Vector2 Spin(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(a);
            float s = Mathf.Sin(a);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        static float Ratio(LiquidPoly poly, float fraction)
        {
            float y = LiquidVolume.SurfaceY(poly, fraction);
            float total = LiquidVolume.TotalArea(poly);
            return LiquidVolume.AreaBelow(poly, y) / total;
        }

        [Test]
        public void UprightRectangleKeepsHeight()
        {
            var poly = LiquidVolume.Quad(new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(100f, 200f), new Vector2(0f, 200f));
            Assert.AreEqual(50f, LiquidVolume.SurfaceY(poly, 0.25f), 0.5f);
            Assert.AreEqual(100f, LiquidVolume.SurfaceY(poly, 0.5f), 0.5f);
        }

        [Test]
        public void TiltKeepsVolume()
        {
            var poly = LiquidVolume.Quad(
                Spin(new Vector2(0f, 0f), 40f),
                Spin(new Vector2(80f, 0f), 40f),
                Spin(new Vector2(80f, 160f), 40f),
                Spin(new Vector2(0f, 160f), 40f));
            Assert.AreEqual(0.5f, Ratio(poly, 0.5f), 0.02f);
            Assert.AreEqual(0.2f, Ratio(poly, 0.2f), 0.02f);
            Assert.AreEqual(0.85f, Ratio(poly, 0.85f), 0.02f);
        }

        [Test]
        public void TrapezoidKeepsVolume()
        {
            var cup = LiquidVolume.Quad(new Vector2(20f, 0f), new Vector2(80f, 0f), new Vector2(110f, 200f), new Vector2(-10f, 200f));
            Assert.AreEqual(0.4f, Ratio(cup, 0.4f), 0.02f);
            var tilted = LiquidVolume.Quad(
                Spin(new Vector2(20f, 0f), 55f),
                Spin(new Vector2(80f, 0f), 55f),
                Spin(new Vector2(110f, 200f), 55f),
                Spin(new Vector2(-10f, 200f), 55f));
            Assert.AreEqual(0.4f, Ratio(tilted, 0.4f), 0.02f);
        }

        [Test]
        public void LayersStayOrdered()
        {
            var poly = LiquidVolume.Quad(
                Spin(new Vector2(0f, 0f), 70f),
                Spin(new Vector2(90f, 0f), 70f),
                Spin(new Vector2(90f, 180f), 70f),
                Spin(new Vector2(0f, 180f), 70f));
            float a = LiquidVolume.SurfaceY(poly, 0.2f);
            float b = LiquidVolume.SurfaceY(poly, 0.55f);
            float c = LiquidVolume.SurfaceY(poly, 0.9f);
            Assert.Less(a, b);
            Assert.Less(b, c);
            Assert.AreEqual(a, LiquidVolume.SurfaceY(poly, 0.2f), 0.001f);
        }
    }
}
