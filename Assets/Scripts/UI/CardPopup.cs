using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class CardPopup : MonoBehaviour
    {
        [SerializeField] RectTransform card;
        [SerializeField] GameObject back;
        [SerializeField] GameObject front;
        [SerializeField] Clicker flip;
        [SerializeField] Clicker collect;
        [SerializeField] TMP_Text tap;
        [SerializeField] Image itemImage;
        [SerializeField] TMP_Text itemSymbol;
        [SerializeField] TMP_Text itemName;
        [SerializeField] Image portrait;
        [SerializeField] TMP_Text owner;
        [SerializeField] TMP_Text progress;
        [SerializeField] GameObject setComplete;
        [SerializeField] TMP_Text setLabel;
        [SerializeField] TMP_Text duplicateAmount;
        [SerializeField] RectTransform[] sparks;
        [SerializeField] Image setBean;

        List<CardReward> cards;
        int index;
        bool flipping;
        bool open;
        Action complete;

        public bool Visible => gameObject.activeSelf;

        public void Show(List<CardReward> rewards, Action finished)
        {
            cards = rewards;
            index = 0;
            complete = finished;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            flip.Handler = Flip;
            collect.Handler = Collect;
            Present();
        }

        void Present()
        {
            StopAllCoroutines();
            open = flipping = false;
            card.localScale = Vector3.one;
            card.localEulerAngles = Vector3.zero;
            back.SetActive(true);
            front.SetActive(false);
            tap.gameObject.SetActive(true);
            collect.gameObject.SetActive(false);
            StartCoroutine(Sway());
        }

        IEnumerator Sway()
        {
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
            {
                card.localEulerAngles = Vector3.forward * (4f * Mathf.Sin(t * 2f * Mathf.PI / 1.6f));
                yield return null;
            }
            Flip();
        }

        public void Back()
        {
            if (open) Collect();
            else Flip();
        }

        void Flip()
        {
            if (open || flipping) return;
            flipping = true;
            StopAllCoroutines();
            StartCoroutine(FlipAnimation());
        }

        IEnumerator FlipAnimation()
        {
            var reward = cards[index];
            AudioManager.I?.Play(Synth.CardFlip);
            Haptics.Pulse(10);
            tap.gameObject.SetActive(false);
            card.localEulerAngles = Vector3.zero;
            yield return Width(1f, 0f);
            back.SetActive(false);
            front.SetActive(true);
            BindFront(reward);
            yield return Width(0f, 1f);
            if (!reward.Duplicate) MetaService.NotifyFriendship(reward.Guest, reward.Level);
            yield return Tweens.Scale(card, 1.08f, 0.08f, true, Tweens.OutQuad);
            yield return Tweens.Scale(card, 1f, 0.12f, true, Tweens.OutBack);
            open = true;
            flipping = false;
            collect.gameObject.SetActive(true);
            if (reward.SetComplete)
            {
                Haptics.Pulse(45);
                AudioManager.I?.Play(Synth.Win);
                StartCoroutine(Burst());
            }
        }

        IEnumerator Width(float from, float to)
        {
            for (float t = 0f; t < 0.18f; t += Time.unscaledDeltaTime)
            {
                card.localScale = new Vector3(Mathf.Lerp(from, to, Tweens.OutQuad(t / 0.18f)), 1f, 1f);
                yield return null;
            }
            card.localScale = new Vector3(to, 1f, 1f);
        }

        void BindFront(CardReward reward)
        {
            portrait.gameObject.SetActive(!reward.Duplicate);
            owner.gameObject.SetActive(!reward.Duplicate);
            progress.gameObject.SetActive(!reward.Duplicate);
            duplicateAmount.gameObject.SetActive(reward.Duplicate);
            setComplete.SetActive(reward.SetComplete);
            foreach (var sparkle in sparks) sparkle.gameObject.SetActive(false);
            if (reward.Duplicate)
            {
                itemImage.rectTransform.sizeDelta = new Vector2(200f, 200f);
                SetArt(Sprites.CoinIcon, Icons.Coin, Palette.Caramel);
                itemName.text = Strings.Duplicate;
                duplicateAmount.text = "+" + MetaService.Balance.DuplicateCardCoins;
                return;
            }
            var guest = MetaService.Data.Guests[reward.Guest];
            var item = guest.Items[reward.Item];
            itemImage.rectTransform.sizeDelta = new Vector2(260f, 260f);
            SetArt(Sprites.GuestItems[reward.Guest][reward.Item], item.Icon.ToString(), Palette.Text);
            itemName.text = item.Name;
            portrait.sprite = Sprites.Wait[reward.Guest];
            owner.text = Strings.ItemOwner(guest.Name);
            progress.text = Strings.ItemProgress(reward.Owned);
            setLabel.text = Strings.SetComplete(MetaService.Balance.SetCompleteBeans);
            setBean.sprite = Sprites.GoldenBean ?? Sprites.Bean;
            setBean.color = Sprites.GoldenBean != null ? Color.white : Palette.Gold;
        }

        void SetArt(Sprite sprite, string icon, Color color)
        {
            itemImage.sprite = sprite;
            itemImage.gameObject.SetActive(sprite != null);
            itemSymbol.gameObject.SetActive(sprite == null);
            itemSymbol.text = icon;
            itemSymbol.color = color;
        }

        IEnumerator Burst()
        {
            foreach (var sparkle in sparks) sparkle.gameObject.SetActive(true);
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Sin(t / 0.5f * Mathf.PI);
                foreach (var sparkle in sparks) sparkle.localScale = Vector3.one * u;
                yield return null;
            }
            foreach (var sparkle in sparks) sparkle.gameObject.SetActive(false);
        }

        void Collect()
        {
            if (!open) return;
            index++;
            if (index < cards.Count) Present();
            else
            {
                gameObject.SetActive(false);
                var finished = complete;
                complete = null;
                finished?.Invoke();
            }
        }
    }
}
