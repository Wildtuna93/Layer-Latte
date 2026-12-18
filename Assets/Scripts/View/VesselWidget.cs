using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LayerLatte
{
    public struct FillBand
    {
        public Color Color;
        public float Height;
        public char Code;
        public bool Hidden;
    }

    public class VesselWidget : MonoBehaviour
    {
        public static readonly FillBand[] None = new FillBand[0];

        public int Index;
        public bool IsCup;
        public RectTransform Root;
        public Vector2 Home;
        public System.Action<VesselWidget> OnTap;
        public Vector3 SurfaceWorld;
        public float VolumeError { get; private set; }

        [SerializeField] RectTransform liquid;
        [SerializeField] Image[] layers;
        [SerializeField] Image[] ghosts;
        [SerializeField] TMP_Text[] marks;
        [SerializeField] Image glass;
        [SerializeField] Image backGlass;
        [SerializeField] Image band;
        [SerializeField] Image glow;
        [SerializeField] Image dot;
        [SerializeField] Image shadow;
        [SerializeField] Image[] steam;
        [SerializeField] TMP_Text badge;
        Material liquidMat;
        bool useShader;
        FillBand[] bands = None;
        int motion = 1;
        float phase;
        float wobble;
        char topCode;
        bool hasTop;

        static readonly int[] SurfId = {
            Shader.PropertyToID("_S0"), Shader.PropertyToID("_S1"), Shader.PropertyToID("_S2"),
            Shader.PropertyToID("_S3"), Shader.PropertyToID("_S4")
        };
        static readonly int[] ColId = {
            Shader.PropertyToID("_C0"), Shader.PropertyToID("_C1"), Shader.PropertyToID("_C2"),
            Shader.PropertyToID("_C3"), Shader.PropertyToID("_C4")
        };
        static readonly int[] BubbleId = {
            Shader.PropertyToID("_B0"), Shader.PropertyToID("_B1"), Shader.PropertyToID("_B2"), Shader.PropertyToID("_B3")
        };
        static readonly int CountId = Shader.PropertyToID("_Count");
        static readonly int TopId = Shader.PropertyToID("_Top");
        static readonly int FoamId = Shader.PropertyToID("_Foam");
        static readonly int ModeId = Shader.PropertyToID("_Mode");
        static readonly int WobbleId = Shader.PropertyToID("_Wobble");
        static readonly int FreqId = Shader.PropertyToID("_Freq");
        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int MeniscusId = Shader.PropertyToID("_Meniscus");
        static readonly int SeamId = Shader.PropertyToID("_Seam");
        static readonly int FluffId = Shader.PropertyToID("_Fluff");
        static readonly int EdgeId = Shader.PropertyToID("_Edge");
        static readonly int AccentId = Shader.PropertyToID("_Accent");
        static readonly int MaskId = Shader.PropertyToID("_MaskTex");

        static readonly Vector2 CupBL = new Vector2(0.244f, 0.121f);
        static readonly Vector2 CupBR = new Vector2(0.556f, 0.121f);
        static readonly Vector2 CupTR = new Vector2(0.639f, 0.871f);
        static readonly Vector2 CupTL = new Vector2(0.161f, 0.871f);
        static readonly Vector2 JugBL = new Vector2(0.261f, 0.121f);
        static readonly Vector2 JugBR = new Vector2(0.739f, 0.121f);
        static readonly Vector2 JugTR = new Vector2(0.761f, 0.871f);
        static readonly Vector2 JugTL = new Vector2(0.239f, 0.871f);

        public int Motion { get { return motion; } }

        public void HoldMotion() { motion++; }

        public static VesselWidget Create(Transform parent, bool cup, Vector2 size)
        {
            var go = new GameObject(cup ? "Cup" : "Jug", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var widget = go.AddComponent<VesselWidget>();
            widget.IsCup = cup;
            widget.Root = go.GetComponent<RectTransform>();
            widget.Root.sizeDelta = size;
            widget.Build(size);
            return widget;
        }

        void Awake()
        {
            Prepare();
        }

        public void Prepare()
        {
            if (band == null || liquidMat != null) return;
            var source = band.material;
            if (source == null || source.shader == null || source.shader.name != "LayerLatte/LiquidUI") return;
            liquidMat = new Material(source);
            band.material = liquidMat;
            useShader = true;
        }

#if UNITY_EDITOR
        public void Cache()
        {
            Root = (RectTransform)transform;
            shadow = ImageNamed("Shadow");
            glow = ImageNamed("Glow");
            backGlass = ImageNamed("Back");
            glass = ImageNamed("Glass");
            dot = ImageNamed("Dot");
            var mask = transform.Find("Mask");
            if (mask != null)
            {
                var liquidTransform = mask.Find("Liquid");
                if (liquidTransform != null) liquid = (RectTransform)liquidTransform;
            }
            var layerList = new System.Collections.Generic.List<Image>();
            var ghostList = new System.Collections.Generic.List<Image>();
            var markList = new System.Collections.Generic.List<TMP_Text>();
            if (liquid != null)
            {
                for (int i = 0; i < liquid.childCount; i++)
                {
                    var child = liquid.GetChild(i);
                    if (child.name == "Ghost") ghostList.Add(child.GetComponent<Image>());
                    if (child.name != "Layer") continue;
                    layerList.Add(child.GetComponent<Image>());
                    markList.Add(child.GetComponentInChildren<TMP_Text>(true));
                }
            }
            layers = layerList.ToArray();
            ghosts = ghostList.ToArray();
            marks = markList.ToArray();
            band = ImageNamed("Liquid");
            var steamList = new System.Collections.Generic.List<Image>();
            TMP_Text directText = null;
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == "Steam") steamList.Add(child.GetComponent<Image>());
                if (child.name == "Text" && directText == null) directText = child.GetComponent<TMP_Text>();
            }
            steam = steamList.ToArray();
            badge = directText;
        }

        Image ImageNamed(string name)
        {
            var child = transform.Find(name);
            return child != null ? child.GetComponent<Image>() : null;
        }
#endif

        void OnDestroy()
        {
            if (liquidMat == null) return;
            if (Application.isPlaying) Destroy(liquidMat);
            else DestroyImmediate(liquidMat);
        }

        void Build(Vector2 size)
        {
            shadow = Ui.Image(Root, "Shadow", Art.Rounded(96, 28, 14, new Color(0.18f, 0.08f, 0.03f, 0.32f)));
            var srt = shadow.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(size.x * 0.78f, 22f);
            srt.anchoredPosition = new Vector2(8f, 0f);

            glow = Ui.Image(Root, "Glow", Art.Rounded(32, 32, 16, new Color(1f, 0.95f, 0.8f, 0.0f)));
            Stretch(glow.rectTransform, -16f);
            glow.enabled = false;

            var maskSprite = VesselArt(IsCup, false);
            backGlass = Ui.Image(Root, "Back", maskSprite);
            backGlass.type = Image.Type.Simple;
            backGlass.color = new Color(1f, 0.98f, 0.95f, 0.2f);
            backGlass.raycastTarget = false;
            Stretch(backGlass.rectTransform, 0f);

            var maskImage = Ui.Image(Root, "Mask", maskSprite);
            maskImage.type = Image.Type.Simple;
            maskImage.color = Color.white;
            maskImage.raycastTarget = false;
            Stretch(maskImage.rectTransform, 0f);
            var mask = maskImage.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            liquid = Ui.Rect(maskImage.transform, "Liquid");
            Stretch(liquid, 0f);

            layers = new Image[5];
            ghosts = new Image[5];
            marks = new TMP_Text[5];
            for (int i = 0; i < 5; i++)
            {
                var ghost = Ui.Image(liquid, "Ghost", Art.Rounded(8, 8, 3, Color.white));
                ghost.color = new Color(1f, 1f, 1f, 0.15f);
                ghost.gameObject.SetActive(false);
                ghosts[i] = ghost;

                var fill = Ui.Image(liquid, "Layer", LiquidPaint.Fill('M', true, false));
                fill.raycastTarget = false;
                fill.type = Image.Type.Simple;
                fill.color = Color.white;
                layers[i] = fill;
                marks[i] = Ui.Text(fill.transform, "?", 42, Color.white, Fonts.Title, TextAlignmentOptions.Center);
                Stretch(marks[i].rectTransform, 0f);
                marks[i].gameObject.SetActive(false);
            }

            var shader = Shader.Find("LayerLatte/LiquidUI");
            if (shader != null && maskSprite != null && maskSprite.texture != null)
            {
                useShader = true;
                liquidMat = new Material(shader);
                liquidMat.SetTexture(MaskId, maskSprite.texture);
                band = Ui.Image(Root, "Liquid", Art.Rounded(8, 8, 0, Color.white));
                band.type = Image.Type.Simple;
                band.color = Color.white;
                band.raycastTarget = false;
                band.maskable = false;
                band.material = liquidMat;
                Stretch(band.rectTransform, 0f);
            }

            glass = Ui.Image(Root, "Glass", VesselArt(IsCup, true));
            glass.raycastTarget = true;
            Stretch(glass.rectTransform, 0f);
            glass.type = Image.Type.Simple;
            glass.color = Color.white;
            var button = glass.gameObject.AddComponent<Clicker>();
            button.Handler = () => { if (OnTap != null) OnTap(this); };

            badge = Ui.Text(Root, "XL", 28, Palette.Accent, Fonts.Title, TextAlignmentOptions.Center);
            var br = badge.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
            br.sizeDelta = new Vector2(80f, 36f);
            br.anchoredPosition = new Vector2(0f, 8f);
            badge.gameObject.SetActive(false);

            dot = Ui.Image(Root, "Dot", Art.Circle(28, Palette.Success));
            var dr = dot.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 1f);
            dr.sizeDelta = new Vector2(22f, 22f);
            dr.anchoredPosition = new Vector2(0f, 28f);
            dot.gameObject.SetActive(false);

            steam = new Image[3];
            for (int i = 0; i < steam.Length; i++)
            {
                steam[i] = Ui.Image(Root, "Steam", Art.Disc(20));
                steam[i].type = Image.Type.Simple;
                steam[i].raycastTarget = false;
                steam[i].gameObject.SetActive(false);
            }
        }

        public void SetShadow(bool on)
        {
            if (shadow != null) shadow.enabled = on;
        }

        public void SetSelected(bool on)
        {
            glow.enabled = on;
            glow.color = new Color(1f, 0.93f, 0.75f, on ? 0.85f : 0f);
        }

        public void SetDot(bool on)
        {
            dot.gameObject.SetActive(on);
        }

        public void SetBadge(string text)
        {
            badge.gameObject.SetActive(!string.IsNullOrEmpty(text));
            badge.text = text;
        }

        public void Kick(float amount)
        {
            Wobble(Mathf.Clamp01(amount / 14f));
        }

        public void Wobble(float amount)
        {
            if (amount > wobble) wobble = amount;
        }

        public FillBand[] CopyBands()
        {
            var copy = new FillBand[bands.Length];
            for (int i = 0; i < bands.Length; i++) copy[i] = bands[i];
            return copy;
        }

        public void SetBands(FillBand[] next)
        {
            bands = next ?? None;
            hasTop = bands.Length > 0;
            topCode = hasTop ? bands[bands.Length - 1].Code : '\0';
            LayoutMarks();
            Push();
        }

        public static FillBand[] JugBands(IList<Portion> stack, int jugCapacity)
        {
            if (stack == null || stack.Count == 0 || jugCapacity <= 0) return None;
            float h = 1f / jugCapacity;
            var built = new FillBand[stack.Count];
            for (int i = 0; i < stack.Count; i++)
            {
                var portion = stack[i];
                var look = Palette.Look(portion.Code);
                built[i] = new FillBand
                {
                    Color = portion.Revealed ? look.Base : Palette.Velvet,
                    Height = h,
                    Code = portion.Code,
                    Hidden = !portion.Revealed
                };
            }
            return built;
        }

        public static FillBand[] CupBands(char[] recipe, int filled)
        {
            if (recipe == null || recipe.Length == 0 || filled <= 0) return None;
            int n = Mathf.Min(filled, recipe.Length);
            float h = 1f / recipe.Length;
            var built = new FillBand[n];
            for (int i = 0; i < n; i++)
            {
                var look = Palette.Look(recipe[i]);
                built[i] = new FillBand { Color = look.Base, Height = h, Code = recipe[i], Hidden = false };
            }
            return built;
        }

        public void ShowJug(IList<Portion> stack, int jugCapacity)
        {
            Prepare();
            badge.gameObject.SetActive(false);
            for (int i = 0; i < ghosts.Length; i++) ghosts[i].gameObject.SetActive(false);
            var built = JugBands(stack, jugCapacity);
            if (useShader)
            {
                for (int i = 0; i < layers.Length; i++) layers[i].gameObject.SetActive(false);
                SetBands(built);
            }
            else
            {
                hasTop = stack.Count > 0;
                topCode = hasTop ? stack[stack.Count - 1].Code : '\0';
                float slot = 1f / jugCapacity;
                for (int i = 0; i < layers.Length; i++)
                {
                    bool on = i < stack.Count;
                    layers[i].gameObject.SetActive(on);
                    if (!on) continue;
                    var portion = stack[i];
                    Place(layers[i].rectTransform, i * slot, slot, 0.08f);
                    ApplyLook(layers[i], portion.Code, portion.Revealed, i == stack.Count - 1);
                    marks[i].gameObject.SetActive(!portion.Revealed);
                    marks[i].text = "?";
                }
            }
            DrawEmptyMarks(stack.Count, jugCapacity);
        }

        public void ShowCup(char[] recipe, int filled, bool xl)
        {
            Prepare();
            SetBadge(xl ? Strings.Xl : "");
            if (useShader)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    layers[i].gameObject.SetActive(false);
                    marks[i].gameObject.SetActive(false);
                }
                float slot = 1f / Mathf.Max(1, recipe.Length);
                for (int i = 0; i < ghosts.Length; i++)
                {
                    bool inRecipe = i < recipe.Length;
                    ghosts[i].gameObject.SetActive(inRecipe);
                    if (!inRecipe) continue;
                    Place(ghosts[i].rectTransform, i * slot, slot * 0.92f, 0.1f);
                    var look = Palette.Look(recipe[i]);
                    ghosts[i].color = new Color(look.Base.r, look.Base.g, look.Base.b, 0.15f);
                }
                SetBands(CupBands(recipe, filled));
                return;
            }
            hasTop = filled > 0;
            topCode = hasTop ? recipe[filled - 1] : '\0';
            float legacy = 1f / recipe.Length;
            for (int i = 0; i < layers.Length; i++)
            {
                bool inRecipe = i < recipe.Length;
                ghosts[i].gameObject.SetActive(inRecipe);
                if (inRecipe)
                {
                    Place(ghosts[i].rectTransform, i * legacy, legacy * 0.92f, 0.1f);
                    var look = Palette.Look(recipe[i]);
                    ghosts[i].color = new Color(look.Base.r, look.Base.g, look.Base.b, 0.15f);
                }
                bool poured = i < filled;
                layers[i].gameObject.SetActive(poured);
                marks[i].gameObject.SetActive(false);
                if (!poured) continue;
                Place(layers[i].rectTransform, i * legacy, legacy * 0.92f, 0.1f);
                ApplyLook(layers[i], recipe[i], true, i == filled - 1);
            }
        }

        void DrawEmptyMarks(int filled, int cap)
        {
            for (int i = filled; i < ghosts.Length; i++)
            {
                bool on = i < cap;
                ghosts[i].gameObject.SetActive(on);
                if (!on) continue;
                float slot = 1f / cap;
                Place(ghosts[i].rectTransform, i * slot + slot * 0.42f, 0.015f, 0.12f);
                ghosts[i].color = new Color(0.35f, 0.23f, 0.15f, 0.28f);
            }
        }

        void LayoutMarks()
        {
            if (marks == null) return;
            float y = 0f;
            for (int i = 0; i < marks.Length; i++)
            {
                bool hidden = i < bands.Length && bands[i].Hidden;
                marks[i].gameObject.SetActive(hidden);
                if (hidden)
                {
                    marks[i].transform.SetParent(Root, false);
                    var rt = marks[i].rectTransform;
                    rt.anchorMin = new Vector2(0.22f, y);
                    rt.anchorMax = new Vector2(0.78f, y + bands[i].Height);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    marks[i].text = "?";
                    marks[i].color = Color.white;
                    marks[i].transform.SetAsLastSibling();
                }
                if (i < bands.Length) y += bands[i].Height;
            }
        }

        static void Place(RectTransform rt, float y, float h, float inset)
        {
            rt.anchorMin = new Vector2(inset, y);
            rt.anchorMax = new Vector2(1f - inset, y + h);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void ApplyLook(Image graphic, char code, bool revealed, bool top)
        {
            graphic.sprite = LiquidPaint.Fill(code, revealed, top);
            graphic.color = Color.white;
            graphic.type = Image.Type.Simple;
        }

        public void Tick(float dt)
        {
            phase += dt;
            if (dt > 0f) wobble *= Mathf.Exp(-dt / 0.23f);
            if (wobble < 0.012f) wobble = 0f;
            Push();
            TickSteam();
        }

        public void Push()
        {
            if (!useShader || liquidMat == null || Root == null) return;
            var poly = InnerPoly();
            int n = Mathf.Min(5, bands.Length);
            float acc = 0f;
            float topY = 0f;
            for (int i = 0; i < 5; i++)
            {
                Color color = Color.clear;
                float y = 0f;
                if (i < n)
                {
                    acc += bands[i].Height;
                    y = LiquidVolume.SurfaceY(poly, Mathf.Clamp01(acc));
                    color = bands[i].Color;
                    topY = y;
                }
                liquidMat.SetFloat(SurfId[i], y);
                liquidMat.SetColor(ColId[i], color);
            }
            bool veiled = n > 0 && bands[n - 1].Hidden;
            var look = n > 0 ? Palette.Look(bands[n - 1].Code) : default(Palette.LiquidLook);
            liquidMat.SetFloat(CountId, n);
            liquidMat.SetFloat(TopId, Mathf.Max(0, n - 1));
            liquidMat.SetFloat(FoamId, !veiled && n > 0 && bands[n - 1].Code == 'F' ? 1f : 0f);
            liquidMat.SetFloat(ModeId, veiled || n == 0 ? -1f : look.Mode);
            liquidMat.SetColor(EdgeId, look.Edge);
            liquidMat.SetColor(AccentId, look.Accent);

            Vector3 origin = Root.TransformPoint(Vector3.zero);
            Vector3 up = Root.TransformPoint(new Vector3(0f, 1f, 0f));
            float pixel = (up - origin).magnitude;
            if (pixel < 0.0001f) pixel = 0.01f;
            liquidMat.SetFloat(FreqId, 1f / (pixel * 36f));
            liquidMat.SetFloat(WobbleId, pixel * 8f * wobble);
            liquidMat.SetFloat(MeniscusId, pixel * 2f);
            liquidMat.SetFloat(SeamId, pixel * 1.6f);
            liquidMat.SetFloat(FluffId, pixel * 5.5f);
            liquidMat.SetFloat(PhaseId, phase * 4.5f);

            Vector2 bottomL = Flat(IsCup ? CupBL : JugBL);
            Vector2 bottomR = Flat(IsCup ? CupBR : JugBR);
            if (n == 0)
            {
                SurfaceWorld = new Vector3((bottomL.x + bottomR.x) * 0.5f, (bottomL.y + bottomR.y) * 0.5f, Root.position.z);
                VolumeError = 0f;
            }
            else
            {
                float left, right;
                if (!LiquidVolume.SpanAt(poly, topY, out left, out right))
                {
                    left = bottomL.x;
                    right = bottomR.x;
                }
                SurfaceWorld = new Vector3((left + right) * 0.5f, topY, Root.position.z);
                float total = LiquidVolume.TotalArea(poly);
                float got = total > 0.0000001f ? LiquidVolume.AreaBelow(poly, topY) / total : 0f;
                VolumeError = got - Mathf.Clamp01(acc);
            }

            bool foam = n > 0 && !veiled && bands[n - 1].Code == 'F';
            float foamFrac = foam ? (n > 1 ? Mathf.Clamp01(acc - bands[n - 1].Height) : 0.002f) : 0f;
            float foamBase = foam ? LiquidVolume.SurfaceY(poly, foamFrac) : topY;
            for (int i = 0; i < 4; i++)
            {
                if (!foam)
                {
                    liquidMat.SetVector(BubbleId[i], Vector4.zero);
                    continue;
                }
                float cycle = Mathf.Repeat(phase * 0.42f + i * 0.27f, 1f);
                float along = 0.22f + i * 0.16f;
                float y = Mathf.Lerp(foamBase, topY, 0.18f + cycle * 0.7f);
                float left, right;
                float x = SurfaceWorld.x;
                if (LiquidVolume.SpanAt(poly, y, out left, out right)) x = Mathf.Lerp(left, right, along);
                float radius = pixel * (4.5f + (i % 3) * 1.6f);
                float alpha = cycle < 0.72f ? 0.9f : (1f - cycle) / 0.28f;
                liquidMat.SetVector(BubbleId[i], new Vector4(x, y, radius, alpha));
            }
        }

        void TickSteam()
        {
            if (steam == null) return;
            bool on = hasTop && topCode == 'E' && (bands.Length == 0 || !bands[bands.Length - 1].Hidden);
            for (int i = 0; i < steam.Length; i++)
            {
                if (!on)
                {
                    steam[i].gameObject.SetActive(false);
                    continue;
                }
                float u = Mathf.Repeat(phase * 0.38f + i * 0.33f, 1f);
                var rt = steam[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.34f + i * 0.14f, 1f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(Mathf.Sin(u * 6.2f + i) * 10f, 6f + u * 52f);
                float s = Mathf.Lerp(8f, 20f, u);
                rt.sizeDelta = new Vector2(s, s);
                steam[i].color = new Color(1f, 1f, 1f, (1f - u) * 0.42f);
                steam[i].gameObject.SetActive(true);
            }
        }

        public Vector3 Point01(Vector2 unit)
        {
            Vector2 size = Root.rect.size;
            if (size.x < 1f || size.y < 1f) size = Root.sizeDelta;
            Vector2 px = new Vector2(unit.x * size.x, unit.y * size.y);
            Vector2 local = px - Vector2.Scale(Root.pivot, size);
            return Root.TransformPoint(new Vector3(local.x, local.y, 0f));
        }

        public Vector3 LipWorld(bool right)
        {
            return Point01(new Vector2(right ? 0.84f : 0.16f, 0.9f));
        }

        public Vector3 SpoutWorld()
        {
            return LipWorld(false);
        }

        LiquidPoly InnerPoly()
        {
            if (IsCup) return LiquidVolume.Quad(Flat(CupBL), Flat(CupBR), Flat(CupTR), Flat(CupTL));
            return LiquidVolume.Quad(Flat(JugBL), Flat(JugBR), Flat(JugTR), Flat(JugTL));
        }

        Vector2 Flat(Vector2 unit)
        {
            Vector3 w = Point01(unit);
            return new Vector2(w.x, w.y);
        }

        static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        static Sprite cupGlass;
        static Sprite jugGlass;
        static Sprite cupMask;
        static Sprite jugMask;

        static Sprite VesselArt(bool cup, bool glassArt)
        {
            if (glassArt && cup && cupGlass != null) return cupGlass;
            if (glassArt && !cup && jugGlass != null) return jugGlass;
            if (!glassArt && cup && cupMask != null) return cupMask;
            if (!glassArt && !cup && jugMask != null) return jugMask;
            const int w = 180;
            const int h = 240;
            var solid = new bool[w * h];
            for (int y = 0; y < h; y++)
            {
                float left;
                float right;
                bool body = Span(cup, y, 0f, out left, out right);
                for (int x = 0; x < w; x++)
                {
                    if (body && x >= left && x <= right) solid[y * w + x] = true;
                    else if (body && OnHandle(cup, x, y, right)) solid[y * w + x] = true;
                }
            }
            if (!cup)
            {
                float rimLeft;
                float rimRight;
                Span(false, 210f, 0f, out rimLeft, out rimRight);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (OnSpout(x, y, rimLeft)) solid[y * w + x] = true;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var clear = new Color(0f, 0f, 0f, 0f);
            var outline = new Color(0.231f, 0.137f, 0.078f, 1f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!solid[y * w + x])
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }
                if (!glassArt)
                {
                    float left;
                    float right;
                    bool body = Span(cup, y, 7f, out left, out right);
                    bool inside = body && x >= left && x <= right;
                    float rimLeft;
                    float rimRight;
                    Span(false, 210f, 0f, out rimLeft, out rimRight);
                    bool spout = !cup && SpoutInterior(x, y, rimLeft);
                    tex.SetPixel(x, y, (inside || spout) ? Color.white : clear);
                    continue;
                }
                float leftEdge;
                float rightEdge;
                bool inBody = Span(cup, y, 0f, out leftEdge, out rightEdge);
                if (NearEmpty(solid, x, y, w, h, 4)) tex.SetPixel(x, y, outline);
                else if (inBody && NearEmpty(solid, x, y, w, h, 8))
                {
                    if (x < leftEdge + 16f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.55f));
                    else tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.24f));
                }
                else tex.SetPixel(x, y, clear);
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            if (glassArt && cup) cupGlass = sprite;
            else if (glassArt) jugGlass = sprite;
            else if (cup) cupMask = sprite;
            else jugMask = sprite;
            return sprite;
        }

        static bool NearEmpty(bool[] solid, int x, int y, int w, int h, int radius)
        {
            for (int ny = y - radius; ny <= y + radius; ny++)
            for (int nx = x - radius; nx <= x + radius; nx++)
            {
                if (nx < 0 || ny < 0 || nx >= w || ny >= h || !solid[ny * w + nx]) return true;
            }
            return false;
        }

        static bool Span(bool cup, float y, float inset, out float left, out float right)
        {
            const float y0 = 22f;
            const float y1 = 216f;
            left = right = 0f;
            if (y < y0 + inset || y > y1 - inset) return false;
            float u = (y - y0) / (y1 - y0);
            float cx = cup ? 72f : 90f;
            float halfTop = cup ? 50f : 54f;
            float halfBot = cup ? 35f : 50f;
            float half = Mathf.Lerp(halfBot, halfTop, u) - inset;
            const float cap = 20f;
            if (y < y0 + cap)
            {
                float dy = (y0 + cap) - y;
                float k = Mathf.Sqrt(Mathf.Max(0f, 1f - (dy / cap) * (dy / cap)));
                half *= k;
            }
            if (half < 0.6f) return false;
            left = cx - half;
            right = cx + half;
            return true;
        }

        static bool OnHandle(bool cup, int x, int y, float bodyRight)
        {
            float ecx = cup ? 126f : 140f;
            const float ecy = 120f;
            const float erx = 30f;
            const float ery = 52f;
            float dx = (x - ecx) / erx;
            float dy = (y - ecy) / ery;
            float e = dx * dx + dy * dy;
            return e <= 1f && e >= 0.40f && x >= bodyRight - 8f;
        }

        static bool OnSpout(int x, int y, float bodyLeft)
        {
            const float rim = 210f;
            float dx = bodyLeft - x;
            float dy = y - (rim - 2f);
            if (dx < -12f || dx > 32f || dy < -8f || dy > 16f) return false;
            float t = dx < 0f ? 1f : Mathf.Max(0f, 1f - dx / 32f);
            return Mathf.Abs(dy - 4f) <= 8.5f * t + 1.2f;
        }

        static bool SpoutInterior(int x, int y, float bodyLeft)
        {
            const float rim = 210f;
            float dx = bodyLeft - x;
            float dy = y - (rim - 2f);
            if (dx < -4f || dx > 24f || dy < -3f || dy > 9f) return false;
            float t = dx < 0f ? 1f : Mathf.Max(0f, 1f - dx / 24f);
            return Mathf.Abs(dy - 4f) <= 4.2f * t;
        }
    }
}
