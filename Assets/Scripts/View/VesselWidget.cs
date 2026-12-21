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
        // Faint recipe preview stripes inside empty cups. Off by default; tick to bring them back.
        [SerializeField] bool showGhosts = false;
        [SerializeField, Range(0f, 0.3f)] float ghostAlpha = 0.15f;
        [SerializeField] TMP_Text[] marks;
        [SerializeField] Image glass;
        [SerializeField] Image backGlass;
        [SerializeField] Image band;
        [SerializeField] Image glow;
        [SerializeField] Image dot;
        [SerializeField] Image targetGlow;
        [SerializeField] Image shadow;
        [SerializeField] Image[] steam;
        [SerializeField] TMP_Text badge;
        // XL cups use their own jar shape, so the jar prefab turns the text badge off.
        [SerializeField] bool showXlBadge = true;
        [SerializeField] Vector2[] fillProfile;
        [SerializeField] RectTransform spoutAnchor;
        [SerializeField] RectTransform mouthAnchor;
        Material liquidMat;
        bool useShader;
        FillBand[] bands = None;
        int motion = 1;
        float phase;
        float wobble;
        char topCode;
        bool hasTop;
        float cueTime;
        float cueOffset;

        static readonly int[] SurfId = {
            Shader.PropertyToID("_S0"), Shader.PropertyToID("_S1"), Shader.PropertyToID("_S2"),
            Shader.PropertyToID("_S3"), Shader.PropertyToID("_S4")
        };
        static readonly int[] ColId = {
            Shader.PropertyToID("_C0"), Shader.PropertyToID("_C1"), Shader.PropertyToID("_C2"),
            Shader.PropertyToID("_C3"), Shader.PropertyToID("_C4")
        };
        static readonly int WaveLayersId = Shader.PropertyToID("_WaveLayers");
        static readonly int ChocolateLayersId = Shader.PropertyToID("_ChocolateLayers");
        static readonly int FoamLayersId = Shader.PropertyToID("_FoamLayers");
        static readonly int LiquidBottomId = Shader.PropertyToID("_LiquidBottom");
        static readonly int CountId = Shader.PropertyToID("_Count");
        static readonly int TopId = Shader.PropertyToID("_Top");
        static readonly int FoamId = Shader.PropertyToID("_Foam");
        static readonly int ModeId = Shader.PropertyToID("_Mode");
        static readonly int WobbleId = Shader.PropertyToID("_Wobble");
        static readonly int WaveOriginId = Shader.PropertyToID("_WaveOriginX");
        static readonly int TopWaveFreqId = Shader.PropertyToID("_TopWaveFreq");
        static readonly int FreqId = Shader.PropertyToID("_Freq");
        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int MeniscusId = Shader.PropertyToID("_Meniscus");
        static readonly int SeamId = Shader.PropertyToID("_Seam");
        static readonly int FluffId = Shader.PropertyToID("_Fluff");
        static readonly int EdgeId = Shader.PropertyToID("_Edge");
        static readonly int AccentId = Shader.PropertyToID("_Accent");
        const int VesselWidth = 180;
        const int VesselHeight = 240;
        const float GlassInset = 6f;
        const float JugRimHeight = 216f;
        const float SpoutReach = 26f;
        const float SpoutTipRadius = 7f;
        const float SpoutHeight = JugRimHeight - SpoutTipRadius;

        public int Motion { get { return motion; } }

        internal Image[] CoachShapes() => new[] { backGlass, glass };


        public void HoldMotion()
        {
            StopCue();
            motion++;
        }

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
            if (glass == null) return;
            var click = glass.GetComponent<Clicker>();
            if (click == null) return;
            click.Handler = () => { if (OnTap != null) OnTap(this); };
        }

        public void Prepare()
        {
            if (glass != null && glass.sprite == null) glass.sprite = VesselArt(IsCup, true);
            var maskImage = liquid != null && liquid.parent != null ? liquid.parent.GetComponent<Image>() : null;
            var maskSprite = maskImage != null ? maskImage.sprite : null;
            if (maskSprite == null && backGlass != null) maskSprite = backGlass.sprite;
            if (maskSprite == null) maskSprite = VesselArt(IsCup, false);
            if (maskImage != null && maskImage.sprite == null) maskImage.sprite = maskSprite;
            if (backGlass != null && backGlass.sprite == null) backGlass.sprite = maskSprite;
            if (band == null) return;
            if (band.sprite != maskSprite) band.sprite = maskSprite;
            if (liquidMat != null) return;

            var source = band.material;
            bool usesLiquidShader = source != null && source.shader != null && source.shader.name == "LayerLatte/LiquidUI";
            if (!usesLiquidShader)
            {
                var shader = Shader.Find("LayerLatte/LiquidUI");
                if (shader == null) return;
                source = new Material(shader);
            }
            liquidMat = new Material(source);
            if (!usesLiquidShader)
            {
                if (Application.isPlaying) Destroy(source);
                else DestroyImmediate(source);
            }
            // The liquid Graphic uses the same sprite as the vessel's stencil mask.
            liquidMat.SetTexture("_MaskTex", Texture2D.whiteTexture);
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
            targetGlow = ImageNamed("Target Glow");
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
                liquidMat.SetTexture("_MaskTex", Texture2D.whiteTexture);
                band = Ui.Image(Root, "Liquid", maskSprite);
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
            if (glow != null) glow.enabled = on;
        }

        // Garnish that appears in a served cup. Pieces live in the prefab under "Garnish"
        // (Straw, Straw Green, Spoon, Cherry, Cream, Drizzle Caramel, Drizzle Choco) and can be moved by hand.
        bool garnishOn;
        public static string[] GarnishFor(string drink)
        {
            switch (drink)
            {
                case "latte": return new[] { "Straw" };
                case "cappuccino": return new[] { "Spoon" };
                case "mocha": case "big_mocha": return new[] { "Wafer" };
                case "caramel_latte": return new[] { "Cinnamon" };
                case "matcha_latte": return new[] { "Mint" };
                case "hot_chocolate": return new[] { "Marshmallows" };
                case "berry_raf": case "big_berry_latte": return new[] { "Cherry" };
                default: return new[] { "Spoon" };
            }
        }

        public void SetGarnish(bool on, string drink)
        {
            var root = Root != null ? Root.Find("Garnish") : null;
            if (root == null || on == garnishOn) return;
            garnishOn = on;
            root.gameObject.SetActive(on);
            floating.Clear();
            if (on) ApplyGarnishMaterial(root);
            var pick = GarnishFor(drink);
            for (int i = 0; i < root.childCount; i++)
            {
                var piece = root.GetChild(i);
                int order = System.Array.IndexOf(pick, piece.name);
                piece.gameObject.SetActive(on && order >= 0);
                if (on && order >= 0 && isActiveAndEnabled) StartCoroutine(AnimateGarnish((RectTransform)piece, order * 0.28f));
                else if (on && order >= 0 && IsFloater(piece.name)) floating.Add((RectTransform)piece);
            }
        }

        // How much of a submerged straw/spoon shows through each ingredient (0 = hidden, 1 = clear).
        public static float Clarity(char code)
        {
            switch (code)
            {
                case 'E': return 0.1f;
                case 'S': return 0.16f;
                case 'K': return 0.3f;
                case 'B': return 0.32f;
                case 'G': return 0.36f;
                case 'F': return 0.42f;
                case 'M': return 0.5f;
                default: return 0.4f;
            }
        }

        Material garnishMat;
        void ApplyGarnishMaterial(Transform root)
        {
            if (garnishMat == null)
            {
                var shader = Resources.Load<Shader>("GarnishUI");
                if (shader == null) shader = Shader.Find("LayerLatte/GarnishUI");
                if (shader == null) return;
                garnishMat = new Material(shader);
            }
            for (int i = 0; i < root.childCount; i++)
            {
                var img = root.GetChild(i).GetComponent<Image>();
                if (img == null) continue;
                img.material = IsFloater(img.name) ? null : garnishMat;
            }
            PushGarnish();
        }

        static readonly int GarnishClarityId = Shader.PropertyToID("_Clarity");
        static readonly int GarnishClarity4Id = Shader.PropertyToID("_Clarity4");
        static readonly int GarnishEdgeId = Shader.PropertyToID("_Edge");
        void PushGarnish()
        {
            if (garnishMat == null || liquidMat == null || !garnishOn) return;
            int n = Mathf.Min(5, bands.Length);
            garnishMat.SetFloat(CountId, n);
            Vector4 clarity = Vector4.one;
            for (int i = 0; i < 5; i++)
            {
                garnishMat.SetFloat(SurfId[i], liquidMat.GetFloat(SurfId[i]));
                garnishMat.SetColor(ColId[i], liquidMat.GetColor(ColId[i]));
                float v = i < n ? Clarity(bands[i].Code) : 1f;
                if (i < 4) clarity[i] = v; else garnishMat.SetFloat(GarnishClarity4Id, v);
            }
            garnishMat.SetVector(GarnishClarityId, clarity);
            Vector3 a = Root.TransformPoint(Vector3.zero), b = Root.TransformPoint(new Vector3(0f, 3f, 0f));
            garnishMat.SetFloat(GarnishEdgeId, Mathf.Max(0.0001f, (b - a).magnitude));
        }

        System.Collections.IEnumerator AnimateGarnish(RectTransform piece, float delay)
        {
            string kind = piece.name;
            var cream = piece.parent.Find("Cream");
            // A cherry on whipped cream sits on top of the cream instead of the liquid.
            Vector2 home = piece.anchoredPosition + (kind == "Cherry" && cream != null && cream.gameObject.activeSelf ? new Vector2(0f, 56f) : Vector2.zero);
            Vector2 rest = piece.anchoredPosition;
            bool drop = kind == "Spoon" || IsFloater(kind);
            bool grow = kind == "Cream" || kind.StartsWith("Drizzle");
            piece.localScale = drop ? Vector3.one : Vector3.zero;
            if (drop) piece.anchoredPosition = home + new Vector2(0f, 320f);
            float wait = 0f;
            while (wait < delay) { wait += Time.unscaledDeltaTime; yield return null; }
            float dur = drop ? 0.45f : 0.35f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                if (drop && IsFloater(kind)) { Push(); home = new Vector2(home.x, SurfaceAnchorY(piece)); }
                if (drop) piece.anchoredPosition = Vector2.LerpUnclamped(home + new Vector2(0f, 320f), home, Bounce(u));
                else if (grow) piece.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, Tweens.OutBack(u)), Tweens.OutBack(u), 1f);
                else { float k = Tweens.OutBack(u); piece.localScale = new Vector3(k, k, 1f); }
                yield return null;
            }
            piece.anchoredPosition = home;
            piece.localScale = Vector3.one;
            if (drop) Kick(8f);
            if (IsFloater(kind)) { floating.Add(piece); yield break; }
            // keep the prefab value so the next serve starts from the same spot
            if (home != rest) { yield return null; piece.anchoredPosition = home; }
        }

        static float Bounce(float u)
        {
            if (u < 0.7f) { float k = u / 0.7f; return k * k; }
            float b = (u - 0.7f) / 0.3f;
            return 1f - Mathf.Sin(b * Mathf.PI) * 0.12f;
        }

        public void SetDot(bool on)
        {
            if (targetGlow == null)
            {
                if (dot != null) dot.gameObject.SetActive(on);
                return;
            }
            if (dot != null && dot.gameObject.activeSelf) dot.gameObject.SetActive(false);
            if (targetGlow.enabled == on) return;
            targetGlow.enabled = on;
            if (on) Cue();
            else StopCue();
        }

        public void Cue()
        {
            if (Root != null && (Root.anchoredPosition - Home).sqrMagnitude <= 0.01f)
                cueTime = 0.42f;
        }

        void StopCue()
        {
            cueTime = 0f;
            ApplyCueOffset(0f);
        }

        void ApplyCueOffset(float offset)
        {
            if (Root != null && !Mathf.Approximately(cueOffset, offset))
                Root.anchoredPosition += new Vector2(offset - cueOffset, 0f);
            cueOffset = offset;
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
            return CupBands(recipe, null, filled);
        }

        public static FillBand[] CupBands(char[] recipe, char[] poured, int filled)
        {
            if (recipe == null || recipe.Length == 0 || filled <= 0) return None;
            int n = Mathf.Min(filled, recipe.Length);
            float h = 1f / recipe.Length;
            var built = new FillBand[n];
            for (int i = 0; i < n; i++)
            {
                char code = poured != null && i < poured.Length && poured[i] != '\0' ? poured[i] : recipe[i];
                var look = Palette.Look(code);
                built[i] = new FillBand { Color = look.Base, Height = h, Code = code, Hidden = false };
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
        }

        public void ShowCup(char[] recipe, int filled, bool xl)
        {
            ShowCup(recipe, null, filled, xl);
        }

        public void ShowCup(char[] recipe, char[] poured, int filled, bool xl)
        {
            Prepare();
            SetBadge(xl && showXlBadge ? Strings.Xl : "");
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
                    ghosts[i].gameObject.SetActive(inRecipe && showGhosts);
                    if (!inRecipe) continue;
                    Place(ghosts[i].rectTransform, i * slot, slot * 0.92f, 0.1f);
                    var look = Palette.Look(recipe[i]);
                    ghosts[i].color = new Color(look.Base.r, look.Base.g, look.Base.b, ghostAlpha);
                }
                SetBands(CupBands(recipe, poured, filled));
                return;
            }
            hasTop = filled > 0;
            char top = hasTop && poured != null && filled - 1 < poured.Length && poured[filled - 1] != '\0'
                ? poured[filled - 1]
                : (hasTop ? recipe[filled - 1] : '\0');
            topCode = top;
            float legacy = 1f / recipe.Length;
            for (int i = 0; i < layers.Length; i++)
            {
                bool inRecipe = i < recipe.Length;
                ghosts[i].gameObject.SetActive(inRecipe && showGhosts);
                if (inRecipe)
                {
                    Place(ghosts[i].rectTransform, i * legacy, legacy * 0.92f, 0.1f);
                    var look = Palette.Look(recipe[i]);
                    ghosts[i].color = new Color(look.Base.r, look.Base.g, look.Base.b, ghostAlpha);
                }
                bool on = i < filled;
                layers[i].gameObject.SetActive(on);
                marks[i].gameObject.SetActive(false);
                if (!on) continue;
                Place(layers[i].rectTransform, i * legacy, legacy * 0.92f, 0.1f);
                char code = poured != null && i < poured.Length && poured[i] != '\0' ? poured[i] : recipe[i];
                ApplyLook(layers[i], code, true, i == filled - 1);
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
            if (cueTime > 0f)
            {
                cueTime = Mathf.Max(0f, cueTime - dt);
                float progress = 1f - cueTime / 0.42f;
                ApplyCueOffset(Mathf.Sin(progress * Mathf.PI * 4f) * Mathf.Sin(progress * Mathf.PI) * 5f);
            }
            if (dt > 0f) wobble *= Mathf.Exp(-dt / 0.23f);
            if (wobble < 0.012f) wobble = 0f;
            Push();
            TickSteam();
            FloatGarnish();
        }

        // Cherry, mint and marshmallows ride the liquid surface and bob with the wave.
        static bool IsFloater(string kind) { return kind == "Cherry" || kind == "Mint" || kind == "Marshmallows"; }
        static float Sink(string kind) { return kind == "Cherry" ? 16f : kind == "Marshmallows" ? 20f : 5f; }
        readonly System.Collections.Generic.HashSet<RectTransform> floating = new System.Collections.Generic.HashSet<RectTransform>();

        float SurfaceAnchorY(RectTransform piece)
        {
            var parent = (RectTransform)piece.parent;
            Vector3 local = parent.InverseTransformPoint(SurfaceWorld);
            return local.y - parent.rect.center.y - Sink(piece.name);
        }

        void FloatGarnish()
        {
            if (floating.Count == 0) return;
            foreach (var piece in floating)
            {
                if (piece == null || !piece.gameObject.activeInHierarchy) continue;
                float seed = piece.name.Length * 0.7f;
                float bob = Mathf.Sin(phase * 2.6f + seed) * 3f + Mathf.Sin(phase * 10f) * wobble * 4f;
                var pos = piece.anchoredPosition;
                pos.y = SurfaceAnchorY(piece) + bob;
                piece.anchoredPosition = pos;
                piece.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(phase * 2.1f + seed) * 5f + Mathf.Sin(phase * 9f) * wobble * 10f);
            }
        }

        public void Push()
        {
            if (!useShader || liquidMat == null || Root == null) return;
            var poly = InnerPoly();
            Vector2 bottomL = poly.A;
            Vector2 bottomR = poly.B;
            float lowestY = bottomL.y;
            float highestY = bottomL.y;
            for (int i = 1; i < poly.Count; i++)
            {
                float vertexY = poly.Get(i).y;
                lowestY = Mathf.Min(lowestY, vertexY);
                highestY = Mathf.Max(highestY, vertexY);
            }
            Vector3 origin = Root.TransformPoint(Vector3.zero);
            Vector3 up = Root.TransformPoint(new Vector3(0f, 1f, 0f));
            float pixel = (up - origin).magnitude;
            if (pixel < 0.0001f) pixel = 0.01f;
            // Leave room inside the rim for the surface wave and bursting bubbles.
            float detailRoom = Mathf.Min(pixel * 16f, (highestY - lowestY) * 0.12f);
            float upperZone = Mathf.Max(lowestY, highestY - pixel * 28f);
            float ceiling = Mathf.Max(upperZone, highestY - detailRoom);
            int n = Mathf.Min(5, bands.Length);
            float acc = 0f;
            float topY = 0f;
            float visibleTop = 0f;
            Vector4 chocolateLayers = Vector4.zero;
            Vector4 foamLayers = Vector4.zero;
            Vector4 waveLayers = Vector4.zero;
            for (int i = 0; i < 5; i++)
            {
                Color color = Color.clear;
                float y = 0f;
                if (i < n)
                {
                    acc += bands[i].Height;
                    y = LiquidVolume.SurfaceY(poly, Mathf.Clamp01(acc));
                    layerTops[i] = y;
                    color = bands[i].Color;
                    if (i < 4 && !bands[i].Hidden)
                    {
                        if (bands[i].Code == 'F') foamLayers[i] = 1f;
                        if (bands[i].Code == 'S') chocolateLayers[i] = 1f;
                    }
                    if (i + 1 < n)
                    {
                        var above = bands[i + 1];
                        bool visibleBoundary = bands[i].Hidden != above.Hidden
                            || (!bands[i].Hidden && bands[i].Code != above.Code);
                        if (visibleBoundary) waveLayers[i] = 1f;
                    }
                    topY = y;
                    visibleTop = y <= upperZone ? y
                        : Mathf.Lerp(upperZone, ceiling, Mathf.InverseLerp(upperZone, highestY, y));
                }
                liquidMat.SetFloat(SurfId[i], i < n ? visibleTop : 0f);
                liquidMat.SetColor(ColId[i], color);
            }
            bool veiled = n > 0 && bands[n - 1].Hidden;
            var look = n > 0 ? Palette.Look(bands[n - 1].Code) : default(Palette.LiquidLook);
            liquidMat.SetFloat(CountId, n);
            liquidMat.SetFloat(TopId, Mathf.Max(0, n - 1));
            liquidMat.SetVector(FoamLayersId, foamLayers);
            liquidMat.SetVector(ChocolateLayersId, chocolateLayers);
            liquidMat.SetVector(WaveLayersId, waveLayers);
            liquidMat.SetFloat(FoamId, !veiled && n > 0 && bands[n - 1].Code == 'F' ? 1f : 0f);
            liquidMat.SetFloat(ModeId, veiled || n == 0 ? -1f : look.Mode);
            liquidMat.SetColor(EdgeId, look.Edge);
            liquidMat.SetColor(AccentId, look.Accent);

            liquidMat.SetFloat(WaveOriginId, origin.x);
            liquidMat.SetFloat(FreqId, 1f / (pixel * 36f));
            liquidMat.SetFloat(WobbleId, pixel * 8f * wobble);
            liquidMat.SetFloat(MeniscusId, pixel * 2f);
            liquidMat.SetFloat(SeamId, pixel * 0.9f);
            liquidMat.SetFloat(FluffId, pixel * 5f);
            liquidMat.SetFloat(PhaseId, phase * 4.5f);

            liquidMat.SetFloat(LiquidBottomId, lowestY);
            if (n == 0)
            {
                SurfaceWorld = new Vector3((bottomL.x + bottomR.x) * 0.5f, (bottomL.y + bottomR.y) * 0.5f, Root.position.z);
                VolumeError = 0f;
            }
            else
            {
                float left, right;
                float surfaceY = Mathf.Clamp(visibleTop, lowestY + pixel * 0.25f, highestY - pixel * 0.25f);
                if (!LiquidVolume.SpanAt(poly, surfaceY, out left, out right))
                {
                    left = bottomL.x;
                    right = bottomR.x;
                }
                liquidMat.SetFloat(TopWaveFreqId, 5.2f / Mathf.Max(pixel * 43f, right - left));
                SurfaceWorld = new Vector3((left + right) * 0.5f, surfaceY, Root.position.z);
                float total = LiquidVolume.TotalArea(poly);
                float got = total > 0.0000001f ? LiquidVolume.AreaBelow(poly, topY) / total : 0f;
                VolumeError = got - Mathf.Clamp01(acc);
            }
            PlaceMarks(lowestY, n);
            PushGarnish();
        }

        // "?" sits in the middle of its hidden layer, measured on the real liquid surfaces.
        readonly float[] layerTops = new float[5];
        void PlaceMarks(float bottom, int n)
        {
            if (marks == null) return;
            float prev = bottom;
            for (int i = 0; i < marks.Length; i++)
            {
                if (i >= n || i >= bands.Length) break;
                float top = layerTops[i];
                if (bands[i].Hidden && marks[i] != null && marks[i].gameObject.activeSelf)
                {
                    var rt = marks[i].rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(70f, 56f);
                    Vector3 world = rt.position;
                    world.y = (prev + top) * 0.5f;
                    world.x = Root.TransformPoint(Root.rect.center).x - (IsCup ? 0f : Root.TransformVector(new Vector3(Root.rect.width * 0.025f, 0f, 0f)).x);
                    rt.position = world;
                    float layerPx = Mathf.Abs(Root.InverseTransformVector(new Vector3(0f, top - prev, 0f)).y);
                    marks[i].fontSize = Mathf.Clamp(layerPx * 0.7f, 18f, 42f);
                }
                prev = top;
            }
        }

        void TickSteam()
        {
            if (steam == null || Root == null) return;
            bool on = useShader && hasTop && topCode == 'E' && !bands[bands.Length - 1].Hidden;
            for (int i = 0; i < steam.Length; i++)
            {
                var wisp = steam[i];
                if (wisp == null) continue;
                if (wisp.gameObject.activeSelf != on) wisp.gameObject.SetActive(on);
                if (!on) continue;

                float age = Mathf.Repeat(phase * 0.38f + i / (float)steam.Length, 1f);
                float drift = (i - (steam.Length - 1) * 0.5f) * 16f + Mathf.Sin(age * 5.7f + i) * 7f;
                wisp.rectTransform.position = SurfaceWorld + Root.parent.TransformVector(new Vector3(drift, age * 29f, 0f));
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.16f, age));
                float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 1f, age));
                wisp.canvasRenderer.SetAlpha(fadeIn * fadeOut);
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
            if (!IsCup) return SpoutWorld();
            Span(true, RimHeight(true) - GlassInset, GlassInset, out float left, out float rightEdge);
            return Point01(ProfilePoint(right ? rightEdge : left, RimHeight(true)));
        }

        public Vector3 SpoutWorld()
        {
            if (spoutAnchor != null) return spoutAnchor.position;
            if (IsCup) return LipWorld(false);
            Span(false, SpoutHeight, 0f, out float left, out _);
            return Point01(ProfilePoint(left - SpoutReach + 2f, SpoutHeight));
        }

        public Vector3 MouthWorld()
        {
            if (mouthAnchor != null) return mouthAnchor.position;
            return Point01(ProfilePoint(BodyCenter(IsCup), RimHeight(IsCup)));
        }

        LiquidPoly InnerPoly()
        {
            if (fillProfile != null && fillProfile.Length >= 3 && fillProfile.Length <= 8)
            {
                var profile = new LiquidPoly();
                foreach (Vector2 point in fillProfile) profile.Add(Point01(point));
                return profile;
            }

            float bottom = BaseHeight(IsCup) + GlassInset;
            float corner = BaseHeight(IsCup) + BaseRadius(IsCup);
            float top = RimHeight(IsCup) - GlassInset;
            Span(IsCup, bottom, GlassInset, out float bottomLeft, out float bottomRight);
            Span(IsCup, corner, GlassInset, out float cornerLeft, out float cornerRight);
            Span(IsCup, top, GlassInset, out float topLeft, out float topRight);
            var poly = new LiquidPoly();
            poly.Add(Point01(ProfilePoint(bottomLeft, bottom)));
            poly.Add(Point01(ProfilePoint(bottomRight, bottom)));
            poly.Add(Point01(ProfilePoint(cornerRight, corner)));
            poly.Add(Point01(ProfilePoint(topRight, top)));
            poly.Add(Point01(ProfilePoint(topLeft, top)));
            poly.Add(Point01(ProfilePoint(cornerLeft, corner)));
            return poly;
        }

        static Vector2 ProfilePoint(float x, float y)
        {
            return new Vector2(x / VesselWidth, y / VesselHeight);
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
            // Sample subpixel coverage without changing texture dimensions or prefab references.
            const int coverageSamples = 3;
            const int w = VesselWidth * coverageSamples;
            const int h = VesselHeight * coverageSamples;
            Span(false, SpoutHeight, 0f, out float spoutBase, out _);
            var solid = new bool[w * h];
            for (int sy = 0; sy < h; sy++)
            {
                float y = (sy + 0.5f) / coverageSamples - 0.5f;
                float left;
                float right;
                bool body = Span(cup, y, 0f, out left, out right);
                for (int sx = 0; sx < w; sx++)
                {
                    float x = (sx + 0.5f) / coverageSamples - 0.5f;
                    if (body && x >= left && x <= right) solid[sy * w + sx] = true;
                    else if (body && OnHandle(cup, x, y, right)) solid[sy * w + sx] = true;
                    else if (cup && (CupEllipse(x, y, RimHeight(true), CupRimHalfWidth, CupRimDepth) <= 1f
                        || CupEllipse(x, y, CupFootY, CupFootHalfWidth, CupFootDepth) <= 1f))
                        solid[sy * w + sx] = true;
                }
            }
            if (!cup)
            {
                for (int sy = 0; sy < h; sy++)
                for (int sx = 0; sx < w; sx++)
                {
                    float x = (sx + 0.5f) / coverageSamples - 0.5f;
                    float y = (sy + 0.5f) / coverageSamples - 0.5f;
                    if (OnSpout(x, y, spoutBase, 0f)) solid[sy * w + sx] = true;
                }
            }
            var samples = new Color[w * h];
            var clear = Color.clear;
            var outline = cup ? new Color(0.353f, 0.227f, 0.149f, 0.64f) : new Color(0.231f, 0.137f, 0.078f, 1f);
            var handleOutline = new Color(0.353f, 0.227f, 0.149f, 0.50f);
            var handleGlass = new Color(1f, 0.97f, 0.90f, 0.24f);
            var rimGlint = new Color(1f, 0.98f, 0.94f, 0.43f);
            for (int sy = 0; sy < h; sy++)
            for (int sx = 0; sx < w; sx++)
            {
                int sample = sy * w + sx;
                if (!solid[sample]) continue;
                float x = (sx + 0.5f) / coverageSamples - 0.5f;
                float y = (sy + 0.5f) / coverageSamples - 0.5f;
                if (!glassArt)
                {
                    float left;
                    float right;
                    bool body = Span(cup, y, GlassInset, out left, out right);
                    bool inside = body && x >= left && x <= right;
                    bool spout = !cup && OnSpout(x, y, spoutBase, 4f);
                    samples[sample] = (inside || spout) ? Color.white : clear;
                    continue;
                }
                float leftEdge;
                float rightEdge;
                bool inBody = Span(cup, y, 0f, out leftEdge, out rightEdge);
                if (cup && y <= BaseHeight(true) + 1f)
                {
                    float foot = CupEllipse(x, y, CupFootY, CupFootHalfWidth, CupFootDepth);
                    if (foot <= 1f)
                    {
                        Color footColor = handleGlass;
                        if (foot >= 0.72f) footColor = handleOutline;
                        else if (y < CupFootY && foot >= 0.40f) footColor = rimGlint;
                        samples[sample] = footColor;
                        continue;
                    }
                }
                if (cup && y >= RimHeight(true) - CupRimDepth)
                {
                    float rim = CupEllipse(x, y, RimHeight(true), CupRimHalfWidth, CupRimDepth);
                    if (rim <= 1f && rim >= 0.56f)
                    {
                        samples[sample] = y >= RimHeight(true) ? handleOutline : rimGlint;
                        continue;
                    }
                    if (y > RimHeight(true))
                    {
                        samples[sample] = clear;
                        continue;
                    }
                }
                if (cup && inBody && x > rightEdge)
                {
                    bool edge = NearEmpty(solid, sx, sy, w, h, 2 * coverageSamples);
                    samples[sample] = edge ? handleOutline : handleGlass;
                }
                else if (NearEmpty(solid, sx, sy, w, h, 3 * coverageSamples)) samples[sample] = outline;
                else if (inBody && NearEmpty(solid, sx, sy, w, h, 7 * coverageSamples))
                {
                    if (x < leftEdge + 17f) samples[sample] = new Color(1f, 1f, 1f, 0.55f);
                    else samples[sample] = new Color(1f, 1f, 1f, 0.24f);
                }
                else samples[sample] = clear;
            }
            var tex = new Texture2D(VesselWidth, VesselHeight, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels32(ResolveCoverage(samples, w, coverageSamples));
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, VesselWidth, VesselHeight), new Vector2(0.5f, 0.5f), 100f);
            if (glassArt && cup) cupGlass = sprite;
            else if (glassArt) jugGlass = sprite;
            else if (cup) cupMask = sprite;
            else jugMask = sprite;
            return sprite;
        }

        static Color32[] ResolveCoverage(Color[] samples, int stride, int sampleCount)
        {
            var pixels = new Color32[VesselWidth * VesselHeight];
            float samplesPerPixel = sampleCount * sampleCount;
            for (int y = 0; y < VesselHeight; y++)
            for (int x = 0; x < VesselWidth; x++)
            {
                Color sum = Color.clear;
                for (int dy = 0; dy < sampleCount; dy++)
                for (int dx = 0; dx < sampleCount; dx++)
                {
                    var sample = samples[(y * sampleCount + dy) * stride + x * sampleCount + dx];
                    sum.r += sample.r * sample.a;
                    sum.g += sample.g * sample.a;
                    sum.b += sample.b * sample.a;
                    sum.a += sample.a;
                }
                if (sum.a > 0f)
                    pixels[y * VesselWidth + x] = new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / samplesPerPixel);
            }
            return pixels;
        }

        static bool NearEmpty(bool[] solid, int x, int y, int w, int h, int radius)
        {
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int nx = x + dx * radius / 2;
                int ny = y + dy * radius / 2;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h || !solid[ny * w + nx]) return true;
            }
            return false;
        }

        const float CupRimHalfWidth = 57f;
        const float CupRimDepth = 7f;
        const float CupFootY = 23f;
        const float CupFootHalfWidth = 46f;
        const float CupFootDepth = 10f;

        static float CupEllipse(float x, float y, float centerY, float radiusX, float radiusY)
        {
            float dx = (x - BodyCenter(true)) / radiusX;
            float dy = (y - centerY) / radiusY;
            return dx * dx + dy * dy;
        }

        static float BodyCenter(bool cup) => cup ? 75f : 90f;
        static float BaseHeight(bool cup) => cup ? 29f : 22f;
        static float RimHeight(bool cup) => cup ? 196f : JugRimHeight;
        static float BaseRadius(bool cup) => cup ? 20f : 25f;

        static bool Span(bool cup, float y, float inset, out float left, out float right)
        {
            float bottom = BaseHeight(cup);
            float top = RimHeight(cup);
            left = right = 0f;
            if (y < bottom + inset || y > top - inset) return false;

            const float topHalfWidth = 53f;
            float bottomHalfWidth = cup ? topHalfWidth * 0.7f : 47f;
            float height = (y - bottom) / (top - bottom);
            float half = Mathf.Lerp(bottomHalfWidth, topHalfWidth, height) - inset;
            if (cup)
            {
                float belly = Mathf.Sin(height * Mathf.PI) * 2.5f;
                float rim = Mathf.SmoothStep(0f, 4f, Mathf.InverseLerp(0.84f, 1f, height));
                half += belly + rim;
            }
            float radius = BaseRadius(cup) - inset;
            if (y < bottom + BaseRadius(cup))
            {
                float depth = (bottom + BaseRadius(cup) - y) / radius;
                float curve = Mathf.Sqrt(Mathf.Max(0f, 1f - depth * depth));
                half -= radius * 0.8f * (1f - curve);
            }
            left = BodyCenter(cup) - half;
            right = BodyCenter(cup) + half;
            return true;
        }


        static bool OnHandle(bool cup, float x, float y, float bodyRight)
        {
            float centerX = cup ? 126f : 140f;
            float radiusX = cup ? 26f : 30f;
            float radiusY = cup ? 23f : 52f;
            float dx = (x - centerX) / radiusX;
            float dy = (y - (cup ? 104f : 120f)) / radiusY;
            float e = dx * dx + dy * dy;
            return e <= 1f && e >= 0.40f && x >= bodyRight - 8f;
        }

        static bool OnSpout(float x, float y, float bodyLeft, float inset)
        {
            float distance = bodyLeft - x;
            float reach = SpoutReach - inset;
            if (distance < -13f || distance > reach) return false;

            float endOfBody = SpoutReach - SpoutTipRadius;
            float along = Mathf.Clamp01(distance / endOfBody);
            float blend = along * along * (3f - 2f * along);
            float profileHalfHeight = Mathf.Lerp(10f, SpoutTipRadius, blend);
            float center = JugRimHeight - profileHalfHeight;
            float halfHeight = profileHalfHeight - inset;
            if (distance > endOfBody)
            {
                float rounded = (distance - endOfBody) / (SpoutTipRadius - inset);
                halfHeight *= Mathf.Sqrt(Mathf.Max(0f, 1f - rounded * rounded));
            }
            return Mathf.Abs(y - center) <= halfHeight;
        }
    }
}
