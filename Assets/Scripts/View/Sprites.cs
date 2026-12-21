using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public static class Sprites
    {
        public static Sprite Logo;
        public static Sprite BgMenu;
        public static Sprite BgGame;
        public static Sprite BtnPrimary;
        public static Sprite BtnSecondary;
        public static Sprite BtnRound;
        public static Sprite BtnIcon;
        public static Sprite Panel;
        public static Sprite LevelOpen;
        public static Sprite LevelDone;
        public static Sprite LevelLocked;
        public static Sprite StarFull;
        public static Sprite StarEmpty;
        public static Sprite BoosterUndo;
        public static Sprite BoosterHint;
        public static Sprite BoosterJug;
        public static Sprite Bean;
        public static Sprite CoinIcon;
        public static Sprite GoldenBean;
        public static Sprite CurrencyChip;
        public static Sprite[][] GuestItems;
        public static Sprite WinCups;
        public static Sprite LoseSpill;
        public static Sprite Machine;
        public static Sprite IngEspresso;
        public static Sprite IngMilk;
        public static Sprite IngFoam;
        public static Sprite IngChocolate;
        public static Sprite IngCaramel;
        public static Sprite IngMatcha;
        public static Sprite IngBerry;
        public static readonly Sprite[] Wait = new Sprite[Strings.GuestNames.Length];
        public static readonly Sprite[] Happy = new Sprite[Strings.GuestNames.Length];

        public static void Load()
        {
            if (BgMenu != null) return;
            Logo = Get("logo");
            BgMenu = Get("bg_menu");
            BgGame = Get("bg_game");
            // Square code-drawn buttons first (Assets/Editor/ButtonArt.cs), old art as fallback.
            BtnPrimary = Get("btn_square_primary") ?? Get("btn_primary");
            BtnSecondary = Get("btn_square_secondary") ?? Get("btn_secondary");
            BtnRound = Get("btn_round");
            BtnIcon = Get("btn_square_icon") ?? BtnRound;
            Panel = Get("panel_popup");
            LevelOpen = Get("level_open");
            LevelDone = Get("level_done");
            LevelLocked = Get("level_locked");
            StarFull = Get("star_full");
            StarEmpty = Get("star_empty");
            BoosterUndo = Get("booster_undo");
            BoosterHint = Get("booster_hint");
            BoosterJug = Get("booster_jug");
            Bean = Get("coffee_bean");
            CoinIcon = Get("icon_coin");
            GoldenBean = Get("icon_bean");
            CurrencyChip = Get("chip_currency");
            var guests = MetaService.Data.Guests;
            GuestItems = new Sprite[guests.Length][];
            for (int guest = 0; guest < guests.Length; guest++)
            {
                GuestItems[guest] = new Sprite[guests[guest].Items.Length];
                for (int item = 0; item < GuestItems[guest].Length; item++)
                    GuestItems[guest][item] = Get($"Items/item_{guests[guest].Id}_{item + 1}");
            }
            WinCups = Get("win_cups");
            LoseSpill = Get("lose_spill");
            Machine = Get("deco_machine");
            IngEspresso = Get("ing_espresso");
            IngMilk = Get("ing_milk");
            IngFoam = Get("ing_foam");
            IngChocolate = Get("ing_chocolate");
            IngCaramel = Get("ing_caramel");
            IngMatcha = Get("ing_matcha");
            IngBerry = Get("ing_berry");
            for (int i = 0; i < Strings.GuestNames.Length; i++)
            {
                string guestFile = "guest_" + Strings.GuestNames[i].ToLowerInvariant();
                Wait[i] = Get(guestFile + "_wait");
                Happy[i] = Get(guestFile + "_happy");
            }
        }

        public static Image Backdrop(Transform parent, bool game)
        {
            var sprite = game ? BgGame : BgMenu;
            var bg = Ui.Image(parent, "BG", sprite != null ? sprite : Art.Gradient(Palette.BgTop, Palette.BgBottom));
            Ui.Stretch(bg.rectTransform);
            if (sprite != null) bg.color = Color.white;
            return bg;
        }

        public static Sprite Ingredient(char code)
        {
            switch (code)
            {
                case 'E': return IngEspresso;
                case 'M': return IngMilk;
                case 'F': return IngFoam;
                case 'S': return IngChocolate;
                case 'K': return IngCaramel;
                case 'G': return IngMatcha;
                case 'B': return IngBerry;
                default: return null;
            }
        }

        static Sprite Get(string name)
        {
            return Resources.Load<Sprite>("Art/" + name);
        }
    }
}
