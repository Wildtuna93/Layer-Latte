using UnityEngine;

namespace LayerLatte
{
    public static class Haptics
    {
        public static void Pulse(int milliseconds)
        {
            if (App.Save == null || !App.Save.vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                {
                    var vibrator = context.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdk = version.GetStatic<int>("SDK_INT");
                        if (sdk >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, 80))
                                vibrator.Call("vibrate", effect);
                        }
                        else vibrator.Call("vibrate", (long)milliseconds);
                    }
                }
            }
            catch (System.Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }

    public static class Immersive
    {
        public static void Apply()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                        using (var decor = window.Call<AndroidJavaObject>("getDecorView"))
                        {
                            int flags = 0x00000004 | 0x00000002 | 0x00001000 | 0x00000100 | 0x00000400 | 0x00000200;
                            decor.Call("setSystemUiVisibility", flags);
                        }
                    }));
                }
            }
            catch (System.Exception) { }
#endif
        }

        public static void Minimize()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call<bool>("moveTaskToBack", true);
#else
            Application.Quit();
#endif
        }
    }
}
