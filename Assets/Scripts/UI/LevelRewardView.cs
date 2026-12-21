using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class LevelRewardView : MonoBehaviour
    {
        [SerializeField] RewardAmount amount;
        [SerializeField] RectTransform[] faces;
        [SerializeField] Image[] portraits;
        [SerializeField] TMP_Text[] friendship;
        [SerializeField] Image newGuest;
        [SerializeField] CanvasGroup[] groups;
        [SerializeField] CanvasGroup newGroup;

        Vector3[] facePositions;
        Vector3 newGuestPosition;

        void Awake()
        {
            facePositions = new Vector3[faces.Length];
            for (int i = 0; i < faces.Length; i++) facePositions[i] = faces[i].localPosition;
            newGuestPosition = newGuest.rectTransform.localPosition;
        }

        public void Show(LevelMetaReward reward, int stars)
        {
            StopAllCoroutines();
            float delay = 0.35f * stars;
            amount.Show(reward.Coins, delay, true);
            int visible = Mathf.Min(reward.Guests.Count, faces.Length);
            var centerOffset = (facePositions[1] - facePositions[0]) * ((faces.Length - visible) * 0.5f);
            for (int i = 0; i < faces.Length; i++)
            {
                bool on = i < visible;
                faces[i].gameObject.SetActive(on);
                if (!on) continue;
                var entry = reward.Guests[i];
                portraits[i].sprite = Sprites.Happy[entry.Guest];
                friendship[i].text = "+" + entry.Fp;
                groups[i].alpha = 0f;
                StartCoroutine(Reveal(faces[i], groups[i], facePositions[i] + centerOffset, i * 0.1f, Vector2.down * 30f, 0.25f));
            }
            newGuest.gameObject.SetActive(reward.NewGuests.Count > 0);
            if (reward.NewGuests.Count > 0)
            {
                newGuest.sprite = Sprites.Happy[reward.NewGuests[0]];
                newGroup.alpha = 0f;
                StartCoroutine(Reveal(newGuest.rectTransform, newGroup, newGuestPosition, 0.25f, Vector2.right * 100f, 0.4f));
                AudioManager.I?.Play(Synth.LevelUp);
                Haptics.Pulse(25);
            }
            StartCoroutine(Notify(reward, delay + 0.6f));
        }

        IEnumerator Notify(LevelMetaReward reward, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            foreach (var entry in reward.Guests)
            {
                if (entry.Level < 0) continue;
                MetaService.NotifyFriendship(entry.Guest, entry.Level);
                yield return new WaitForSecondsRealtime(1.2f);
            }
        }

        IEnumerator Reveal(RectTransform target, CanvasGroup group, Vector3 home, float delay, Vector2 offset, float duration)
        {
            target.localPosition = home + (Vector3)offset;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float u = t / duration;
                target.localPosition = home + (Vector3)offset * (1f - Tweens.OutBack(u));
                group.alpha = u;
                yield return null;
            }
            target.localPosition = home;
            group.alpha = 1f;
        }
    }
}
