using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class GuestTile : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform content;
        [SerializeField] Image portrait;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text rankLabel;
        [SerializeField] Image progress;
        [SerializeField] GameObject progressTrack;
        [SerializeField] GameObject collection;
        [SerializeField] Image collectionIcon;
        [SerializeField] TMP_Text collectionCount;
        [SerializeField] GameObject lockGroup;
        [SerializeField] TMP_Text stars;
        [SerializeField] GameObject collector;
        [SerializeField] GameObject newRibbon;
        [SerializeField] Clicker click;

        public void Bind(int index, Action<int> detail, Action<string> toast, bool isNew, float delay)
        {
            StopAllCoroutines();
            var def = MetaService.Data.Guests[index];
            var value = MetaService.GuestProgress(index);
            var levels = MetaService.Data.Friendship;
            bool open = MetaService.IsUnlocked(index);
            bool best = value.level == levels.Length - 1;
            portrait.sprite = Sprites.Wait[index];
            portrait.color = open ? Color.white : new Color(0f, 0f, 0f, 0.85f);
            nameLabel.text = open ? def.Name : Strings.GuestLocked;
            rankLabel.gameObject.SetActive(open);
            rankLabel.text = levels[value.level].Title;
            progressTrack.SetActive(open);
            float friendship = MetaService.FriendshipProgress(value, out _, out _);
            Ui.SetProgressFill(progress, friendship, best ? Palette.Gold : Palette.Accent);
            lockGroup.SetActive(!open);
            stars.text = def.UnlockStars.ToString();
            int found = MetaService.CountCards(value.cards);
            collector.SetActive(open && found == def.Items.Length);
            collection.SetActive(open);
            collectionCount.text = $"{found} / {def.Items.Length}";
            collectionCount.color = found > 0 ? Palette.Text : Palette.TextSoft;
            collectionIcon.color = found > 0 ? Color.white : new Color(1f, 1f, 1f, 0.52f);
            click.Handler = open ? (Action)(() => detail(index)) : () =>
            {
                AudioManager.I?.Play(Synth.Denied);
                Haptics.Pulse(10);
                toast(Strings.GuestLockedToast(def.UnlockStars, def.Name));
                if (group.alpha >= 1f) StartCoroutine(Shake());
            };
            newRibbon.SetActive(isNew);
            StartCoroutine(Enter(delay, isNew));
        }

        IEnumerator Enter(float delay, bool isNew)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            content.anchoredPosition = Vector2.down * 28f;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                float u = Tweens.OutQuad(t / 0.25f);
                content.anchoredPosition = Vector2.down * 28f * (1f - u);
                group.alpha = u;
                yield return null;
            }
            content.anchoredPosition = Vector2.zero;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            if (!isNew) yield break;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                content.anchoredPosition = Vector2.up * Mathf.Sin(Mathf.PI * t / 0.3f) * 24f;
                yield return null;
            }
            content.anchoredPosition = Vector2.zero;
            yield return new WaitForSecondsRealtime(1.7f);
            newRibbon.SetActive(false);
        }

        IEnumerator Shake()
        {
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                content.anchoredPosition = Vector2.right * 8f * Mathf.Sin(6f * Mathf.PI * t / 0.25f);
                yield return null;
            }
            content.anchoredPosition = Vector2.zero;
        }
    }
}
