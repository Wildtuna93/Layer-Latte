using System.IO;
using UnityEditor;
using UnityEngine;

namespace LayerLatte.EditorTools
{
    // Draws the square-ish button sprites in code (no AI art), in the style of the order cards.
    // Menu: Layer Latte > Generate Button Art. Tweak colours/radius here and run it again.
    public static class ButtonArt
    {
        const string Folder = "Assets/Resources/Art/";
        const int Size = 160;
        const float Radius = 34f;
        const float Outline = 6f;
        const float Lip = 9f;
        const int Border = 54;

        static readonly Color Ink = Hex("3A1D0C");
        static readonly Color Gold = Hex("E3A33B");

        [MenuItem("Layer Latte/Generate Button Art")]
        public static void Generate()
        {
            Write("btn_square_primary", Hex("F08A45"), Hex("D2602A"), Hex("A9461C"), Hex("FFC79A"));
            Write("btn_square_secondary", Hex("FFF6E8"), Hex("F7E2C3"), Hex("D9B98C"), Gold);
            Write("btn_square_icon", Hex("FFF6E8"), Hex("F7E2C3"), Hex("D9B98C"), Gold);
            WriteBubble("bubble_body");
            WriteTail("bubble_tail");
            WriteStraw("garnish_straw", Hex("E0702E"));
            WriteStraw("garnish_straw_green", Hex("6FA83F"));
            WriteSpoon("garnish_spoon");
            WriteCherry("garnish_cherry");
            WriteCream("garnish_cream");
            WriteDrizzle("garnish_drizzle_caramel", Hex("E3A33B"));
            WriteDrizzle("garnish_drizzle_choco", Hex("5A2E17"));
            WriteWafer("garnish_wafer");
            WriteCinnamon("garnish_cinnamon");
            WriteMint("garnish_mint");
            WriteMarshmallows("garnish_marshmallows");
            GenerateCurrencyChip();
            GenerateCompactHudSprites();
            GenerateCollectionIcon();
            GenerateItemTitlePlate();
            AssetDatabase.Refresh();
            foreach (var name in new[] { "btn_square_primary", "btn_square_secondary", "btn_square_icon", "bubble_body", "bubble_tail", "garnish_straw", "garnish_straw_green", "garnish_spoon", "garnish_cherry", "garnish_cream", "garnish_drizzle_caramel", "garnish_drizzle_choco", "garnish_wafer", "garnish_cinnamon", "garnish_mint", "garnish_marshmallows" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = (name == "bubble_tail" || name.StartsWith("garnish")) ? Vector4.zero : new Vector4(Border, Border, Border, Border);
                importer.SaveAndReimport();
            }
        }

        public static void GenerateCurrencyChip()
        {
            Write("chip_currency", Palette.Panel, Palette.Panel, Palette.Panel, Palette.Caramel);
            string path = Folder + "chip_currency.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = new Vector4(Border, Border, Border, Border);
            importer.SaveAndReimport();
        }

        public static void GenerateCompactHudSprites()
        {
            WriteFlatPanel("wallet_chip", 18f, 3f, Palette.Panel, Color.Lerp(Palette.Panel, Palette.Text, 0.64f));
            WriteFlatPanel("recipe_row", 12f, 0f, Color.white, Color.white);
        }

        public static void GenerateCollectionIcon()
        {
            const string asset = "guest_collection";
            const int size = 56;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - size * 0.5f;
                float py = y + 0.5f - size * 0.5f;
                float body = RoundRect(px, py + 7f, 20f, 15f, 4f);
                float lid = RoundRect(px, py - 11f, 23f, 8f, 4f);
                float outside = Mathf.Min(body, lid);
                if (outside >= 0.5f) continue;
                float visibleFace = Mathf.Lerp(body, lid, Mathf.Clamp01(0.5f - lid));
                Color tint = py > 4f ? Gold : Hex("F6D291");
                if (Mathf.Abs(px) < 3.5f) tint = Hex("FFF4D8");
                var color = Color.Lerp(tint, Ink, Mathf.Clamp01(visibleFace + 2.8f));
                color.a = Mathf.Clamp01(0.5f - outside);
                pixels[y * size + x] = color;
            }
            Save(asset, pixels, size, size);
            string path = Folder + asset + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        public static void GenerateItemTitlePlate()
        {
            WriteFlatPanel("item_title_plate", 18f, 3f, Palette.Panel,
                Color.Lerp(Palette.Panel, Palette.Text, 0.72f));
        }

        static void WriteFlatPanel(string name, float radius, float outline, Color fill, Color edge)
        {
            const int size = 64;
            const float half = size * 0.5f - 1f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = RoundRect(x - half - 0.5f, y - half - 0.5f, half, half, radius);
                var color = Color.Lerp(fill, edge, Mathf.Clamp01(distance + outline + 0.5f));
                color.a = Mathf.Clamp01(0.5f - distance);
                pixels[y * size + x] = color;
            }
            Save(name, pixels, size, size);

            string path = Folder + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            int border = Mathf.CeilToInt(radius + 2f);
            importer.spriteBorder = Vector4.one * border;
            importer.SaveAndReimport();
        }

        static void Write(string name, Color top, Color bottom, Color lip, Color line)
        {
            var px = new Color[Size * Size];
            float half = Size * 0.5f - 1f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = RoundRect(x + 0.5f - Size * 0.5f, y + 0.5f - Size * 0.5f, half, half, Radius);
                float shape = Mathf.Clamp01(0.5f - d);
                if (shape <= 0f) { px[y * Size + x] = Color.clear; continue; }
                float v = y / (float)(Size - 1);
                // Body: gentle top-to-bottom gradient.
                Color c = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, v));
                // Bottom lip gives the button a pressable edge.
                float lipD = RoundRect(x + 0.5f - Size * 0.5f, y + 0.5f - Size * 0.5f - Lip * 0.5f, half - Outline, half - Outline - Lip * 0.5f, Radius - Outline);
                if (lipD > 0f) c = lip;
                // Soft gloss near the top.
                float gloss = Mathf.Clamp01((v - 0.62f) / 0.3f) * 0.18f;
                c = Color.Lerp(c, Color.white, gloss);
                // Thin inner line like the order cards.
                float inner = RoundRect(x + 0.5f - Size * 0.5f, y + 0.5f - Size * 0.5f - Lip * 0.5f, half - Outline - 7f, half - Outline - 7f - Lip * 0.5f, Radius - Outline - 7f);
                float lineA = Mathf.Clamp01(1.4f - Mathf.Abs(inner)) * 0.85f;
                c = Color.Lerp(c, line, lineA);
                // Dark outline.
                float ring = Mathf.Clamp01(d + Outline + 0.5f);
                c = Color.Lerp(c, Ink, ring);
                c.a = shape;
                px[y * Size + x] = c;
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(Folder + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static readonly Color BubbleFill = Hex("FFFDF6");
        const float BubbleOutline = 5f;

        // Speech bubble body: plain cream with a dark outline (no lip), 9-sliced.
        static void WriteBubble(string name)
        {
            var px = new Color[Size * Size];
            float half = Size * 0.5f - 1f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = RoundRect(x + 0.5f - Size * 0.5f, y + 0.5f - Size * 0.5f, half, half, Radius);
                float shape = Mathf.Clamp01(0.5f - d);
                if (shape <= 0f) { px[y * Size + x] = Color.clear; continue; }
                Color c = Color.Lerp(BubbleFill, Hex("F6EBDA"), Mathf.Clamp01(1f - y / (float)Size) * 0.6f);
                c = Color.Lerp(c, Ink, Mathf.Clamp01(d + BubbleOutline + 0.5f));
                c.a = shape;
                px[y * Size + x] = c;
            }
            Save(name, px, Size, Size);
        }

        // Tail pointing down; its top rows are pure fill so it hides the body outline where they overlap.
        static void WriteTail(string name)
        {
            const int w = 64, h = 44;
            var px = new Color[w * h];
            Vector2 a = new Vector2(10f, h), b = new Vector2(w - 10f, h), tip = new Vector2(w * 0.5f, 3f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dl = -SideDistance(p, tip, a);
                float dr = SideDistance(p, tip, b);
                float inside = Mathf.Min(dl, dr);
                float shape = Mathf.Clamp01(inside + 0.5f);
                if (shape <= 0f || p.y < tip.y - 2f) { px[y * w + x] = Color.clear; continue; }
                Color c = Color.Lerp(BubbleFill, Hex("F6EBDA"), 0.6f);
                float ring = Mathf.Clamp01(BubbleOutline + 0.5f - inside);
                if (y >= h - 7) ring = 0f;
                c = Color.Lerp(c, Ink, ring);
                c.a = shape;
                px[y * w + x] = c;
            }
            Save(name, px, w, h);
        }

        // Bent drinking straw with candy stripes, shown in a served cup.
        static void WriteStraw(string name, Color stripe)
        {
            const int w = 96, h = 280;
            const float r = 9f;
            var px = new Color[w * h];
            Vector2 a = new Vector2(34f, 12f), b = new Vector2(34f, 214f), c = new Vector2(74f, 262f);
            Color cream = Hex("FFF4E2");
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(Capsule(p, a, b, r), Capsule(p, b, c, r));
                float shape = Mathf.Clamp01(0.5f - d);
                if (shape <= 0f) { px[y * w + x] = Color.clear; continue; }
                bool band = Mathf.Repeat((p.y + p.x * 0.6f) / 26f, 1f) < 0.5f;
                Color col = band ? stripe : cream;
                // soft round shading across the straw
                float across = Mathf.Clamp01(-d / r);
                col = Color.Lerp(col * 0.82f, col, across);
                col = Color.Lerp(col, Ink, Mathf.Clamp01(d + 3.5f));
                col.a = shape;
                px[y * w + x] = col;
            }
            Save(name, px, w, h);
        }

        // Generic painter: distance function -> colour, with a dark outline.
        delegate float Sdf(Vector2 p);
        delegate Color Paint(Vector2 p, float d);

        static void Draw(string name, int w, int h, Sdf sdf, Paint paint, float outline)
        {
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = sdf(p);
                float shape = Mathf.Clamp01(0.5f - d);
                if (shape <= 0f) { px[y * w + x] = Color.clear; continue; }
                Color c = paint(p, d);
                if (outline > 0f) c = Color.Lerp(c, Ink, Mathf.Clamp01(d + outline + 0.5f));
                c.a = shape;
                px[y * w + x] = c;
            }
            Save(name, px, w, h);
        }

        static float Circle(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }
        static float Ellipse(Vector2 p, Vector2 c, Vector2 r)
        {
            Vector2 q = new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y);
            return (q.magnitude - 1f) * Mathf.Min(r.x, r.y);
        }

        static void WriteSpoon(string name)
        {
            Color steel = Hex("D9DEE3"), dark = Hex("A3ABB3");
            Draw(name, 64, 230,
                p => Mathf.Min(Capsule(p, new Vector2(32f, 70f), new Vector2(32f, 220f), 6f), Ellipse(p, new Vector2(32f, 40f), new Vector2(22f, 32f))),
                (p, d) => Color.Lerp(dark, steel, Mathf.Clamp01((p.x - 18f) / 22f)) + (Circle(p, new Vector2(25f, 48f), 7f) < 0f ? new Color(0.2f, 0.2f, 0.2f, 0f) : Color.clear),
                3.5f);
        }

        static void WriteCherry(string name)
        {
            Color red = Hex("D7263D"), deep = Hex("8E1424"), stem = Hex("6B3B1F"), leaf = Hex("5FA04E");
            Vector2 c = new Vector2(40f, 34f);
            Draw(name, 84, 110,
                p => Mathf.Min(Mathf.Min(Circle(p, c, 28f), Capsule(p, new Vector2(42f, 58f), new Vector2(52f, 100f), 3.5f)), Ellipse(p, new Vector2(64f, 92f), new Vector2(13f, 7f))),
                (p, d) =>
                {
                    if (Circle(p, c, 28f) < 0.5f)
                    {
                        Color body = Color.Lerp(deep, red, Mathf.Clamp01(1f - (p - c - new Vector2(-8f, 10f)).magnitude / 34f));
                        if (Circle(p, c + new Vector2(-10f, 10f), 6f) < 0f) body = Color.Lerp(body, Color.white, 0.75f);
                        return body;
                    }
                    return Ellipse(p, new Vector2(64f, 92f), new Vector2(13f, 7f)) < 0.5f ? leaf : stem;
                },
                3.5f);
        }

        // Whipped cream dome that sits in the rim: puffy cloud with a swirl tip.
        const int CreamW = 128, CreamH = 96;
        static float CreamShape(Vector2 p)
        {
            float d = Ellipse(p, new Vector2(64f, 22f), new Vector2(60f, 18f));
            d = SmoothMin(d, Circle(p, new Vector2(30f, 36f), 20f), 6f);
            d = SmoothMin(d, Circle(p, new Vector2(98f, 36f), 20f), 6f);
            d = SmoothMin(d, Circle(p, new Vector2(64f, 46f), 27f), 6f);
            d = SmoothMin(d, Circle(p, new Vector2(60f, 70f), 15f), 5f);
            d = SmoothMin(d, Capsule(p, new Vector2(62f, 78f), new Vector2(74f, 90f), 4f), 4f);
            return d;
        }

        static void WriteCream(string name)
        {
            Color white = Hex("FFFDF8"), shade = Hex("F1E6D6");
            Draw(name, CreamW, CreamH, CreamShape,
                (p, d) =>
                {
                    // lit from the upper left, darker toward the bottom and edges
                    float light = Mathf.Clamp01(-d / 10f) * 0.6f + Mathf.Clamp01((p.y - 8f) / 60f) * 0.4f;
                    Color c = Color.Lerp(shade, white, light);
                    // soft creases between puffs
                    float crease = Mathf.Abs(Circle(p, new Vector2(64f, 46f), 27f));
                    if (p.y < 56f && p.y > 16f) c = Color.Lerp(c, shade, Mathf.Clamp01(1f - crease / 2.5f) * 0.55f);
                    return c;
                },
                3f);
        }

        // Syrup lines that lie over the cream dome, with two drips running down.
        static void WriteDrizzle(string name, Color color)
        {
            Draw(name, CreamW, CreamH,
                p =>
                {
                    if (CreamShape(p) > 1.5f && p.y > 14f) return 99f;
                    float d = 99f;
                    for (int band = 0; band < 2; band++)
                    {
                        float y0 = band == 0 ? 50f : 30f;
                        float wave = y0 + Mathf.Sin(p.x * 0.11f + band * 1.7f) * 6f;
                        d = Mathf.Min(d, Mathf.Abs(p.y - wave) - 3.2f);
                    }
                    d = Mathf.Max(d, CreamShape(p) - 0.5f);
                    d = Mathf.Min(d, Capsule(p, new Vector2(26f, 34f), new Vector2(24f, 10f), 3f));
                    d = Mathf.Min(d, Circle(p, new Vector2(24f, 9f), 4.5f));
                    d = Mathf.Min(d, Capsule(p, new Vector2(100f, 30f), new Vector2(102f, 14f), 3f));
                    d = Mathf.Min(d, Circle(p, new Vector2(102f, 13f), 4f));
                    return d;
                },
                (p, d) => Color.Lerp(color * 0.78f, color, Mathf.Clamp01(-d / 3f) * 0.8f + 0.2f),
                1.2f);
        }

        // Rolled chocolate wafer stick with a spiral stripe.
        static void WriteWafer(string name)
        {
            Color wafer = Hex("E8B872"), choco = Hex("5A2E17");
            Draw(name, 48, 220, p => Capsule(p, new Vector2(24f, 14f), new Vector2(24f, 206f), 11f),
                (p, d) =>
                {
                    bool stripe = Mathf.Repeat((p.y + p.x * 0.9f) / 22f, 1f) < 0.45f;
                    Color c = stripe ? choco : wafer;
                    return Color.Lerp(c * 0.8f, c, Mathf.Clamp01(-d / 8f));
                }, 3f);
        }

        // Two crossed cinnamon sticks with rolled ends.
        static void WriteCinnamon(string name)
        {
            Color bark = Hex("9A5A2C"), dark = Hex("6B3B1F");
            Vector2 a0 = new Vector2(22f, 12f), a1 = new Vector2(34f, 196f), b0 = new Vector2(46f, 14f), b1 = new Vector2(30f, 190f);
            Draw(name, 70, 210, p => Mathf.Min(Capsule(p, a0, a1, 9f), Capsule(p, b0, b1, 8f)),
                (p, d) =>
                {
                    float grain = Mathf.Repeat(p.y / 9f, 1f) < 0.2f ? 0.82f : 1f;
                    Color c = Color.Lerp(dark, bark, Mathf.Clamp01(-d / 6f)) * grain;
                    c.a = 1f;
                    return c;
                }, 3f);
        }

        // Mint sprig: two leaves with a vein each.
        static void WriteMint(string name)
        {
            Color leaf = Hex("6FBF4A"), deep = Hex("3E7D2A");
            Sdf leafA = p => Ellipse(RotateAround(p, new Vector2(30f, 30f), 0.6f), new Vector2(30f, 30f), new Vector2(24f, 13f));
            Sdf leafB = p => Ellipse(RotateAround(p, new Vector2(64f, 32f), -0.6f), new Vector2(64f, 32f), new Vector2(24f, 13f));
            Draw(name, 96, 64, p => Mathf.Min(Mathf.Min(leafA(p), leafB(p)), Capsule(p, new Vector2(47f, 10f), new Vector2(47f, 26f), 3f)),
                (p, d) =>
                {
                    Color c = Color.Lerp(deep, leaf, Mathf.Clamp01(-d / 8f));
                    float vein = Mathf.Min(Mathf.Abs(RotateAround(p, new Vector2(30f, 30f), 0.6f).y - 30f), Mathf.Abs(RotateAround(p, new Vector2(64f, 32f), -0.6f).y - 32f));
                    if (vein < 1.2f) c = Color.Lerp(c, deep, 0.7f);
                    return c;
                }, 3f);
        }

        // Three soft marshmallows floating on the drink.
        static void WriteMarshmallows(string name)
        {
            Color pink = Hex("F7B8C8"), white = Hex("FFF8F2");
            Sdf m1 = p => RoundRect(p.x - 28f, p.y - 26f, 20f, 16f, 8f);
            Sdf m2 = p => RoundRect(p.x - 66f, p.y - 22f, 20f, 16f, 8f);
            Sdf m3 = p => RoundRect(p.x - 48f, p.y - 46f, 18f, 14f, 7f);
            Draw(name, 96, 68, p => Mathf.Min(Mathf.Min(m1(p), m2(p)), m3(p)),
                (p, d) =>
                {
                    Color c = m3(p) < 0.5f ? pink : (m2(p) < 0.5f ? white : Color.Lerp(white, pink, 0.35f));
                    return Color.Lerp(c * 0.88f, c, Mathf.Clamp01(-d / 6f));
                }, 3f);
        }

        static Vector2 RotateAround(Vector2 p, Vector2 c, float angle)
        {
            Vector2 q = p - c;
            float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
            return c + new Vector2(q.x * cs - q.y * sn, q.x * sn + q.y * cs);
        }

        static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * t).magnitude - r;
        }

        static float SideDistance(Vector2 p, Vector2 from, Vector2 to)
        {
            Vector2 e = (to - from).normalized;
            Vector2 n = new Vector2(-e.y, e.x);
            return Vector2.Dot(p - from, n);
        }

        static void Save(string name, Color[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(Folder + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static float RoundRect(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - hx + r;
            float qy = Mathf.Abs(y) - hy + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static Color Hex(string html)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + html, out c);
            return c;
        }
    }
}
