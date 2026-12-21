using System.Collections;
using TMPro;
using UnityEngine;

namespace LayerLatte
{
    public sealed class CoinFlyout : MonoBehaviour
    {
        [SerializeField] TMP_Text amount;
        [SerializeField] CanvasGroup group;

        public void Show(Vector3 point, int coins, Color color, float delay = 0f)
        {
            amount.text = "+" + coins;
            amount.color = color;
            transform.position = point;
            StartCoroutine(Rise(delay));
        }

        IEnumerator Rise(float delay)
        {
            group.alpha = 0f;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Vector3 from = transform.position;
            Vector3 up = transform.parent.TransformVector(new Vector3(0f, 160f, 0f));
            for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                float u = t / 1.1f;
                transform.position = from + up * Tweens.OutQuad(u);
                group.alpha = 1f - Mathf.InverseLerp(0.6f, 1f, u);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
