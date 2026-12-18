using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class PourDemo : MonoBehaviour
    {
        VesselWidget left;
        VesselWidget right;
        TMP_Text label;
        float worstError;
        int frames;
        float seconds;
        string note = "";

        public static void Begin(Transform parent)
        {
            if (parent == null) return;
            var existing = parent.Find("PourDemo");
            if (existing != null) Destroy(existing.gameObject);
            var root = Ui.Rect(parent, "PourDemo");
            root.SetAsLastSibling();
            root.gameObject.AddComponent<PourDemo>();
        }

        public static void TryFlag(Transform parent)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../pour_demo.flag"));
            if (!File.Exists(path)) return;
            try { File.Delete(path); } catch { }
            Begin(parent);
        }

        void Start()
        {
            var root = (RectTransform)transform;
            var bg = Ui.Image(root, "Bg", null);
            bg.color = new Color(0.93f, 0.86f, 0.76f, 1f);
            bg.raycastTarget = true;
            Ui.Stretch(bg.rectTransform);
            label = Ui.Text(root, "Pour demo", 40, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var lt = label.rectTransform;
            lt.anchorMin = lt.anchorMax = new Vector2(0.5f, 1f);
            lt.pivot = new Vector2(0.5f, 1f);
            lt.sizeDelta = new Vector2(900f, 80f);
            lt.anchoredPosition = new Vector2(0f, -48f);

            left = VesselWidget.Create(root, false, new Vector2(230f, 300f));
            Place(left, 0.28f);
            right = VesselWidget.Create(root, false, new Vector2(230f, 300f));
            Place(right, 0.72f);
            StartCoroutine(Run());
        }

        static void Place(VesselWidget widget, float x)
        {
            var rt = widget.Root;
            rt.anchorMin = rt.anchorMax = new Vector2(x, 0.22f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(230f, 300f);
            rt.anchoredPosition = Vector2.zero;
            widget.Home = Vector2.zero;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            frames++;
            seconds += dt;
            if (left != null) left.Tick(dt);
            if (right != null) right.Tick(dt);
            if (left != null) worstError = Mathf.Max(worstError, Mathf.Abs(left.VolumeError));
            if (right != null) worstError = Mathf.Max(worstError, Mathf.Abs(right.VolumeError));
        }

        IEnumerator Run()
        {
            char[] codes = { 'E', 'M', 'F', 'S', 'K', 'G', 'B' };
            var root = (RectTransform)transform;
            for (int i = 0; i < codes.Length; i++)
            {
                char code = codes[i];
                label.text = Name(code) + "  →  empty, left";
                right.SetBands(new[] { Band(code, 0.25f) });
                left.SetBands(VesselWidget.None);
                yield return PourAnimator.Play(right, left, right.CopyBands(), VesselWidget.None, VesselWidget.None, new[] { Band(code, 0.25f) }, code, false, root);
                var got = left.CopyBands();
                if (got.Length != 1 || got[0].Code != code) note += Name(code) + " empty mismatch\n";

                char pad = code == 'E' ? 'M' : 'E';
                label.text = Name(code) + "  →  partial, right";
                left.SetBands(new[] { Band(code, 0.25f) });
                right.SetBands(new[] { Band(pad, 0.25f) });
                var dstAfter = new[] { Band(pad, 0.25f), Band(code, 0.25f) };
                yield return PourAnimator.Play(left, right, left.CopyBands(), VesselWidget.None, right.CopyBands(), dstAfter, code, false, root);
                var stacked = right.CopyBands();
                if (stacked.Length != 2 || stacked[0].Code != pad || stacked[1].Code != code)
                    note += Name(code) + " layers mixed\n";
            }
            label.text = note.Length == 0 ? "Done" : note;
            WriteLog();
            yield return new WaitForSecondsRealtime(1.2f);
            if (this != null) Destroy(gameObject);
        }

        void WriteLog()
        {
            float fps = seconds > 0.01f ? frames / seconds : 0f;
            string text = "fps " + fps.ToString("0.0")
                + "\nframes " + frames
                + "\nseconds " + seconds.ToString("0.0")
                + "\nscreen " + Screen.width + "x" + Screen.height
                + "\nworstVolumeError " + worstError.ToString("0.0000")
                + "\n" + (note.Length == 0 ? "layers ok" : note);
            try
            {
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../pour_demo_log.txt")), text);
            }
            catch { }
        }

        static FillBand Band(char code, float height)
        {
            var look = Palette.Look(code);
            return new FillBand { Color = look.Base, Height = height, Code = code, Hidden = false };
        }

        static string Name(char code)
        {
            switch (code)
            {
                case 'E': return "Espresso";
                case 'M': return "Milk";
                case 'F': return "Foam";
                case 'S': return "Chocolate";
                case 'K': return "Caramel";
                case 'G': return "Matcha";
                default: return "Berry";
            }
        }
    }
}
