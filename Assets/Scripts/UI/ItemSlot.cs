using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public sealed class ItemSlot : MonoBehaviour
    {
        [SerializeField] Image face;
        [SerializeField] Image art;
        [SerializeField] TMP_Text symbol;
        [SerializeField] TMP_Text nameLabel;

        public void Bind(int guest, int item, bool owned)
        {
            var definition = MetaService.Data.Guests[guest].Items[item];
            var sprite = owned ? Sprites.GuestItems[guest][item] : null;
            face.color = owned ? Color.white : Palette.Velvet;
            art.sprite = sprite;
            art.gameObject.SetActive(sprite != null);
            symbol.gameObject.SetActive(sprite == null);
            symbol.font = owned ? Fonts.Icon : Fonts.Title;
            symbol.color = owned ? Palette.Text : Palette.Panel;
            symbol.text = owned ? definition.Icon.ToString() : "?";
            nameLabel.text = owned ? definition.Name : string.Empty;
            nameLabel.color = Palette.Text;
            nameLabel.gameObject.SetActive(owned);
        }
    }
}
