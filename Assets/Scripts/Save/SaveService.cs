using System;
using System.Collections.Generic;
using UnityEngine;

namespace LayerLatte
{
    [Serializable]
    public class DrinkCount
    {
        public string id;
        public int n;
    }

    [Serializable]
    public class JugSave
    {
        public string codes;
        public string ids;
        public string revealed;
    }

    [Serializable]
    public class MoveSave
    {
        public int from;
        public int kind;
        public int to;
        public string code;
        public int portionId;
        public string portionIds;
        public string revealed;
        public int movesBefore;
    }

    [Serializable]
    public class Party
    {
        public int levelId;
        public int layoutRevision;
        public JugSave[] jugs;
        public int[] filled;
        public string[] poured;
        public int movesUsed;
        public bool hasMadeMove;
        public int undo;
        public int hint;
        public int extra;
        public int extraMoves;
        public int nextId;
        public MoveSave[] history;
    }

    [Serializable]
    public sealed class AudioVolumes
    {
        public float music = 0.5f;
        public float effects = 1f;
    }

    [Serializable]
    public sealed class GuestSave
    {
        public string id;
        public int fp, level, cards, served;
    }

    [Serializable]
    public class SaveData
    {
        public int maxUnlockedLevel = 30;
        public int[] stars = new int[30];
        public int[] bestMoves = new int[30];
        public int drinksServed;
        public int layersPoured;
        public List<DrinkCount> drinkCounts = new List<DrinkCount>();
        public bool music = true;
        public bool sounds = true;
        public AudioVolumes audioVolumes = new AudioVolumes();
        public bool vibration = true;
        public bool showMoves;
        public bool tutorialDone;
        public List<string> coachMarksShown = new List<string>();
        public List<string> recipesSeen = new List<string>();
        public Party current;
        public int endlessBest;
        public int shiftBest;
        public int endlessGames;
        public int coins, beans, energy, guestsSeenStars, coinsEarnedTotal, cardsFoundTotal;
        public long energyStamp;
        public List<GuestSave> guests = new List<GuestSave>();
    }

    public static class SaveService
    {
        const string Key = "save_v1";

        public static SaveData Load()
        {
            try
            {
                if (!PlayerPrefs.HasKey(Key)) return Fresh();
                var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                if (data == null || data.stars == null || data.stars.Length != 30) return Fresh();
                if (data.audioVolumes == null) data.audioVolumes = new AudioVolumes();
                data.audioVolumes.music = Mathf.Clamp01(data.audioVolumes.music);
                data.audioVolumes.effects = Mathf.Clamp01(data.audioVolumes.effects);
                if (data.bestMoves == null || data.bestMoves.Length != 30) data.bestMoves = new int[30];
                if (data.drinkCounts == null) data.drinkCounts = new List<DrinkCount>();
                if (data.coachMarksShown == null) data.coachMarksShown = new List<string>();
                if (data.recipesSeen == null) data.recipesSeen = new List<string>();
                if (data.maxUnlockedLevel < 30) data.maxUnlockedLevel = 30;
                if (data.current != null && data.current.levelId < 1) data.current = null;
                MetaService.Initialize(data);
                return data;
            }
            catch (Exception)
            {
                return Fresh();
            }
        }

        public static void Write(SaveData data)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static SaveData Fresh()
        {
            var data = new SaveData();
            MetaService.Initialize(data);
            return data;
        }

        public static int CountOf(SaveData data, string id)
        {
            for (int i = 0; i < data.drinkCounts.Count; i++)
                if (data.drinkCounts[i].id == id) return data.drinkCounts[i].n;
            return 0;
        }

        public static void AddDrink(SaveData data, string id)
        {
            for (int i = 0; i < data.drinkCounts.Count; i++)
            {
                if (data.drinkCounts[i].id == id)
                {
                    data.drinkCounts[i].n++;
                    return;
                }
            }
            data.drinkCounts.Add(new DrinkCount { id = id, n = 1 });
        }

        public static string Favorite(SaveData data)
        {
            int best = 0;
            string id = null;
            for (int r = 0; r < Catalog.RecipeOrder.Length; r++)
            {
                int n = CountOf(data, Catalog.RecipeOrder[r]);
                if (n > best)
                {
                    best = n;
                    id = Catalog.RecipeOrder[r];
                }
            }
            return best == 0 ? null : id;
        }

        public static int TotalStars(SaveData data)
        {
            int sum = 0;
            for (int i = 0; i < data.stars.Length; i++) sum += data.stars[i];
            return sum;
        }

        public static int Completed(SaveData data)
        {
            int n = 0;
            for (int i = 0; i < data.stars.Length; i++)
                if (data.stars[i] > 0) n++;
            return n;
        }

        public static bool IsHard(LevelDef level)
        {
            if (level.Id != 15 && (level.Id < 15 || (level.Id - 15) % 5 != 0)) return false;
            return level.MoveLimit - level.MinMoves <= 1;
        }
    }
}
