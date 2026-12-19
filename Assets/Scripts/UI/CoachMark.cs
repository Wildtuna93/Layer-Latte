using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class CoachMark : MonoBehaviour
    {
        [SerializeField] Image[] shades;
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text label;
        Action onClose;
        bool blockOutside;

        public static CoachMark Create(Transform parent)
        {
            var root = Ui.Rect(parent, "Coach");
            var mark = root.gameObject.AddComponent<CoachMark>();
            mark.shades = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                mark.shades[i] = Ui.Image(root, "Shade" + i, Art.Rounded(4, 4, 0, Color.white));
                mark.shades[i].color = new Color(0f, 0f, 0f, 0.6f);
                mark.shades[i].gameObject.AddComponent<Clicker>();
            }
            var bubbleImage = Ui.Image(root, "Bubble", Art.Rounded(48, 48, 28, Color.white));
            mark.bubble = bubbleImage.rectTransform;
            mark.bubble.sizeDelta = new Vector2(760f, 220f);
            bubbleImage.color = Palette.Panel;
            bubbleImage.type = Image.Type.Sliced;
            mark.label = Ui.Text(mark.bubble, "", 34, Palette.Text, Fonts.Bold, TextAlignmentOptions.Center);
            Ui.Stretch(mark.label.rectTransform);
            mark.label.margin = new Vector4(28f, 16f, 28f, 16f);
            root.gameObject.SetActive(false);
            return mark;
        }

        public void Show(string text, RectTransform hole, bool tapAnywhere, Action closed)
        {
            onClose = closed;
            blockOutside = !tapAnywhere;
            label.text = text;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            foreach (var shade in shades)
            {
                if (shade.TryGetComponent<Clicker>(out var clicker))
                    clicker.Handler = ShadeTap;
                shade.gameObject.SetActive(true);
            }
            if (hole == null || tapAnywhere)
            {
                CoverAll();
                bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.28f);
                bubble.anchoredPosition = Vector2.zero;
                return;
            }
            Vector3[] corners = new Vector3[4];
            hole.GetWorldCorners(corners);
            for (int i = 0; i < 4; i++) corners[i] = transform.InverseTransformPoint(corners[i]);
            float x0 = corners[0].x - 12f;
            float y0 = corners[0].y - 12f;
            float x1 = corners[2].x + 12f;
            float y1 = corners[2].y + 12f;
            var rect = (RectTransform)transform;
            float width = rect.rect.width;
            float height = rect.rect.height;
            float left = x0 + width * 0.5f;
            float right = width * 0.5f - x1;
            float bottom = y0 + height * 0.5f;
            float top = height * 0.5f - y1;
            Place(shades[0].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, bottom), new Vector2(0f, 0f));
            shades[0].rectTransform.anchorMin = Vector2.zero;
            shades[0].rectTransform.anchorMax = new Vector2(1f, 0f);
            shades[0].rectTransform.offsetMin = Vector2.zero;
            shades[0].rectTransform.offsetMax = new Vector2(0f, bottom);
            shades[1].rectTransform.anchorMin = new Vector2(0f, 1f);
            shades[1].rectTransform.anchorMax = Vector2.one;
            shades[1].rectTransform.offsetMin = new Vector2(0f, -top);
            shades[1].rectTransform.offsetMax = Vector2.zero;
            shades[2].rectTransform.anchorMin = new Vector2(0f, 0f);
            shades[2].rectTransform.anchorMax = new Vector2(0f, 1f);
            shades[2].rectTransform.offsetMin = new Vector2(0f, bottom);
            shades[2].rectTransform.offsetMax = new Vector2(left, -top);
            shades[3].rectTransform.anchorMin = new Vector2(1f, 0f);
            shades[3].rectTransform.anchorMax = Vector2.one;
            shades[3].rectTransform.offsetMin = new Vector2(-right, bottom);
            shades[3].rectTransform.offsetMax = new Vector2(0f, -top);
            bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
            float bubbleY = y0 - 140f;
            if (bubbleY < -height * 0.35f) bubbleY = y1 + 140f;
            bubble.anchoredPosition = new Vector2(0f, bubbleY);
        }

        void CoverAll()
        {
            for (int i = 0; i < shades.Length; i++)
            {
                shades[i].rectTransform.anchorMin = Vector2.zero;
                shades[i].rectTransform.anchorMax = Vector2.one;
                shades[i].rectTransform.offsetMin = Vector2.zero;
                shades[i].rectTransform.offsetMax = Vector2.zero;
                shades[i].gameObject.SetActive(i == 0);
            }
        }

        static void Place(RectTransform rt, Vector2 a, Vector2 b, Vector2 min, Vector2 max)
        {
            rt.anchorMin = a;
            rt.anchorMax = b;
            rt.offsetMin = min;
            rt.offsetMax = max;
        }

        void ShadeTap()
        {
            if (blockOutside) return;
            Hide();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            var closed = onClose;
            onClose = null;
            if (closed != null) closed();
        }

        public bool Visible { get { return gameObject.activeSelf; } }

#if UNITY_EDITOR
        public void Cache()
        {
            var list = new System.Collections.Generic.List<Image>();
            for (int i = 0; i < 4; i++)
            {
                var shade = transform.Find("Shade" + i);
                if (shade != null) list.Add(shade.GetComponent<Image>());
            }
            shades = list.ToArray();
            var bubbleTransform = transform.Find("Bubble");
            if (bubbleTransform == null) return;
            bubble = bubbleTransform as RectTransform;
            label = bubbleTransform.GetComponentInChildren<TMP_Text>(true);
        }
#endif
    }
}
