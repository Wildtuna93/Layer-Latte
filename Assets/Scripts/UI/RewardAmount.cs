using System.Collections;
using TMPro;
using UnityEngine;

namespace LayerLatte
{
    public sealed class RewardAmount : MonoBehaviour
    {
        [SerializeField] TMP_Text amount;
        [SerializeField] RectTransform icon;
        [SerializeField] RectTransform[] sparks;

        public void Show(int coins, float delay = 0f, bool count = false)
        {
            gameObject.SetActive(true);
            StopAllCoroutines();
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
            if (count) StartCoroutine(Count(coins, delay));
            else amount.text = "+" + coins;
        }

        IEnumerator Count(int coins, float delay)
        {
            amount.text = "+0";
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float nextSound = 0f;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                amount.text = "+" + Mathf.RoundToInt(coins * Tweens.OutQuad(t / 0.6f));
                if (coins > 0 && t >= nextSound)
                {
                    AudioManager.I?.Play(Synth.Coin, 0.4f);
                    nextSound += 0.08f;
                }
                yield return null;
            }
            amount.text = "+" + coins;
            if (coins == 0) yield break;
            foreach (var spark in sparks) spark.gameObject.SetActive(true);
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                float u = t / 0.35f;
                if (icon != null) icon.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(Mathf.PI * u));
                foreach (var spark in sparks) spark.localScale = Vector3.one * Mathf.Sin(Mathf.PI * u);
                yield return null;
            }
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
            if (icon != null) icon.localScale = Vector3.one;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            if (icon != null) icon.localScale = Vector3.one;
        }
    }
}
