using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class ToastView : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] RectTransform friendshipHeart;
        Coroutine routine;

        public static ToastView Create(Transform parent)
        {
            var image = Ui.Image(parent, "Toast", Art.Rounded(64, 64, 40, Color.white));
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(860f, 110f);
            rt.anchoredPosition = new Vector2(0f, 80f);
            image.color = Palette.Text;
            image.type = Image.Type.Sliced;
            var view = image.gameObject.AddComponent<ToastView>();
            view.label = Ui.Text(rt, "", 34, Color.white, Fonts.Bold, TextAlignmentOptions.Center);
            Ui.Stretch(view.label.rectTransform);
            image.gameObject.SetActive(false);
            return view;
        }

        public void Show(string message) => Present(message, false);

        public void ShowFriendship(string message) => Present(message, true);

        void Present(string message, bool friendship)
        {
            if (label == null) return;
            if (friendshipHeart != null)
            {
                friendshipHeart.localScale = Vector3.one;
                friendshipHeart.gameObject.SetActive(friendship);
            }
            label.text = message;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Life());
        }

        IEnumerator Life()
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) yield break;
            group.alpha = 0f;
            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = t / 0.15f;
                yield return null;
            }
            if (friendshipHeart != null && friendshipHeart.gameObject.activeSelf)
            {
                for (t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
                {
                    float bump = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.55f));
                    friendshipHeart.localScale = Vector3.one * (1f + 0.25f * bump);
                    yield return null;
                }
            }
            else yield return new WaitForSecondsRealtime(1.6f);
            t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - t / 0.25f;
                yield return null;
            }
            gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        public void Cache()
        {
            label = GetComponentInChildren<TMP_Text>(true);
        }
#endif
    }
}
