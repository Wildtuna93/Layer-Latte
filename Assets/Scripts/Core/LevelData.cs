using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LayerLatte
{
    public sealed class LevelDef
    {
        public int Id;
        public int LayoutRevision;
        public string[] Drinks;
        public List<string> Jugs = new List<string>();
        public int JugCapacity;
        public bool HiddenLayers;
        public int MinMoves;
        public int MoveLimit;
        public int[] Stars;
        public bool Tutorial;
    }

    public sealed class Catalog
    {
        public int Version;
        public Dictionary<char, string> Ingredients = new Dictionary<char, string>();
        public Dictionary<string, char[]> Recipes = new Dictionary<string, char[]>();
        public List<LevelDef> Levels = new List<LevelDef>();

        public LevelDef Get(int id)
        {
            for (int i = 0; i < Levels.Count; i++)
                if (Levels[i].Id == id) return Levels[i];
            return null;
        }

        public static readonly string[] RecipeOrder =
        {
            "latte", "cappuccino", "mocha", "caramel_latte", "matcha_latte",
            "berry_raf", "hot_chocolate", "big_mocha", "big_berry_latte"
        };
    }

    public static class LevelData
    {
        public static Catalog LoadFromResources()
        {
            var asset = Resources.Load<TextAsset>("levels");
            if (asset == null) throw new FileNotFoundException("Resources/levels.json");
            return Parse(asset.text);
        }

        public static Catalog LoadFromFile(string path)
        {
            return Parse(File.ReadAllText(path));
        }

        public static Catalog Parse(string json)
        {
            var root = (Dictionary<string, object>)JsonMini.Parse(json);
            var cat = new Catalog();
            cat.Version = Int(root["version"]);
            var ings = (Dictionary<string, object>)root["ingredients"];
            foreach (var pair in ings)
                cat.Ingredients[pair.Key[0]] = (string)pair.Value;

            var recipes = (Dictionary<string, object>)root["recipes"];
            foreach (var pair in recipes)
            {
                var list = (List<object>)pair.Value;
                var layers = new char[list.Count];
                for (int i = 0; i < list.Count; i++) layers[i] = ((string)list[i])[0];
                cat.Recipes[pair.Key] = layers;
            }

            var levels = (List<object>)root["levels"];
            foreach (var item in levels)
            {
                var obj = (Dictionary<string, object>)item;
                var level = new LevelDef();
                level.Id = Int(obj["id"]);
                if (obj.TryGetValue("layoutRevision", out object revision)) level.LayoutRevision = Int(revision);
                var guests = (List<object>)obj["guests"];
                level.Drinks = new string[guests.Count];
                for (int i = 0; i < guests.Count; i++)
                {
                    var g = (Dictionary<string, object>)guests[i];
                    level.Drinks[i] = (string)g["drink"];
                }
                var jugs = (List<object>)obj["jugs"];
                foreach (var jug in jugs)
                {
                    var layers = (List<object>)jug;
                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < layers.Count; i++) sb.Append((string)layers[i]);
                    level.Jugs.Add(sb.ToString());
                }
                level.JugCapacity = Int(obj["jugCapacity"]);
                level.HiddenLayers = (bool)obj["hiddenLayers"];
                level.MinMoves = Int(obj["minMoves"]);
                level.MoveLimit = Int(obj["moveLimit"]);
                var stars = (List<object>)obj["stars"];
                level.Stars = new[] { Int(stars[0]), Int(stars[1]), Int(stars[2]) };
                level.Tutorial = (bool)obj["tutorial"];
                cat.Levels.Add(level);
            }
            return cat;
        }

        static int Int(object value) { return (int)(double)value; }
    }
}
