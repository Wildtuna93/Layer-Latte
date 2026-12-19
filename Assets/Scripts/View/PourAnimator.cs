using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class StreamRibbon : MaskableGraphic
    {
        public float Length = 40f;
        public float Cutoff;
        public float Sway;
        public float HalfTop = 15f;
        public float HalfBot = 6f;
        public Image fill;
        Material streamMat;

        void LateUpdate()
        {
            if (fill != null) fill.color = color;
        }

        public void UseShader(Shader shader)
        {
            if (shader == null) return;
            streamMat = new Material(shader);
            material = streamMat;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (streamMat != null) Destroy(streamMat);
        }

        public void Touch(float scroll)
        {
            if (streamMat != null) streamMat.SetFloat("_Scroll", scroll);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float h = rectTransform.rect.height;
            if (h < 2f) h = Length;
            float cut = Mathf.Clamp01(Cutoff);
            float yTop = h * 0.5f;
            float yBot = -yTop;
            float yVis = yTop;
            if (yVis <= yBot + 1f) return;
            float w0 = Mathf.Lerp(HalfTop, HalfBot, cut);
            float mid = (yVis + yBot) * 0.5f;
            Quad(vh, new Vector2(0f, yVis), new Vector2(Sway * (1f - cut), mid), w0, (w0 + HalfBot) * 0.5f, cut, 0.5f);
            Quad(vh, new Vector2(Sway * (1f - cut), mid), new Vector2(0f, yBot), (w0 + HalfBot) * 0.5f, HalfBot, 0.5f, 1f);
        }

        void Quad(VertexHelper vh, Vector2 a, Vector2 b, float wa, float wb, float u0, float u1)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.01f) return;
            Vector2 n = new Vector2(-dir.y, dir.x) / len;
            int start = vh.currentVertCount;
            Add(vh, a - n * wa, 0f, u0);
            Add(vh, a + n * wa, 1f, u0);
            Add(vh, b + n * wb, 1f, u1);
            Add(vh, b - n * wb, 0f, u1);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        void Add(VertexHelper vh, Vector2 p, float u, float v)
        {
            var vert = UIVertex.simpleVert;
            vert.color = color;
            vert.position = p;
            vert.uv0 = new Vector2(u, v);
            vh.AddVert(vert);
        }
    }

    public static class PourAnimator
    {
        static readonly List<GameObject> stray = new List<GameObject>();

        public static void ClearStrays()
        {
            for (int i = stray.Count - 1; i >= 0; i--)
                if (stray[i] != null) Object.Destroy(stray[i]);
            stray.Clear();
        }

        public static FillBand[] LerpBands(FillBand[] a, FillBand[] b, float u)
        {
            int na = a == null ? 0 : a.Length;
            int nb = b == null ? 0 : b.Length;
            int n = Mathf.Max(na, nb);
            if (n == 0) return VesselWidget.None;
            var list = new List<FillBand>(n);
            for (int i = 0; i < n; i++)
            {
                bool ha = i < na;
                bool hb = i < nb;
                float h0 = ha ? a[i].Height : 0f;
                float h1 = hb ? b[i].Height : 0f;
                float h = Mathf.Lerp(h0, h1, u);
                if (h < 0.0015f) continue;
                FillBand src = h1 >= h0 && hb ? b[i] : (ha ? a[i] : b[i]);
                src.Height = h;
                list.Add(src);
            }
            return list.ToArray();
        }

        public static IEnumerator Play(
            VesselWidget from,
            VesselWidget to,
            FillBand[] sourceBefore,
            FillBand[] sourceAfter,
            FillBand[] destBefore,
            FillBand[] destAfter,
            char code,
            bool reverse,
            RectTransform fxParent)
        {
            if (from == null || to == null || from.Root == null) yield break;
            float pace = reverse ? 0.55f : 1f;
            var rt = from.Root;
            Vector3 restScale = rt.localScale;
            Quaternion restRotation = rt.localRotation;
            Vector2 restPivot = rt.pivot;
            Vector2 home = from.Home;
            Transform parent = rt.parent;
            Vector3 homeLocal = rt.localPosition + (Vector3)(home - rt.anchoredPosition);
            Vector3 nextPivot = PivotOffset(rt, new Vector2(0.5f, 0.5f));
            Vector3 centerHome = parent.TransformPoint(homeLocal + nextPivot);
            from.HoldMotion();
            from.SetShadow(false);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localPosition += nextPivot;

            StreamRibbon ribbon = null;
            var drops = new List<Image>();
            var dropVel = new List<Vector3>();
            float dropLife = 0f;
            try
            {
                from.Wobble(0.45f);
                yield return MoveWorld(rt, rt.position + parent.TransformVector(new Vector3(0f, 52f, 0f)), 0.12f * pace, Tweens.OutQuad, from, to);

                bool pourRight = to.Root.position.x >= rt.position.x;
                if (!from.IsCup && (from.SpoutWorld().x > rt.position.x) != pourRight)
                    rt.localScale = new Vector3(-restScale.x, restScale.y, restScale.z);
                bool rightLip = from.IsCup && pourRight;
                float angle = pourRight ? -78f : 78f;
                Vector3 aim = to.MouthWorld();
                aim += to.Root.parent.TransformVector(new Vector3(pourRight ? -8f : 8f, 34f, 0f));
                Vector3 lipOffset = from.LipWorld(rightLip) - rt.position;
                Vector3 stand = aim + parent.TransformVector(new Vector3(pourRight ? -18f : 18f, 28f, 0f)) - lipOffset;
                yield return ArcWorld(rt, stand, parent, 0.25f * pace, from, to);

                from.Wobble(0.8f);
                Vector3 startLip = from.LipWorld(rightLip);
                float tilt = 0f;
                float tiltDur = 0.2f * pace;
                while (tilt < tiltDur)
                {
                    if (rt == null) yield break;
                    tilt += Dt();
                    float u = Tweens.OutQuad(Mathf.Clamp01(tilt / tiltDur));
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, angle, u));
                    Vector3 lip = from.LipWorld(rightLip);
                    rt.position += Vector3.Lerp(startLip, aim, u) - lip;
                    from.Push();
                    to.Push();
                    yield return null;
                }

                var look = Palette.Look(code);
                ribbon = MakeStream(fxParent, look.Base, code == 'F');
                to.Wobble(0.9f);
                from.Wobble(0.35f);
                float transfer = 0.3f * pace;
                float flow = 0f;
                float gurgle = 0f;
                float scroll = reverse ? -1f : 1f;
                while (flow < transfer)
                {
                    if (rt == null) yield break;
                    float step = Dt();
                    flow += step;
                    float u = Mathf.Clamp01(flow / transfer);
                    from.SetBands(LerpBands(sourceBefore, sourceAfter, u));
                    to.SetBands(LerpBands(destBefore, destAfter, u));
                    gurgle -= step;
                    if (gurgle <= 0f)
                    {
                        if (AudioManager.I != null) AudioManager.I.Pour(code, Random.Range(0.92f, 1.08f));
                        gurgle = 0.14f;
                    }
                    FollowStream(ribbon, from, to, rightLip, scroll);
                    var tint = ribbon.color;
                    tint.a = Mathf.Clamp01(flow / (0.05f * pace));
                    ribbon.color = tint;
                    yield return null;
                }
                from.SetBands(sourceAfter ?? VesselWidget.None);
                to.SetBands(destAfter ?? VesselWidget.None);
                if (AudioManager.I != null) AudioManager.I.Play(Synth.Plop, 0.85f);
                Haptics.Pulse(12);
                SpawnSplash(fxParent, to.SurfaceWorld, look.Base, code == 'F', drops, dropVel);

                float back = 0f;
                float backDur = 0.25f * pace;
                Vector3 startPos = rt.position;
                Quaternion startRotation = rt.localRotation;
                Vector3 arcUp = parent.TransformVector(new Vector3(0f, 70f, 0f));
                while (back < backDur)
                {
                    if (rt == null) yield break;
                    float step = Dt();
                    back += step;
                    dropLife += step;
                    float u = Tweens.InOutSine(Mathf.Clamp01(back / backDur));
                    rt.position = Bezier(startPos, centerHome, arcUp, u);
                    rt.localRotation = Quaternion.Slerp(startRotation, restRotation, u);
                    if (ribbon != null)
                    {
                        ribbon.Cutoff = Mathf.Clamp01(back / (0.08f * pace));
                        FollowStream(ribbon, from, to, rightLip, scroll);
                        if (ribbon.Cutoff >= 1f) ribbon.enabled = false;
                    }
                    StepDrops(drops, dropVel, fxParent, dropLife, 0.25f);
                    from.Push();
                    to.Push();
                    yield return null;
                }
            }
            finally
            {
                if (ribbon != null) Release(ribbon.gameObject);
                for (int i = 0; i < drops.Count; i++)
                    if (drops[i] != null) Release(drops[i].gameObject);
                if (rt != null)
                {
                    rt.localRotation = restRotation;
                    rt.localScale = restScale;
                    rt.pivot = restPivot;
                    rt.localPosition = homeLocal;
                    from.Push();
                }
                if (from != null) from.SetShadow(true);
            }

            if (rt == null) yield break;
            from.Wobble(0.55f);
            float settle = 0f;
            float settleDur = 0.15f * pace;
            while (settle < settleDur)
            {
                if (rt == null) yield break;
                settle += Dt();
                float u = Mathf.Clamp01(settle / settleDur);
                float s = u < 0.34f ? Mathf.Lerp(1f, 1.05f, u / 0.34f)
                    : u < 0.67f ? Mathf.Lerp(1.05f, 0.97f, (u - 0.34f) / 0.33f)
                    : Mathf.Lerp(0.97f, 1f, (u - 0.67f) / 0.33f);
                rt.localScale = new Vector3(restScale.x * s, restScale.y * s, restScale.z);
                from.Push();
                yield return null;
            }
            if (rt != null)
            {
                rt.localScale = restScale;
                from.Push();
            }
        }

        public static IEnumerator Refuse(VesselWidget jug)
        {
            if (jug == null || jug.Root == null) yield break;
            jug.HoldMotion();
            var rt = jug.Root;
            Vector2 home = jug.Home;
            Vector2 origin = rt.anchoredPosition;
            Vector2 raised = origin.y > home.y + 10f ? origin : home + new Vector2(0f, 28f);
            yield return MoveAnchor(rt, raised, 0.08f, Tweens.OutQuad);
            float t = 0f;
            while (t < 0.25f)
            {
                if (rt == null) yield break;
                t += Dt();
                float x = Mathf.Sin(t / 0.25f * Mathf.PI * 6f) * 12f;
                rt.anchoredPosition = raised + new Vector2(x, 0f);
                yield return null;
            }
            yield return MoveAnchor(rt, home, 0.1f, Tweens.OutQuad);
        }

        public static IEnumerator Celebrate(VesselWidget cup, RectTransform fxParent)
        {
            if (cup == null || cup.Root == null) yield break;
            var rt = cup.Root;
            Vector2 home = rt.anchoredPosition;
            var sparks = new List<Image>();
            var vel = new List<Vector3>();
            SpawnSparks(fxParent, cup.Point01(new Vector2(0.5f, 1.02f)), sparks, vel);
            float t = 0f;
            while (t < 0.4f)
            {
                if (rt == null) break;
                float step = Dt();
                t += step;
                float hop = t < 0.22f ? Mathf.Sin(t / 0.22f * Mathf.PI) * 20f : 0f;
                float s = t < 0.1f ? Mathf.Lerp(1f, 1.06f, t / 0.1f)
                    : t < 0.22f ? Mathf.Lerp(1.06f, 1f, (t - 0.1f) / 0.12f)
                    : 1f;
                rt.anchoredPosition = home + new Vector2(0f, hop);
                rt.localScale = new Vector3(s, s, 1f);
                StepDrops(sparks, vel, fxParent, t, 0.4f);
                cup.Push();
                yield return null;
            }
            if (rt != null)
            {
                rt.anchoredPosition = home;
                rt.localScale = Vector3.one;
            }
            for (int i = 0; i < sparks.Count; i++)
                if (sparks[i] != null) Release(sparks[i].gameObject);
        }

        static IEnumerator MoveWorld(RectTransform rt, Vector3 to, float duration, System.Func<float, float> ease, VesselWidget a, VesselWidget b)
        {
            Vector3 from = rt.position;
            float t = 0f;
            while (t < duration)
            {
                if (rt == null) yield break;
                t += Dt();
                rt.position = Vector3.LerpUnclamped(from, to, ease(Mathf.Clamp01(t / duration)));
                if (a != null) a.Push();
                if (b != null) b.Push();
                yield return null;
            }
            if (rt != null) rt.position = to;
        }

        static IEnumerator ArcWorld(RectTransform rt, Vector3 to, Transform parent, float duration, VesselWidget a, VesselWidget b)
        {
            Vector3 from = rt.position;
            Vector3 up = parent.TransformVector(new Vector3(0f, 64f, 0f));
            float t = 0f;
            while (t < duration)
            {
                if (rt == null) yield break;
                t += Dt();
                rt.position = Bezier(from, to, up, Tweens.InOutSine(Mathf.Clamp01(t / duration)));
                if (a != null) a.Push();
                if (b != null) b.Push();
                yield return null;
            }
            if (rt != null) rt.position = to;
        }

        static IEnumerator MoveAnchor(RectTransform rt, Vector2 to, float duration, System.Func<float, float> ease)
        {
            Vector2 from = rt.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                if (rt == null) yield break;
                t += Dt();
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, ease(Mathf.Clamp01(t / duration)));
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = to;
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 up, float u)
        {
            Vector3 c = (a + b) * 0.5f + up;
            float k = 1f - u;
            return k * k * a + 2f * k * u * c + u * u * b;
        }

        static void FollowStream(StreamRibbon ribbon, VesselWidget from, VesselWidget to, bool rightLip, float scroll)
        {
            if (ribbon == null) return;
            Vector3 lip = from.LipWorld(rightLip);
            Vector3 surf = to.SurfaceWorld;
            Vector3 top = Vector3.Lerp(lip, surf, Mathf.Clamp01(ribbon.Cutoff));
            Vector3 delta = top - surf;
            var rt = ribbon.rectTransform;
            float scale = rt.lossyScale.y;
            if (scale < 0.0001f) scale = 1f;
            float length = delta.magnitude / scale;
            ribbon.Length = length;
            ribbon.Sway = Mathf.Sin(Time.unscaledTime * 14f) * 5f;
            rt.position = (lip + surf) * 0.5f;
            if (delta.sqrMagnitude > 0.01f)
                rt.rotation = Quaternion.FromToRotation(Vector3.up, delta);
            rt.sizeDelta = new Vector2(ribbon.HalfTop * 2f + 6f, Mathf.Max(4f, length));
            Vector3 side = Vector3.Cross(delta.sqrMagnitude > 0.01f ? delta.normalized : Vector3.up, Vector3.forward);
            rt.position += side * (ribbon.Sway * scale);
            ribbon.Touch(Time.unscaledTime * 7f * scroll);
        }

        static StreamRibbon MakeStream(RectTransform parent, Color color, bool foam)
        {
            var go = new GameObject("Stream", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var ribbon = go.AddComponent<StreamRibbon>();
            ribbon.raycastTarget = false;
            ribbon.maskable = false;
            ribbon.color = new Color(color.r, color.g, color.b, 0f);
            ribbon.HalfTop = foam ? 22f : 15f;
            ribbon.HalfBot = foam ? 9f : 6f;
            var rt = ribbon.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(36f, 80f);
            rt.SetAsLastSibling();
            var shader = Shader.Find("LayerLatte/Stream");
            if (shader == null) shader = Resources.Load<Shader>("Stream");
            ribbon.UseShader(shader);
            var fill = Ui.Image(go.transform, "Fill", Taper());
            fill.type = Image.Type.Simple;
            fill.raycastTarget = false;
            fill.maskable = false;
            fill.color = ribbon.color;
            if (shader != null)
            {
                fill.material = ribbon.material;
            }
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            ribbon.fill = fill;
            stray.Add(go);
            return ribbon;
        }

        static Sprite taper;

        static Sprite Taper()
        {
            if (taper != null) return taper;
            const int w = 32;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);
                float half = Mathf.Lerp(0.18f, 0.46f, t);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / w - 0.5f);
                    float edge = Mathf.Clamp01((half - u) / 0.08f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
                }
            }
            tex.Apply();
            taper = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return taper;
        }

        static void SpawnSplash(RectTransform parent, Vector3 at, Color color, bool foam, List<Image> drops, List<Vector3> vel)
        {
            int count = foam ? 8 : 5;
            for (int i = 0; i < count; i++)
            {
                bool bubble = foam && i >= 5;
                var image = Ui.Image(parent, bubble ? "Bubble" : "Splash", Art.Disc(bubble ? 14 : 12));
                image.type = Image.Type.Simple;
                image.raycastTarget = false;
                image.color = bubble ? new Color(1f, 1f, 1f, 0.9f) : color;
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.position = at;
                float s = bubble ? Random.Range(8f, 14f) : Random.Range(8f, 12f);
                rt.sizeDelta = new Vector2(s, s);
                float ang = (-50f + i * 22f) * Mathf.Deg2Rad;
                float speed = bubble ? Random.Range(40f, 90f) : Random.Range(90f, 160f);
                Vector3 v = parent.TransformVector(new Vector3(Mathf.Cos(ang) * speed, Mathf.Sin(ang) * speed + (bubble ? 40f : 0f), 0f));
                drops.Add(image);
                vel.Add(v);
                stray.Add(image.gameObject);
            }
        }

        static void SpawnSparks(RectTransform parent, Vector3 at, List<Image> drops, List<Vector3> vel)
        {
            for (int i = 0; i < 8; i++)
            {
                var image = Ui.Image(parent, "Spark", Art.Disc(10));
                image.type = Image.Type.Simple;
                image.raycastTarget = false;
                image.color = i % 2 == 0 ? Palette.Caramel : Color.white;
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.position = at;
                rt.sizeDelta = new Vector2(8f, 8f);
                float ang = (20f + i * 20f) * Mathf.Deg2Rad;
                float speed = Random.Range(80f, 150f);
                drops.Add(image);
                vel.Add(parent.TransformVector(new Vector3(Mathf.Cos(ang) * speed, Mathf.Sin(ang) * speed, 0f)));
                stray.Add(image.gameObject);
            }
        }

        static void StepDrops(List<Image> drops, List<Vector3> vel, RectTransform parent, float life, float duration)
        {
            Vector3 gravity = parent.TransformVector(new Vector3(0f, -980f, 0f));
            float step = Dt();
            for (int i = 0; i < drops.Count; i++)
            {
                if (drops[i] == null) continue;
                vel[i] += gravity * step;
                drops[i].rectTransform.position += vel[i] * step;
                var c = drops[i].color;
                c.a = 1f - Mathf.Clamp01(life / duration);
                drops[i].color = c;
            }
        }

        static Vector3 PivotOffset(RectTransform rt, Vector2 pivot)
        {
            Vector2 size = rt.rect.size;
            if (size.x < 1f || size.y < 1f) size = rt.sizeDelta;
            Vector2 offset = Vector2.Scale(pivot - rt.pivot, size);
            return rt.localRotation * Vector3.Scale(rt.localScale, offset);
        }

        static void Release(GameObject go)
        {
            stray.Remove(go);
            if (go != null) Object.Destroy(go);
        }

        static float Dt()
        {
            float d = Time.unscaledDeltaTime;
            if (d < 0.0001f || d > 0.05f) d = 0.016f;
            return d;
        }
    }
}
