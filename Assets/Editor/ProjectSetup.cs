using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LayerLatte
{
    public static class ProjectSetup
    {
        public static void Configure()
        {
            PlayerSettings.companyName = "Tuna";
            PlayerSettings.productName = "Layer Latte";
            PlayerSettings.bundleVersion = "0.1";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.tuna.layerlatte");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.tuna.layerlatte");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            var settingsPath = "ProjectSettings/ProjectSettings.asset";
            if (File.Exists(settingsPath))
            {
                string text = File.ReadAllText(settingsPath);
                if (text.Contains("activeInputHandler:"))
                    text = Regex.Replace(text, "activeInputHandler: \\d+", "activeInputHandler: 2");
                else text = text.Replace("PlayerSettings:", "PlayerSettings:\n  activeInputHandler: 2");
                File.WriteAllText(settingsPath, text);
            }

            ImportArt();
            EnsureLiquidMaterial();
            EnsureTmpSettings();
            EnsureFont("Fredoka-SemiBold", "Fredoka SDF");
            EnsureFont("Nunito-Regular", "Nunito SDF");
            EnsureFont("Nunito-Bold", "Nunito Bold SDF");
            EnsureFont("MaterialSymbolsRounded", "Icons SDF");
            EnsureScene("Assets/Scenes/Boot.unity", typeof(BootController));
            EnsureScene("Assets/Scenes/Main.unity", typeof(MainController));
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Boot.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("Layer Latte project configured");
        }

        static void ImportArt()
        {
            if (!Directory.Exists("Assets/Resources/Art")) return;
            foreach (var file in Directory.GetFiles("Assets/Resources/Art", "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) continue;
                string name = Path.GetFileNameWithoutExtension(file);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                bool big = name == "bg_menu" || name == "bg_game" || name == "logo" || name == "icon";
                int size = big ? 2048 : 1024;
                importer.maxTextureSize = size;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = size;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                var ios = importer.GetPlatformTextureSettings("iPhone");
                ios.overridden = true;
                ios.maxTextureSize = size;
                ios.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(ios);
                if (name == "btn_primary" || name == "btn_secondary")
                    importer.spriteBorder = new Vector4(80f, 70f, 80f, 70f);
                else if (name == "ribbon_title")
                    importer.spriteBorder = new Vector4(130f, 40f, 130f, 48f);
                else if (name == "panel_popup")
                    importer.spriteBorder = new Vector4(72f, 72f, 72f, 72f);
                else importer.spriteBorder = Vector4.zero;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/icon.png");
            if (icon != null)
            {
                var icons = new[] { icon };
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, icons);
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS, icons);
            }
        }

        static void EnsureLiquidMaterial()
        {
            Directory.CreateDirectory("Assets/Resources");
            var shader = Shader.Find("LayerLatte/LiquidUI");
            if (shader == null)
            {
                Debug.LogWarning("Liquid shader was not found");
                return;
            }
            var existing = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Liquid.mat");
            if (existing != null) return;
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, "Assets/Resources/Liquid.mat");
        }

        static void EnsureFont(string source, string assetName)
        {
            string dest = "Assets/Resources/Fonts/" + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dest) != null) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/" + source + ".ttf");
            if (font == null) font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/" + source + ".ttf");
            if (font == null)
            {
                Debug.LogWarning("Missing font " + source);
                return;
            }
            TMP_FontAsset asset;
            try
            {
                asset = TMP_FontAsset.CreateFontAsset(font);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Could not create font asset " + source + ": " + ex.Message);
                return;
            }
            if (asset == null) return;
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            AssetDatabase.CreateAsset(asset, dest);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            if (asset.atlasTextures != null)
            {
                foreach (var tex in asset.atlasTextures)
                    if (tex != null) AssetDatabase.AddObjectToAsset(tex, asset);
            }
        }

        static void EnsureTmpSettings()
        {
            const string path = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(path);
            if (settings == null)
            {
                Directory.CreateDirectory("Assets/TextMesh Pro/Resources");
                settings = ScriptableObject.CreateInstance<TMP_Settings>();
                typeof(TMP_Settings).GetMethod("SetAssetVersion", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(settings, null);
                AssetDatabase.CreateAsset(settings, path);
            }
            typeof(TMP_Settings).GetField("s_Instance", BindingFlags.Static | BindingFlags.NonPublic)
                ?.SetValue(null, settings);
        }

        static void EnsureScene(string path, System.Type root)
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 960f;
            camera.backgroundColor = new Color(0.953f, 0.902f, 0.839f);
            cameraGo.AddComponent<AudioListener>();
            var systems = new GameObject("EventSystem");
            systems.AddComponent<EventSystem>();
            systems.AddComponent<StandaloneInputModule>();
            var host = new GameObject(root.Name);
            host.AddComponent(root);
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
