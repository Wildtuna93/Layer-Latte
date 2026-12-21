using System;
using UnityEngine;

namespace LayerLatte
{
    public sealed class CurrencyBar : MonoBehaviour
    {
        [SerializeField] CurrencyChip energy;
        [SerializeField] CurrencyChip coins;
        [SerializeField] CurrencyChip beans;
        float nextTick;
        Action<string> toast;
        public event Action Refreshed;

        public void Open(Action<string> notify)
        {
            toast = notify;
            energy.SetAction(ShowEnergy);
            Refresh();
        }

        public void Refresh()
        {
            MetaService.TickEnergy();
            var save = App.Save;
            string detail = save.energy == MetaService.Balance.EnergyMax
                ? string.Empty : Strings.EnergyNext(MetaService.EnergyTime());
            energy.SetValue(save.energy, detail, "/" + MetaService.Balance.EnergyMax);
            coins.SetValue(save.coins);
            beans.SetValue(save.beans);
            nextTick = Time.unscaledTime + 1f;
            Refreshed?.Invoke();
        }

        void Update()
        {
            if (toast != null && Time.unscaledTime >= nextTick) Refresh();
        }

        void ShowEnergy()
        {
            MetaService.TickEnergy();
            toast?.Invoke(App.Save.energy >= MetaService.Balance.EnergyMax
                ? Strings.EnergyToastFull : Strings.EnergyToastNext(MetaService.EnergyTime()));
        }
    }
}
