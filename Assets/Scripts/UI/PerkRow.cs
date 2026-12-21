using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class PerkRow : MonoBehaviour
    {
        [SerializeField] TMP_Text icon;
        [SerializeField] Image coinArt;
        [SerializeField] TMP_Text caption;
        [SerializeField] TMP_Text state;
        [SerializeField] TMP_Text requirement;

        public void Bind(string symbol, string label, int rank, bool earned)
        {
            bool hasCoinArt = symbol == Icons.Coin && Sprites.CoinIcon != null && coinArt != null;
            icon.gameObject.SetActive(!hasCoinArt);
            icon.text = symbol;
            if (coinArt != null)
            {
                coinArt.gameObject.SetActive(hasCoinArt);
                coinArt.color = earned ? Color.white : Palette.BgBottom;
            }
            caption.text = label;
            caption.color = icon.color = earned ? Palette.Text : Palette.TextSoft;
            state.text = earned ? Icons.Check : Icons.Lock;
            state.color = earned ? Palette.Success : Palette.TextSoft;
            requirement.gameObject.SetActive(!earned);
            requirement.text = MetaService.Data.Friendship[rank].Title;
        }
    }
}
