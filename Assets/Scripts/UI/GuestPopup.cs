using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class GuestPopup : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform panel;
        [SerializeField] Clicker dimClick;
        [SerializeField] Clicker closeClick;
        [SerializeField] Image portrait;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text bio;
        [SerializeField] TMP_Text favorite;
        [SerializeField] TMP_Text rank;
        [SerializeField] TMP_Text fp;
        [SerializeField] Image bar;
        [SerializeField] PerkRow[] perks;
        [SerializeField] ItemSlot[] items;
        [SerializeField] TMP_Text served;

        public bool Visible => gameObject.activeSelf;

        public void Show(int index)
        {
            Bind(index, MetaService.GuestProgress(index));
            dimClick.Handler = Hide;
            closeClick.Handler = Hide;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            StopAllCoroutines();
            StartCoroutine(Enter());
        }

        void Bind(int index, GuestSave value)
        {
            var def = MetaService.Data.Guests[index];
            var levels = MetaService.Data.Friendship;
            bool best = value.level == levels.Length - 1;
            portrait.sprite = Sprites.Happy[index];
            nameLabel.text = def.Name;
            bio.text = def.Bio;
            favorite.text = Strings.Favorite(Strings.Drink(def.Favorite));
            rank.text = Strings.FriendshipRank(levels[value.level].Title);
            float progress = MetaService.FriendshipProgress(value, out int earned, out int needed);
            fp.text = best ? Strings.MaxLevel : Strings.FriendshipProgress(earned, needed, levels[value.level + 1].Title);
            Ui.SetProgressFill(bar, progress, best ? Palette.Gold : Palette.Accent);

            string[] symbols = { Icons.Coin, Icons.Bolt, Icons.Coin, Icons.Heart };
            string[] names = { Strings.PerkTip1, Strings.PerkPatience15, Strings.PerkTip3, Strings.PerkBest };
            for (int i = 0; i < perks.Length; i++) perks[i].Bind(symbols[i], names[i], i + 1, value.level > i);
            for (int i = 0; i < items.Length; i++) items[i].Bind(index, i, (value.cards & (1 << i)) != 0);
            served.text = Strings.ServedTimes(value.served);
        }

        IEnumerator Enter()
        {
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                float u = t / 0.25f;
                panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, Tweens.OutBack(u));
                group.alpha = u;
                yield return null;
            }
            panel.localScale = Vector3.one;
            group.alpha = 1f;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
