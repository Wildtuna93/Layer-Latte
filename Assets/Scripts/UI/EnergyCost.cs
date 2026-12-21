using System.Collections;
using TMPro;
using UnityEngine;

namespace LayerLatte
{
    public sealed class EnergyCost : MonoBehaviour
    {
        [SerializeField] TMP_Text bolt;
        [SerializeField] TMP_Text amount;
        Vector2 normalPosition;

        void Awake() { normalPosition = ((RectTransform)transform).anchoredPosition; }
        void OnDisable() { ((RectTransform)transform).anchoredPosition = normalPosition; }

        public void Refresh(int cost)
        {
            amount.text = cost.ToString();
            bolt.color = amount.color = App.Save.energy < cost ? Palette.Danger : Palette.Text;
        }

        public void Denied()
        {
            StopAllCoroutines();
            StartCoroutine(Shake());
        }

        IEnumerator Shake()
        {
            var r = (RectTransform)transform;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                r.anchoredPosition = normalPosition + Vector2.right * Mathf.Sin(t / 0.3f * 6f * Mathf.PI) * 10f;
                yield return null;
            }
            r.anchoredPosition = normalPosition;
        }
    }
}
