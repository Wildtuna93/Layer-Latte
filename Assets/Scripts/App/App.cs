using UnityEngine;

namespace LayerLatte
{
    public static class App
    {
        public static SaveData Save;
        public static Catalog Catalog;
        public static int PendingLevel;
        public static bool ResumePending;
        public static int CelebrateLevel;
        public static string HowReturn = "menu";

        public static readonly string[] MissingAssets =
        {
            "music.mp3", "button.mp3"
        };

        public static void Bootstrap()
        {
            if (Save == null) Save = SaveService.Load();
            Fonts.Load();
            Sprites.Load();
            Synth.Build();
            AudioManager.Ensure();
            if (Catalog == null) Catalog = LevelData.LoadFromResources();
            Immersive.Apply();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        public static bool FirstLaunch()
        {
            return !Save.tutorialDone && Save.maxUnlockedLevel <= 1 && Save.current == null && SaveService.Completed(Save) == 0;
        }

        public static void Persist()
        {
            SaveService.Write(Save);
        }
    }
}
