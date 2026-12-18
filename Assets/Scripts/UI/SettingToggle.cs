using System;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class SettingToggle : MonoBehaviour
    {
        [SerializeField] Image track;
        [SerializeField] RectTransform thumb;
        [SerializeField] float onX = 84f;
        [SerializeField] float offX = 28f;
        [SerializeField] Color onColor = new Color(0.878f, 0.439f, 0.180f, 1f);
        [SerializeField] Color offColor = new Color(0.78f, 0.72f, 0.64f, 1f);

        bool state;
        Action<bool> changed;
        Clicker click;

        public void Bind(bool on, Action<bool> onChanged)
        {
            state = on;
            changed = onChanged;
            Apply();
            if (click == null) click = GetComponent<Clicker>();
            if (click != null) click.Handler = Toggle;
        }

        void Toggle()
        {
            state = !state;
            Apply();
            if (changed != null) changed(state);
        }

        void Apply()
        {
            if (track != null) track.color = state ? onColor : offColor;
            if (thumb == null) return;
            var position = thumb.anchoredPosition;
            position.x = state ? onX : offX;
            thumb.anchoredPosition = position;
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var trackTransform = transform.Find("Track");
            if (trackTransform != null)
            {
                track = trackTransform.GetComponent<Image>();
                var thumbTransform = trackTransform.Find("Thumb");
                if (thumbTransform != null) thumb = thumbTransform as RectTransform;
            }
            click = GetComponent<Clicker>();
            onColor = Palette.Caramel;
            offColor = new Color(0.78f, 0.72f, 0.64f, 1f);
        }
#endif
    }
}
