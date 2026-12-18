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
        public static Sprite Ribbon;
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
        public static Sprite WinCups;
        public static Sprite LoseSpill;
        public static Sprite Machine;
        public static readonly Sprite[] Wait = new Sprite[6];
        public static readonly Sprite[] Happy = new Sprite[6];

        public static void Load()
        {
            if (BgMenu != null) return;
            Logo = Get("logo");
            BgMenu = Get("bg_menu");
            BgGame = Get("bg_game");
            BtnPrimary = Get("btn_primary");
            BtnSecondary = Get("btn_secondary");
            BtnRound = Get("btn_round");
            Ribbon = Get("ribbon_title");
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
            WinCups = Get("win_cups");
            LoseSpill = Get("lose_spill");
            Machine = Get("deco_machine");
            string[] names = { "emma", "jack", "rose", "leo", "maya", "oliver" };
            for (int i = 0; i < names.Length; i++)
            {
                Wait[i] = Get("guest_" + names[i] + "_wait");
                Happy[i] = Get("guest_" + names[i] + "_happy");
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

        static Sprite Get(string name)
        {
            return Resources.Load<Sprite>("Art/" + name);
        }
    }
}
