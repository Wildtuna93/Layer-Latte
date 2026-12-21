using UnityEngine;

namespace LayerLatte
{
    internal enum ServiceMode { None, Endless, Shift }

    public static class App
    {
        public static SaveData Save;
        public static Catalog Catalog;
        public static int PendingLevel;
        public static bool ResumePending;
        public static bool OpenLevels;
        public static bool OpenHow;
        internal static ServiceMode PendingServiceMode;
        public static int CelebrateLevel;
        public static string HowReturn = "menu";

        public static readonly string[] MissingAssets =
        {
            "button.mp3"
        };

        public static void Bootstrap()
        {
            if (Save == null) Save = SaveService.Load();
            MetaService.TickEnergy();
            Fonts.Load();
            Sprites.Load();
            Synth.Build();
            AudioManager.Ensure();
            if (Catalog == null) Catalog = LevelData.LoadFromResources();
            Immersive.Apply();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        public static int ContinueLevel()
        {
            if (Save != null && Save.current != null && Save.current.levelId >= 1)
                return Mathf.Clamp(Save.current.levelId, 1, 30);
            if (Save != null && Save.stars != null)
            {
                int n = Save.stars.Length < 30 ? Save.stars.Length : 30;
                for (int i = 0; i < n; i++)
                    if (Save.stars[i] <= 0) return i + 1;
            }
            return 30;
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
