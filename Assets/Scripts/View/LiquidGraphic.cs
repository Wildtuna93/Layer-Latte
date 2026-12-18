using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class LiquidGraphic : MaskableGraphic
    {
        public float BottomWidth = 1f;
        public float TopWidth = 1f;
        public float WaveAmp = 4f;
        public float WavePhase;
        public float Tilt;
        public int Mode;
        public float Intensity = 1f;
        public bool WavyTop = true;

        public void Touch()
        {
            SetVerticesDirty();
            if (material != null && material.HasProperty("_Phase"))
            {
                material.SetFloat("_Phase", WavePhase);
                material.SetFloat("_Mode", Mode);
                material.SetFloat("_Intensity", Intensity);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            int cols = 14;
            float left = rect.xMin;
            float right = rect.xMax;
            float bottom = rect.yMin;
            float top = rect.yMax;
            float mid = (left + right) * 0.5f;
            float half = (right - left) * 0.5f;

            UIVertex v = UIVertex.simpleVert;
            for (int x = 0; x <= cols; x++)
            {
                float u = x / (float)cols;
                float wave = WavyTop ? Mathf.Sin(u * Mathf.PI * 2f + WavePhase) * WaveAmp + (u - 0.5f) * Tilt : 0f;
                float yBottom = bottom;
                float yTop = top + wave;
                float w0 = half * BottomWidth;
                float w1 = half * TopWidth;
                float x0 = mid + Mathf.Lerp(-w0, w0, u);
                float x1 = mid + Mathf.Lerp(-w1, w1, u);
                Color edge = Color.Lerp(color, Color.Lerp(color, Color.white, 0.35f), 1f - Mathf.Abs(u - 0.5f) * 2f);
                v.color = edge;
                v.uv0 = new Vector2(u, 0f);
                v.position = new Vector3(x0, yBottom, 0f);
                vh.AddVert(v);
                v.uv0 = new Vector2(u, 1f);
                v.position = new Vector3(x1, yTop, 0f);
                vh.AddVert(v);
            }
            for (int x = 0; x < cols; x++)
            {
                int i = x * 2;
                vh.AddTriangle(i, i + 1, i + 3);
                vh.AddTriangle(i, i + 3, i + 2);
            }
        }
    }
}
