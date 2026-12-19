using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] Clicker backClick;
        [SerializeField] Clicker howClick;
        [SerializeField] Clicker resetClick;
        [SerializeField] SettingToggle[] toggles;

        Slider musicSlider;
        Slider effectsSlider;
        bool savePending;
        float saveAt;

        public void Open(Action back, Action how, Action reset)
        {
            if (backClick != null) backClick.Handler = back;
            if (howClick != null) howClick.Handler = how;
            if (resetClick != null) resetClick.Handler = reset;
            if (toggles == null || toggles.Length < 4) return;

            if (musicSlider == null)
                musicSlider = CreateVolumeSlider(toggles[0].transform, "Music volume", value =>
                {
                    App.Save.audioVolumes.music = value;
                    VolumeChanged();
                });
            if (effectsSlider == null)
                effectsSlider = CreateVolumeSlider(toggles[1].transform, "Sounds volume", value =>
                {
                    App.Save.audioVolumes.effects = value;
                    VolumeChanged();
                });

            musicSlider.SetValueWithoutNotify(App.Save.audioVolumes.music);
            effectsSlider.SetValueWithoutNotify(App.Save.audioVolumes.effects);
            StyleVolume(musicSlider, App.Save.music);
            StyleVolume(effectsSlider, App.Save.sounds);

            toggles[0].Bind(App.Save.music, value =>
            {
                App.Save.music = value;
                StyleVolume(musicSlider, value);
                AudioManager.I?.ApplyMusic();
                PersistSettings();
            }, switchOnly: true);
            toggles[1].Bind(App.Save.sounds, value =>
            {
                App.Save.sounds = value;
                StyleVolume(effectsSlider, value);
                AudioManager.I?.ApplyVolumes();
                PersistSettings();
            }, switchOnly: true);
            toggles[2].Bind(App.Save.vibration, value => { App.Save.vibration = value; PersistSettings(); });
            toggles[3].Bind(App.Save.showMoves, value => { App.Save.showMoves = value; PersistSettings(); });
        }

        void VolumeChanged()
        {
            AudioManager.I?.ApplyVolumes();
            savePending = true;
            saveAt = Time.unscaledTime + 0.3f;
        }

        void Update()
        {
            if (savePending && Time.unscaledTime >= saveAt) PersistSettings();
        }

        void OnDisable()
        {
            if (savePending) PersistSettings();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && savePending) PersistSettings();
        }

        void PersistSettings()
        {
            App.Persist();
            savePending = false;
        }

        static Slider CreateVolumeSlider(Transform row, string label, Action<float> changed)
        {
            var hit = Ui.Image(row, label, null);
            hit.color = Color.clear;
            var bounds = hit.rectTransform;
            bounds.anchorMin = new Vector2(0.39f, 0.5f);
            bounds.anchorMax = new Vector2(1f, 0.5f);
            bounds.offsetMin = new Vector2(0f, -32f);
            bounds.offsetMax = new Vector2(-285f, 32f);

            var rail = Ui.Rect(bounds, "Rail");
            rail.anchorMin = new Vector2(0f, 0.5f);
            rail.anchorMax = new Vector2(1f, 0.5f);
            rail.offsetMin = new Vector2(16f, -8f);
            rail.offsetMax = new Vector2(-16f, 8f);
            var background = Ui.Image(rail, "Volume track", Art.Rounded(24, 16, 8, Color.white));
            background.color = Palette.Hex("BCAB9C");
            background.raycastTarget = false;
            var fill = Ui.Image(rail, "Volume fill", Art.Rounded(24, 16, 8, Color.white));
            fill.raycastTarget = false;

            var travel = Ui.Rect(bounds, "Handle travel");
            travel.anchorMin = new Vector2(0f, 0.5f);
            travel.anchorMax = new Vector2(1f, 0.5f);
            travel.offsetMin = new Vector2(16f, -18f);
            travel.offsetMax = new Vector2(-16f, 18f);
            var handle = Ui.Image(travel, "Volume handle", Art.Circle(36, Color.white));
            handle.type = Image.Type.Simple;
            handle.raycastTarget = false;
            var knob = handle.rectTransform;
            knob.pivot = new Vector2(0.5f, 0.5f);
            knob.anchorMax = new Vector2(0f, 1f);
            knob.anchorMin = Vector2.zero;
            knob.sizeDelta = new Vector2(36f, 0f);
            knob.anchoredPosition = Vector2.zero;
            var center = Ui.Image(knob, "Volume handle center", Art.Circle(21, Color.white));
            center.type = Image.Type.Simple;
            center.color = Palette.Panel;
            center.raycastTarget = false;
            center.rectTransform.anchorMin = center.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            center.rectTransform.sizeDelta = new Vector2(21f, 21f);

            var amount = Ui.Text(bounds, "", 31f, Palette.Text, Fonts.Bold, TextAlignmentOptions.MidlineRight);
            amount.name = "Volume percentage";
            amount.rectTransform.anchorMin = amount.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            amount.rectTransform.pivot = new Vector2(1f, 0.5f);
            amount.rectTransform.sizeDelta = new Vector2(80f, 52f);
            amount.rectTransform.anchoredPosition = new Vector2(88f, 0f);

            var slider = hit.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob;
            slider.onValueChanged.AddListener(value =>
            {
                amount.text = Mathf.RoundToInt(value * 100f) + "%";
                changed(value);
            });
            return slider;
        }

        static void StyleVolume(Slider slider, bool enabled)
        {
            slider.interactable = enabled;
            var fillColor = enabled ? Palette.Hex("AC572D") : Palette.Hex("8D8B8A");
            slider.fillRect.GetComponent<Image>().color = fillColor;
            slider.targetGraphic.color = fillColor;
            var amount = slider.GetComponentInChildren<TMP_Text>();
            amount.color = enabled ? Palette.Text : Palette.Hex("66666C");
            amount.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var rounds = new List<Clicker>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                var click = child.GetComponent<Clicker>();
                if (click == null) continue;
                if (child.name.EndsWith("Round")) rounds.Add(click);
                else if (child.name.StartsWith("How")) howClick = click;
                else if (child.name.StartsWith("Reset")) resetClick = click;
            }
            if (rounds.Count > 0) backClick = rounds[0];
            toggles = GetComponentsInChildren<SettingToggle>(true);
        }
#endif

        public static SettingsScreen Create(Transform parent, Action back, Action how, Action reset)
        {
            var root = Ui.Rect(parent, "Settings");
            Sprites.Backdrop(root, false);
            var backBtn = Ui.RoundButton(root, Icons.ArrowBack, 110f, back);
            Ui.TopLeft(backBtn, new Vector2(36f, 36f), new Vector2(110f, 110f));
            var title = Ui.Text(root, Strings.Settings, 64, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 110f);
            tr.anchoredPosition = new Vector2(0f, -40f);
            var settings = root.gameObject.AddComponent<SettingsScreen>();
            settings.toggles = new[]
            {
                AddToggle(root, 0, Icons.Music, Strings.Music),
                AddToggle(root, 1, Icons.Volume, Strings.Sounds),
                AddToggle(root, 2, Icons.Vibration, Strings.Vibration),
                AddToggle(root, 3, Icons.Lightbulb, Strings.ShowMoves)
            };
            var howBtn = Ui.Button(root, Strings.HowToPlay, new Vector2(720f, 150f), false, how);
            howBtn.anchorMin = howBtn.anchorMax = new Vector2(0.5f, 0.28f);
            var resetBtn = Ui.Button(root, Strings.ResetProgress, new Vector2(720f, 150f), false, reset);
            resetBtn.anchorMin = resetBtn.anchorMax = new Vector2(0.5f, 0.16f);
            var resetLabel = resetBtn.GetComponentInChildren<TMP_Text>();
            if (resetLabel != null) resetLabel.color = Palette.Danger;
            var version = Ui.Text(root, Strings.Version, 28, Palette.TextSoft, Fonts.Body, TextAlignmentOptions.Center);
            var vr = version.rectTransform;
            vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 0f);
            vr.sizeDelta = new Vector2(200f, 40f);
            vr.anchoredPosition = new Vector2(0f, 36f);
            settings.backClick = backBtn.GetComponent<Clicker>();
            settings.howClick = howBtn.GetComponent<Clicker>();
            settings.resetClick = resetBtn.GetComponent<Clicker>();
            settings.Open(back, how, reset);
            return settings;
        }

        static SettingToggle AddToggle(Transform parent, int index, string icon, string label)
        {
            var row = Ui.Image(parent, label, Sprites.Panel != null ? Sprites.Panel : Art.Rounded(32, 32, 24, Color.white));
            Ui.Card(row);
            var rt = row.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(960f, 140f);
            rt.anchoredPosition = new Vector2(0f, -200f - index * 160f);
            var ic = Ui.Text(rt, icon, 48, Palette.Text, Fonts.Icon, TextAlignmentOptions.Center);
            var ir = ic.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
            ir.sizeDelta = new Vector2(100f, 100f);
            ir.anchoredPosition = new Vector2(70f, 0f);
            var text = Ui.Text(rt, label, 40, Palette.Text, Fonts.Bold, TextAlignmentOptions.MidlineLeft);
            var tr = text.rectTransform;
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = new Vector2(140f, 0f);
            tr.offsetMax = new Vector2(-180f, 0f);
            var track = Ui.Image(rt, "Track", null);
            var trackRect = track.rectTransform;
            trackRect.anchorMin = trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.pivot = new Vector2(1f, 0.5f);
            trackRect.anchoredPosition = new Vector2(-36f, 0f);
            var thumb = Ui.Image(trackRect, "Thumb", Sprites.Bean ?? Art.Circle(44, Color.white));
            thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            row.gameObject.AddComponent<Clicker>();
            var toggle = row.gameObject.AddComponent<SettingToggle>();
            toggle.SetArtwork(track, thumb.rectTransform);
            return toggle;
        }
    }
}
