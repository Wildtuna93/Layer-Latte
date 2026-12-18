using System.Collections.Generic;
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
            int guests = board.DrinkIds.Length;
            for (int i = 0; i < guestSlots.Length; i++)
            {
                if (guestSlots[i] == null) continue;
                guestSlots[i].gameObject.SetActive(i < guests);
                if (i >= guests) continue;
                var card = Spawn(guestPrefab, guestSlots[i]);
                int guestIndex = (level.Id - 1 + i) % 6;
                card.Present(guestIndex, board.DrinkIds[i], board.Recipe[i], i * 0.7f);
                card.Refresh(0, false);
                var cup = Spawn(cupPrefab, guestSlots[i]);
                cup.Index = i;
                cup.Prepare();
                cup.ShowCup(board.Recipe[i], 0, board.Recipe[i].Length >= 5);
            }
            int jugs = board.Jugs.Count;
            for (int i = 0; i < jugSlots.Length; i++)
            {
                if (jugSlots[i] == null) continue;
                jugSlots[i].gameObject.SetActive(i < jugs);
                if (i >= jugs) continue;
                var jug = Spawn(jugPrefab, jugSlots[i]);
                jug.Index = i;
                jug.Prepare();
                jug.ShowJug(board.Jugs[i], board.Capacity);
            }
        }

        public void Clear()
        {
            Sweep(guestSlots);
            Sweep(jugSlots);
            if (spawned != null)
            {
                for (int i = 0; i < spawned.Count; i++)
                    if (spawned[i] != null) DestroyImmediate(spawned[i]);
                spawned.Clear();
            }
            Activate(guestSlots);
            Activate(jugSlots);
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

        static void Sweep(RectTransform[] slots)
        {
            if (slots == null) return;
            for (int s = 0; s < slots.Length; s++)
            {
                if (slots[s] == null) continue;
                for (int i = slots[s].childCount - 1; i >= 0; i--)
                {
                    var child = slots[s].GetChild(i).gameObject;
                    if ((child.hideFlags & HideFlags.DontSave) != 0) DestroyImmediate(child);
                }
            }
        }

        static void Activate(RectTransform[] slots)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null) slots[i].gameObject.SetActive(true);
        }
    }
}
