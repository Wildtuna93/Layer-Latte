using System;
using UnityEngine;

namespace LayerLatte
{
    public sealed class EnergyPopup : MonoBehaviour
    {
        [SerializeField] Popup popup;
        float nextTick;
        int cost;
        Action dismissed;

        public bool Visible => popup.Visible;

        public void Open(int needed, Action closed = null, Action menu = null)
        {
            cost = needed;
            dismissed = closed;
            nextTick = 0f;
            var ok = new PopupButton { Label = Strings.Ok, Primary = true, Handler = Close };
            if (menu == null)
                popup.Show(Strings.NotEnoughEnergy, "", Close, ok);
            else
                popup.Show(Strings.NotEnoughEnergy, "", Close, ok,
                    new PopupButton { Label = Strings.MainMenu, Handler = () => { popup.Hide(); menu(); } });
            AudioManager.I?.Play(Synth.Denied);
            Haptics.Pulse(10);
            Refresh();
        }

        public void Close()
        {
            popup.Hide();
            var onClose = dismissed;
            dismissed = null;
            onClose?.Invoke();
        }

        void Update()
        {
            if (Visible && Time.unscaledTime >= nextTick) Refresh();
        }

        void Refresh()
        {
            MetaService.TickEnergy();
            popup.SetBody(App.Save.energy >= cost ? Strings.EnoughEnergyNow
                : Strings.NeedEnergy(cost) + "\n" + Strings.NextEnergyIn(MetaService.EnergyTime()));
            nextTick = Time.unscaledTime + 1f;
        }
    }
}
