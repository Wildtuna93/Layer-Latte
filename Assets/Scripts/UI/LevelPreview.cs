using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LayerLatte
{
    public class LevelPreview : MonoBehaviour
    {
        public int levelNumber = 1;

        [SerializeField] GuestCard guestPrefab;
        [SerializeField] VesselWidget cupPrefab;
        [SerializeField] VesselWidget jugPrefab;
        [SerializeField] RectTransform[] guestSlots;
        [SerializeField] RectTransform[] jugSlots;
        [SerializeField] GameScreen layoutSource;

        [System.NonSerialized] List<GameObject> spawned = new List<GameObject>();

        public void ShowLevel()
        {
            Clear();
            if (guestPrefab == null || cupPrefab == null || jugPrefab == null) return;
            if (Sprites.Wait == null || Sprites.Wait[0] == null) Sprites.Load();
            var catalog = LevelData.LoadFromResources();
            var level = catalog.Get(Mathf.Clamp(levelNumber, 1, 30));
            if (level == null) return;
            var board = BoardState.FromLevel(level, catalog);
            var guests = layoutSource != null ? layoutSource.PickGuestSlots(board.DrinkIds.Length)
                : GuestSlots.Take(board.DrinkIds.Length).ToArray();
            GameScreen.SetSpawnSlots(GuestSlots, guests);
            for (int i = 0; i < guests.Length; i++)
            {
                if (guests[i] == null) continue;
                var order = layoutSource != null ? layoutSource.CardMountFor(guests[i]) : guests[i];
                var card = Spawn(guestPrefab, order);
                int guestIndex = GameScreen.GuestForLevel(level.Id, i);
                card.Present(guestIndex, board.DrinkIds[i], board.Recipe[i], i * 0.7f);
                card.Refresh(0, false);
                var cup = Spawn(cupPrefab, guests[i]);
                cup.Index = i;
                cup.Prepare();
                cup.ShowCup(board.Recipe[i], 0, board.Recipe[i].Length >= 5);
            }
            var jugs = layoutSource != null ? layoutSource.PickJugSlots(board.Jugs.Count)
                : JugSlots.Take(board.Jugs.Count).ToArray();
            GameScreen.SetSpawnSlots(JugSlots, jugs);
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < jugs.Length; i++)
            {
                if (jugs[i] == null) continue;
                var jug = Spawn(jugPrefab, jugs[i]);
                jug.Index = i;
                jug.Prepare();
                jug.ShowJug(board.Jugs[i], board.Capacity);
            }
        }

        public void Clear()
        {
            Sweep(GuestSlots);
            Sweep(JugSlots);
            if (layoutSource != null) Sweep(GuestSlots.Select(layoutSource.CardMountFor));
            if (spawned != null)
            {
                for (int i = 0; i < spawned.Count; i++)
                    if (spawned[i] != null) DestroyImmediate(spawned[i]);
                spawned.Clear();
            }
            Activate(GuestSlots);
            Activate(JugSlots);
        }

        T Spawn<T>(T prefab, RectTransform slot) where T : Component
        {
            var instance = Instantiate(prefab, slot);
            instance.gameObject.hideFlags = HideFlags.DontSave;
            var children = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++) children[i].gameObject.hideFlags = HideFlags.DontSave;
            if (spawned == null) spawned = new List<GameObject>();
            spawned.Add(instance.gameObject);
            return instance;
        }

        IEnumerable<RectTransform> GuestSlots => layoutSource != null ? layoutSource.AllGuestSlots()
            : guestSlots ?? System.Array.Empty<RectTransform>();

        IEnumerable<RectTransform> JugSlots => layoutSource != null ? layoutSource.AllJugSlots()
            : jugSlots ?? System.Array.Empty<RectTransform>();

        static void Sweep(IEnumerable<RectTransform> slots)
        {
            foreach (var slot in slots)
            {
                if (slot == null) continue;
                for (int i = slot.childCount - 1; i >= 0; i--)
                {
                    var child = slot.GetChild(i).gameObject;
                    if ((child.hideFlags & HideFlags.DontSave) != 0) DestroyImmediate(child);
                }
            }
        }

        static void Activate(IEnumerable<RectTransform> slots)
        {
            foreach (var slot in slots)
                if (slot != null) slot.gameObject.SetActive(true);
        }
    }
}
