using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class LevelChip : MonoBehaviour
    {
        public int id = 1;
        public Clicker Click;

        [SerializeField] Image plate;
        [SerializeField] TMP_Text label;
        [SerializeField] Image[] stars;
        [SerializeField] TMP_Text hardLabel;
        [SerializeField] Sprite lockedSprite;
        [SerializeField] Sprite openSprite;
        [SerializeField] Sprite doneSprite;
        [SerializeField] Sprite starOn;
        [SerializeField] Sprite starOff;

        public void Apply(bool locked, int starCount, bool hard)
        {
            if (plate != null)
            {
                if (locked && lockedSprite != null) plate.sprite = lockedSprite;
                else if (!locked && starCount > 0 && doneSprite != null) plate.sprite = doneSprite;
                else if (!locked && openSprite != null) plate.sprite = openSprite;
            }
            if (label != null)
            {
                label.text = locked ? Icons.Lock : id.ToString();
                label.font = locked ? Fonts.Icon : Fonts.Title;
                label.fontSize = locked ? 48f : 56f;
            }
            if (stars != null)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (stars[i] == null) continue;
                    stars[i].gameObject.SetActive(!locked && starCount > 0);
                    if (i < starCount && starOn != null) stars[i].sprite = starOn;
                    else if (starOff != null) stars[i].sprite = starOff;
                }
            }
            if (hardLabel != null) hardLabel.gameObject.SetActive(hard && !locked);
            if (Click != null) Click.Interactable = true;
        }

#if UNITY_EDITOR
        public void Cache(int levelId)
        {
            id = levelId;
            plate = GetComponent<Image>();
            Click = GetComponent<Clicker>();
            if (Sprites.LevelOpen == null) Sprites.Load();
            lockedSprite = Sprites.LevelLocked;
            openSprite = Sprites.LevelOpen;
            doneSprite = Sprites.LevelDone;
            starOn = Sprites.StarFull;
            starOff = Sprites.StarEmpty;
            var texts = GetComponentsInChildren<TMP_Text>(true);
            var starList = new List<Image>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == "Star") starList.Add(child.GetComponent<Image>());
            }
            stars = starList.ToArray();
            label = null;
            hardLabel = null;
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].transform.IsChildOf(transform) && texts[i].transform.parent != transform && texts[i].transform.parent.name == "Star")
                    continue;
                if (texts[i].fontSize < 30f) hardLabel = texts[i];
                else if (label == null) label = texts[i];
            }
        }
#endif
    }
}
