using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class SettingToggle : MonoBehaviour
    {
        [SerializeField] Image track;
        [SerializeField] RectTransform thumb;

        static readonly Color EnabledTrack = Palette.Hex("AC572D");
        static readonly Color DisabledTrack = Palette.Hex("66666C");

        bool state;
        Action<bool> changed;
        TMP_Text stateLabel;
        Image bean;

        public void Bind(bool on, Action<bool> onChanged, bool switchOnly = false)
        {
            state = on;
            changed = onChanged;
            if (stateLabel == null) StyleTrack();
            Apply();
            var click = GetComponent<Clicker>();
            if (switchOnly && track != null)
            {
                if (click != null) click.enabled = false;
                var row = GetComponent<Image>();
                if (row != null) row.raycastTarget = false;
                track.raycastTarget = true;
                click = track.GetComponent<Clicker>() ?? track.gameObject.AddComponent<Clicker>();
            }
            if (click != null) click.Handler = Toggle;
        }

        void StyleTrack()
        {
            if (track == null || thumb == null) return;
            track.sprite = Art.Rounded(64, 64, 32, Color.white);
            track.type = Image.Type.Sliced;
            track.pixelsPerUnitMultiplier = 1f;
            track.rectTransform.sizeDelta = new Vector2(148f, 64f);
            bean = thumb.GetComponent<Image>();
            if (bean != null) bean.preserveAspect = true;
            thumb.sizeDelta = new Vector2(44f, 44f);
            stateLabel = Ui.Text(track.transform, "", 25f, Color.white, Fonts.Bold, TextAlignmentOptions.Center);
            stateLabel.name = "Toggle state";
            var label = stateLabel.rectTransform;
            label.anchorMin = label.anchorMax = new Vector2(0f, 0.5f);
            label.sizeDelta = new Vector2(66f, 50f);
        }

        void Toggle()
        {
            state = !state;
            Apply();
            changed?.Invoke(state);
        }

        void Apply()
        {
            if (stateLabel == null) return;
            track.color = state ? EnabledTrack : DisabledTrack;
            thumb.anchoredPosition = new Vector2(state ? 115f : 33f, 0f);
            if (bean != null) bean.color = state ? Color.white : new Color(0.82f, 0.82f, 0.82f);
            stateLabel.text = state ? "ON" : "OFF";
            stateLabel.rectTransform.anchoredPosition = new Vector2(state ? 49f : 98f, 0f);
        }

        internal void SetArtwork(Image background, RectTransform handle)
        {
            track = background;
            thumb = handle;
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var trackTransform = transform.Find("Track");
            if (trackTransform != null)
            {
                track = trackTransform.GetComponent<Image>();
                thumb = trackTransform.Find("Thumb") as RectTransform;
            }
        }
#endif
    }
}
