using System.Collections;
using TMPro;
using UnityEngine;

namespace LayerLatte
{
    public sealed class CurrencyChip : MonoBehaviour
    {
        [SerializeField] Clicker click;
        [SerializeField] TMP_Text amount;
        [SerializeField] TMP_Text detail;
        [SerializeField] float amountLiftWithDetail = 12f;
        [SerializeField] RectTransform icon;
        [SerializeField] TMP_Text iconText;
        int displayed;
        int target;
        bool shown;
        string suffix;
        Coroutine motion;

        public void SetAction(System.Action action)
        {
            if (click != null) click.Handler = action;
        }

        public void SetValue(int value, string next = "", string ending = "", bool animate = true)
        {
            if (detail != null)
            {
                bool hasDetail = !string.IsNullOrEmpty(next);
                detail.text = next;
                detail.gameObject.SetActive(hasDetail);
                var position = amount.rectTransform.anchoredPosition;
                position.y = hasDetail ? amountLiftWithDetail : 0f;
                amount.rectTransform.anchoredPosition = position;
            }
            if (shown && target == value && suffix == ending) return;
            suffix = ending;
            target = value;
            if (motion != null) { StopCoroutine(motion); motion = null; }
            if (!shown || !animate || !isActiveAndEnabled)
            {
                Write(value);
                if (icon != null) icon.localScale = Vector3.one;
                shown = true;
                return;
            }
            motion = StartCoroutine(Animate(displayed, value));
        }

        void Write(int n)
        {
            displayed = n;
            amount.text = n + suffix;
        }

        IEnumerator Animate(int from, int to)
        {
            bool spend = to < from;
            if (!spend && to > from) AudioManager.I?.Play(Synth.Coin, 0.45f);
            float duration = spend ? 0.35f : 0.4f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                Write(Mathf.RoundToInt(Mathf.Lerp(from, to, Tweens.OutQuad(t / duration))));
                if (icon != null)
                {
                    float bump = t < 0.25f ? Mathf.Sin(Mathf.PI * t / 0.25f) : 0f;
                    icon.localScale = Vector3.one * (1f + 0.15f * bump);
                }
                if (spend && iconText != null)
                    iconText.color = Mathf.FloorToInt(t / 0.07f) % 2 == 0 ? Color.white : Palette.Accent;
                yield return null;
            }
            Finish();
        }

        void Finish()
        {
            if (shown) Write(target);
            if (icon != null) icon.localScale = Vector3.one;
            if (iconText != null) iconText.color = Palette.Accent;
            motion = null;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            Finish();
        }
    }
}
