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
            page = 0;
            StopAllCoroutines();
            if (body != null) Step(0);
            else if (demoCup != null) StartCoroutine(Loop(demoCup));
        }

        // Illustrations live in the scene under Card/Page 1..4 so they can be arranged by hand.
        // If no page objects exist, the old single demo cup is used.
        GameObject PageArt(int index)
        {
            var card = transform.Find("Card");
            if (card == null) return null;
            var art = card.Find("Page " + (index + 1));
            return art != null ? art.gameObject : null;
        }

        bool HasPageArt { get { return PageArt(0) != null; } }

        void ShowPageArt(int index)
        {
            if (!HasPageArt)
            {
                if (demoCup != null) StartCoroutine(Loop(demoCup));
                return;
            }
            if (demoCup != null) demoCup.gameObject.SetActive(false);
            for (int i = 0; i < pages.Length; i++)
            {
                var go = PageArt(i);
                if (go != null) go.SetActive(i == index);
            }
            var active = PageArt(index);
            if (active == null) return;
            if (index == 0) StartCoroutine(PageOrder(active.transform));
            else if (index == 1) StartCoroutine(PagePour(active.transform));
            else if (index == 2) StartCoroutine(PageJugToJug(active.transform));
            else StartCoroutine(PageStars(active.transform));
        }

        static T Find<T>(Transform root, string name) where T : Component
        {
            var t = root.Find(name);
            return t != null ? t.GetComponent<T>() : null;
        }

        static List<Portion> Stack(string codes)
        {
            var list = new List<Portion>();
            for (int i = 0; i < codes.Length; i++) list.Add(new Portion { Code = codes[i], Id = i, Revealed = true });
            return list;
        }

        IEnumerator Ticking(float seconds, params VesselWidget[] vessels)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        // Liquids wobble/settle every frame, same as on the game screen.
        void Update()
        {
            var art = PageArt(page);
            if (art == null || !art.activeInHierarchy) return;
            float dt = Time.unscaledDeltaTime;
            var vessels = art.GetComponentsInChildren<VesselWidget>();
            for (int i = 0; i < vessels.Length; i++) vessels[i].Tick(dt);
        }

        // Page 1: the guest's order card and the cup filling up layer by layer.
        IEnumerator PageOrder(Transform art)
        {
            var guest = art.GetComponentInChildren<GuestCard>(true);
            var cup = Find<VesselWidget>(art, "Cup");
            var recipe = App.Catalog.Recipes["latte"];
            if (guest != null) guest.Present(0, "latte", recipe, 0f);
            int filled = 0;
            while (true)
            {
                if (cup != null) { cup.ShowCup(recipe, filled, false); cup.Kick(6f); }
                if (guest != null) guest.Refresh(filled, filled >= recipe.Length);
                yield return Ticking(filled >= recipe.Length ? 1.4f : 0.8f, cup);
                filled = filled >= recipe.Length ? 0 : filled + 1;
                if (filled == 0 && guest != null) guest.Present(0, "latte", recipe, 0f);
            }
        }

        // Page 2: tap a jug, then a glass - the same pour animation as in the game.
        IEnumerator PagePour(Transform art)
        {
            var jug = Find<VesselWidget>(art, "Jug");
            var cup = Find<VesselWidget>(art, "Cup");
            if (jug == null || cup == null) yield break;
            var recipe = App.Catalog.Recipes["latte"];
            jug.Home = jug.Root.anchoredPosition;
            cup.Home = cup.Root.anchoredPosition;
            while (true)
            {
                jug.ShowJug(Stack("M"), 4);
                cup.ShowCup(recipe, 1, false);
                yield return Ticking(0.7f);
                jug.SetSelected(true);
                yield return Ticking(0.5f);
                var srcBefore = jug.CopyBands();
                var dstBefore = cup.CopyBands();
                yield return PourAnimator.Play(jug, cup, srcBefore, VesselWidget.None, dstBefore, VesselWidget.CupBands(recipe, 2), 'M', false, (RectTransform)art);
                jug.SetSelected(false);
                yield return Ticking(1.4f);
            }
        }

        // Page 3: pour between jugs onto the same ingredient.
        IEnumerator PageJugToJug(Transform art)
        {
            var from = Find<VesselWidget>(art, "Jug A");
            var to = Find<VesselWidget>(art, "Jug B");
            if (from == null || to == null) yield break;
            from.Home = from.Root.anchoredPosition;
            to.Home = to.Root.anchoredPosition;
            while (true)
            {
                from.ShowJug(Stack("ME"), 4);
                to.ShowJug(Stack("SE"), 4);
                yield return Ticking(0.7f);
                from.SetSelected(true);
                yield return Ticking(0.5f);
                var srcBefore = from.CopyBands();
                var dstBefore = to.CopyBands();
                yield return PourAnimator.Play(from, to, srcBefore, VesselWidget.JugBands(Stack("M"), 4), dstBefore, VesselWidget.JugBands(Stack("SEE"), 4), 'E', false, (RectTransform)art);
                from.SetSelected(false);
                yield return Ticking(1.4f);
            }
        }

        // Page 4: serve everyone - stars pop in.
        IEnumerator PageStars(Transform art)
        {
            var cup = Find<VesselWidget>(art, "Cup");
            var stars = new List<RectTransform>();
            for (int i = 0; i < art.childCount; i++) if (art.GetChild(i).name.StartsWith("Star")) stars.Add((RectTransform)art.GetChild(i));
            var recipe = App.Catalog.Recipes["latte"];
            while (true)
            {
                if (cup != null) cup.ShowCup(recipe, recipe.Length, false);
                for (int i = 0; i < stars.Count; i++) stars[i].localScale = Vector3.zero;
                yield return Ticking(0.4f, cup);
                for (int i = 0; i < stars.Count; i++)
                {
                    float t = 0f;
                    while (t < 0.3f)
                    {
                        t += Time.unscaledDeltaTime;
                        float s = Tweens.OutBack(Mathf.Clamp01(t / 0.3f));
                        stars[i].localScale = new Vector3(s, s, 1f);
                        yield return null;
                    }
                }
                yield return Ticking(1.6f, cup);
            }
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
            StopAllCoroutines();
            ShowPageArt(page);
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
