using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LayerLatte
{
    public static class Fonts
    {
        public static TMP_FontAsset Title;
        public static TMP_FontAsset Body;
        public static TMP_FontAsset Bold;
        public static TMP_FontAsset Icon;
        public static Material LiquidMaterial;

        public static void Load()
        {
            if (Title != null) return;
            Title = Resources.Load<TMP_FontAsset>("Fonts/Fredoka SDF") ?? Make("Fonts/Fredoka-SemiBold");
            Body = Resources.Load<TMP_FontAsset>("Fonts/Nunito SDF") ?? Make("Fonts/Nunito-Regular");
            Bold = Resources.Load<TMP_FontAsset>("Fonts/Nunito Bold SDF") ?? Make("Fonts/Nunito-Bold");
            Icon = Resources.Load<TMP_FontAsset>("Fonts/Icons SDF") ?? Make("Fonts/MaterialSymbolsRounded");
            LiquidMaterial = Resources.Load<Material>("Liquid");
        }

        static TMP_FontAsset Make(string path)
        {
            var font = Resources.Load<Font>(path);
            if (font == null) return null;
            var asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset != null)
            {
                asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            }
            return asset;
        }
    }

    public class Clicker : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Handler;
        public bool Interactable = true;
        Vector3 baseScale = Vector3.one;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable) return;
            baseScale = transform.localScale;
            transform.localScale = baseScale * 0.94f;
            AudioManager.I.Click();
            Haptics.Pulse(10);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            StopAllCoroutines();
            StartCoroutine(Tweens.Scale(transform, baseScale.x, Tweens.PressUp, true, Tweens.OutBack));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Interactable && Handler != null) Handler();
        }
    }

    public static class Ui
    {
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = Color.white;
            return image;
        }

        public static TMP_Text Text(Transform parent, string value, float size, Color color, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var rt = Rect(parent, "Text");
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            if (font != null) text.font = font;
            else if (Fonts.Body != null) text.font = Fonts.Body;
            if (font == Fonts.Title || font == Fonts.Bold) text.fontStyle = FontStyles.Bold;
            return text;
        }

        public static RectTransform Button(Transform parent, string label, Vector2 size, bool primary, Action onClick)
        {
            var art = primary ? Sprites.BtnPrimary : Sprites.BtnSecondary;
            var image = Image(parent, label + " Button", art != null ? art : Art.Rounded(64, 64, 28, Color.white));
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            image.color = art != null ? Color.white : (primary ? Palette.Accent : Palette.Panel);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var text = Text(rt, label, 52, primary ? Color.white : Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            var click = image.gameObject.AddComponent<Clicker>();
            click.Handler = onClick;
            return rt;
        }

        public static RectTransform RoundButton(Transform parent, string icon, float size, Action onClick)
        {
            var image = Image(parent, icon + " Round", Sprites.BtnRound != null ? Sprites.BtnRound : Art.Circle(64, Color.white));
            var rt = image.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            image.color = Sprites.BtnRound != null ? Color.white : Palette.Panel;
            image.preserveAspect = Sprites.BtnRound != null;
            var text = Text(rt, icon, size * 0.42f, Palette.Text, Fonts.Icon, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            var click = image.gameObject.AddComponent<Clicker>();
            click.Handler = onClick;
            return rt;
        }

        public static void Card(Image image)
        {
            image.sprite = Sprites.Panel != null ? Sprites.Panel : Art.Rounded(64, 64, 32, Color.white);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = Sprites.Panel != null ? Color.white : Palette.Panel;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void TopLeft(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y);
            rt.sizeDelta = size;
        }

        public static Canvas BuildCanvas(string name)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 960f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Palette.BgTop;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 2000f;
            }
            if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();

            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 100f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            return canvas;
        }

        public static RectTransform SafeArea(Transform canvas)
        {
            var rt = Rect(canvas, "Safe");
            ApplySafe(rt);
            return rt;
        }

        public static void ApplySafe(RectTransform rt)
        {
            Rect sa = Screen.safeArea;
            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
