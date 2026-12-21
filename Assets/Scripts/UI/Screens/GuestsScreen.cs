using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class GuestsScreen : MonoBehaviour
    {
        [SerializeField] Clicker backClick;
        [SerializeField] GuestPopup detail;
        [SerializeField] ScrollRect scroll;
        [SerializeField] TMP_Text count;
        [SerializeField] TMP_Text stars;
        [SerializeField] GuestTile[] tiles;

        public void Open(Action back, Action<string> toast)
        {
            backClick.Handler = back;
            detail.Hide();
            int totalStars = SaveService.TotalStars(App.Save);
            var fresh = MetaService.NewGuests(App.Save.guestsSeenStars, totalStars);
            count.text = Strings.GuestsCount(MetaService.UnlockedGuests().Count);
            stars.text = totalStars + " / 90";
            scroll.content.anchoredPosition = Vector2.zero;
            for (int i = 0; i < tiles.Length; i++) tiles[i].Bind(i, detail.Show, toast, fresh.Contains(i), 0.04f * i);
            MetaService.MarkGuestsSeen();
        }

        public bool CloseDetail()
        {
            if (!detail.Visible) return false;
            detail.Hide();
            return true;
        }
    }
}
