using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LayerLatte
{
    public class HowToScreen : MonoBehaviour
    {
        int page;
        [SerializeField] TMP_Text body;
        [SerializeField] TMP_Text dots;
        [SerializeField] Clicker closeClick;
        [SerializeField] Clicker leftClick;
        [SerializeField] Clicker rightClick;
        [SerializeField] Clicker gotClick;
        [SerializeField] VesselWidget demoCup;

        public void Open(Action close)
        {
            if (closeClick != null) closeClick.Handler = close;
            if (gotClick != null) gotClick.Handler = close;
            if (leftClick != null) leftClick.Handler = () => Step(-1);
            if (rightClick != null) rightClick.Handler = () => Step(1);
            if (body != null) Step(0);
            StopAllCoroutines();
            if (demoCup != null) StartCoroutine(Loop(demoCup));
        }

#if UNITY_EDITOR
        public void Cache()
        {
            var card = transform.Find("Card");
            if (card != null)
            {
                demoCup = card.GetComponentInChildren<VesselWidget>(true);
                for (int i = 0; i < card.childCount; i++)
                {
                    var child = card.GetChild(i);
                    if (child.name != "Text") continue;
                    body = child.GetComponent<TMP_Text>();
                }
            }
            var texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                if (texts[i].text.Contains("●") || texts[i].text.Contains("○")) dots = texts[i];
            var rounds = new List<Clicker>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                var click = child.GetComponent<Clicker>();
                if (click == null) continue;
                if (child.name.EndsWith("Round")) rounds.Add(click);
                else if (child.name.Contains("Got")) gotClick = click;
            }
            if (rounds.Count > 0) closeClick = rounds[0];
            if (rounds.Count > 1) leftClick = rounds[1];
            if (rounds.Count > 2) rightClick = rounds[2];
        }
#endif
        readonly string[] pages =
        {
            Strings.How1, Strings.How2, Strings.How3, Strings.How4
        };

        public static HowToScreen Create(Transform parent, Action close)
        {
            var root = Ui.Rect(parent, "How");
            var screen = root.gameObject.AddComponent<HowToScreen>();
            Sprites.Backdrop(root, false);
            var x = Ui.RoundButton(root, Icons.Close, 110f, close);
            Ui.TopLeft(x, new Vector2(36f, 36f), new Vector2(110f, 110f));
            var title = Ui.Text(root, Strings.HowToPlay, 64, Palette.Text, Fonts.Title, TextAlignmentOptions.Center);
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 100f);
            tr.anchoredPosition = new Vector2(0f, -48f);
            var card = Ui.Image(root, "Card", Sprites.Panel != null ? Sprites.Panel : Art.Rounded(48, 48, 32, Color.white));
            Ui.Card(card);
            var cr = card.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.58f);
            cr.sizeDelta = new Vector2(900f, 780f);
            var demo = VesselWidget.Create(cr, true, new Vector2(220f, 320f));
            demo.Root.anchoredPosition = new Vector2(0f, 80f);
            var recipe = App.Catalog.Recipes["latte"];
            demo.ShowCup(recipe, 2, false);
            screen.StartCoroutine(screen.Loop(demo));
            screen.body = Ui.Text(cr, screen.pages[0], 36, Palette.Text, Fonts.Body, TextAlignmentOptions.Center);
            var br = screen.body.rectTransform;
            br.anchorMin = new Vector2(0f, 0f);
            br.anchorMax = new Vector2(1f, 0.35f);
            br.offsetMin = new Vector2(32f, 24f);
            br.offsetMax = new Vector2(-32f, 0f);
            var left = Ui.RoundButton(root, Icons.ChevronLeft, 110f, () => screen.Step(-1));
            left.anchorMin = left.anchorMax = new Vector2(0.5f, 0.28f);
            left.anchoredPosition = new Vector2(-160f, 0f);
            var right = Ui.RoundButton(root, Icons.ChevronRight, 110f, () => screen.Step(1));
            right.anchorMin = right.anchorMax = new Vector2(0.5f, 0.28f);
            right.anchoredPosition = new Vector2(160f, 0f);
            screen.dots = Ui.Text(root, "● ○ ○ ○", 36, Palette.Text, Fonts.Body, TextAlignmentOptions.Center);
            var dr = screen.dots.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.28f);
            dr.sizeDelta = new Vector2(200f, 50f);
            var got = Ui.Button(root, Strings.GotIt, new Vector2(720f, 170f), true, close);
            got.anchorMin = got.anchorMax = new Vector2(0.5f, 0.12f);
            return screen;
        }

        void Step(int dir)
        {
            page = (page + dir + pages.Length) % pages.Length;
            body.text = pages[page];
            var marks = new string[pages.Length];
            for (int i = 0; i < marks.Length; i++) marks[i] = i == page ? "●" : "○";
            dots.text = string.Join(" ", marks);
        }

        IEnumerator Loop(VesselWidget cup)
        {
            var recipe = App.Catalog.Recipes["latte"];
            int filled = 1;
            while (true)
            {
                cup.Tick(Time.deltaTime);
                filled = filled % recipe.Length + 1;
                cup.ShowCup(recipe, filled, false);
                cup.Kick(8f);
                yield return new WaitForSeconds(0.7f);
            }
        }
    }
}
