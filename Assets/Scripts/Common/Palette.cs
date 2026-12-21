using UnityEngine;

namespace LayerLatte
{
    public static class Palette
    {
        public static readonly Color Panel = Hex("FFF5E6");
        public static readonly Color Text = Hex("3B2314");
        public static readonly Color TextSoft = Hex("7A5A44");
        public static readonly Color Accent = Hex("E0702E");
        public static readonly Color Caramel = Hex("E3A33B");
        public static readonly Color Gold = Hex("F2C14E");
        public static readonly Color Success = Hex("5FA04E");
        public static readonly Color Danger = Hex("C2452F");
        public static readonly Color Glass = new Color(1f, 1f, 1f, 0.55f);
        public static readonly Color GlassLine = new Color(0.353f, 0.227f, 0.149f, 0.5f);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.5f);
        public static readonly Color Counter = Hex("8A5A3B");
        public static readonly Color BgTop = Hex("F3E6D6");
        public static readonly Color BgBottom = Hex("E8D3B9");
        public static readonly Color Velvet = Hex("5C564F");
        public static readonly Color Cream = Hex("C98A4B");

        public static readonly Color[] GuestColors =
        {
            Hex("E0702E"), Hex("3F8F6B"), Hex("7A5CCF"), Hex("C2456B"), Hex("2F7FC2"), Hex("B8860B")
        };

        public struct LiquidLook
        {
            public Color Base;
            public Color Edge;
            public Color Accent;
            public int Mode;
            public float SloshScale;
            public bool Jelly;
        }

        public static LiquidLook Look(char code)
        {
            switch (code)
            {
                case 'E': return new LiquidLook { Base = Hex("3B2314"), Edge = Hex("6A4128"), Accent = Hex("C98A4B"), Mode = 0, SloshScale = 1f };
                case 'M': return new LiquidLook { Base = Hex("FFFFFF"), Edge = Hex("E5E8EB"), Accent = Hex("FFFFFF"), Mode = 1, SloshScale = 0.35f };
                case 'F': return new LiquidLook { Base = Hex("D9DADD"), Edge = Hex("C8CBD0"), Accent = Hex("F2F4F6"), Mode = 2, SloshScale = 0.15f, Jelly = true };
                case 'S': return new LiquidLook { Base = Hex("94512D"), Edge = Hex("B8693D"), Accent = Hex("5A2E17"), Mode = 3, SloshScale = 0.6f };
                case 'K': return new LiquidLook { Base = Hex("E3A33B"), Edge = Hex("F6C873"), Accent = Hex("FFF1C9"), Mode = 4, SloshScale = 1f };
                case 'G': return new LiquidLook { Base = Hex("7BB046"), Edge = Hex("A6D277"), Accent = Hex("3E6B28"), Mode = 5, SloshScale = 1f };
                default: return new LiquidLook { Base = Hex("E0527E"), Edge = Hex("F28BAA"), Accent = Hex("9C2348"), Mode = 6, SloshScale = 1f };
            }
        }

        public static Color Hex(string html)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + html, out c);
            return c;
        }
    }
}
