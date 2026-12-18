using System;
using System.Collections;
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

        public void Open(Action back, Action how, Action reset)
        {
            if (backClick != null) backClick.Handler = back;
            if (howClick != null) howClick.Handler = how;
            if (resetClick != null) resetClick.Handler = reset;
            if (toggles == null || toggles.Length < 4) return;
            toggles[0].Bind(App.Save.music, value => { App.Save.music = value; App.Persist(); AudioManager.I.ApplyMusic(); });
            toggles[1].Bind(App.Save.sounds, value => { App.Save.sounds = value; App.Persist(); });
            toggles[2].Bind(App.Save.vibration, value => { App.Save.vibration = value; App.Persist(); });
            toggles[3].Bind(App.Save.showMoves, value => { App.Save.showMoves = value; App.Persist(); });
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
            AddToggle(root, 0, Icons.Music, Strings.Music, App.Save.music, value => { App.Save.music = value; App.Persist(); AudioManager.I.ApplyMusic(); });
            AddToggle(root, 1, Icons.Volume, Strings.Sounds, App.Save.sounds, value => { App.Save.sounds = value; App.Persist(); });
            AddToggle(root, 2, Icons.Vibration, Strings.Vibration, App.Save.vibration, value => { App.Save.vibration = value; App.Persist(); });
            AddToggle(root, 3, Icons.Lightbulb, Strings.ShowMoves, App.Save.showMoves, value => { App.Save.showMoves = value; App.Persist(); });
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
            return root.gameObject.AddComponent<SettingsScreen>();
        }

        static void AddToggle(Transform parent, int index, string icon, string label, bool on, Action<bool> changed)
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
            bool state = on;
            var track = Ui.Image(rt, "Track", Art.Rounded(80, 40, 28, Color.white));
            track.type = Image.Type.Sliced;
            track.color = state ? Palette.Caramel : new Color(0.78f, 0.72f, 0.64f, 1f);
            var trk = track.rectTransform;
            trk.anchorMin = trk.anchorMax = new Vector2(1f, 0.5f);
            trk.pivot = new Vector2(1f, 0.5f);
            trk.sizeDelta = new Vector2(112f, 58f);
            trk.anchoredPosition = new Vector2(-36f, 0f);
            var thumb = Ui.Image(trk, "Thumb", Art.Circle(32, Color.white));
            thumb.type = Image.Type.Simple;
            thumb.color = Color.white;
            var th = thumb.rectTransform;
            th.anchorMin = th.anchorMax = new Vector2(0f, 0.5f);
            th.sizeDelta = new Vector2(44f, 44f);
            th.anchoredPosition = new Vector2(state ? 84f : 28f, 0f);
            var click = row.gameObject.AddComponent<Clicker>();
            click.Handler = () =>
            {
                state = !state;
                track.color = state ? Palette.Caramel : new Color(0.78f, 0.72f, 0.64f, 1f);
                th.anchoredPosition = new Vector2(state ? 84f : 28f, 0f);
                changed(state);
            };
        }
    }
}
