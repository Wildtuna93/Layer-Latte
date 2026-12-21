using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LayerLatte
{
    public sealed class MetaData
    {
        public Balance Balance { get; private set; }
        public FriendshipLevel[] Friendship { get; private set; }
        public GuestDef[] Guests { get; private set; }

        public static MetaData Load()
        {
            var asset = Resources.Load<TextAsset>("meta");
            if (asset == null) throw new FileNotFoundException("Resources/meta.json");
            return Parse(asset.text);
        }

        public static MetaData Parse(string json)
        {
            var root = (Dictionary<string, object>)JsonMini.Parse(json);
            var b = (Dictionary<string, object>)root["balance"];
            var data = new MetaData
            {
                Balance = new Balance
                {
                    CoinsStarSteps = Ints(b["coinsStarSteps"]),
                    CoinsReplay = Int(b, "coinsReplay"),
                    CoinRate = Int(b, "coinRate"),
                    DuplicateCardCoins = Int(b, "duplicateCardCoins"),
                    EnergyMax = Int(b, "energyMax"),
                    EnergyRegenSeconds = Int(b, "energyRegenSeconds"),
                    EnergyEndless = Int(b, "energyEndless"),
                    EnergyShift = Int(b, "energyShift"),
                    EnergyLevelLoss = Int(b, "energyLevelLoss"),
                    EnergyFreeUpToLevel = Int(b, "energyFreeUpToLevel"),
                    FpWinFirst = Int(b, "fpWinFirst"),
                    FpWinReplay = Int(b, "fpWinReplay"),
                    FpServeGreen = Int(b, "fpServeGreen"),
                    FpServeYellow = Int(b, "fpServeYellow"),
                    FpServeRed = Int(b, "fpServeRed"),
                    FpFavoriteMultiplier = Int(b, "fpFavoriteMultiplier"),
                    FpCard = Int(b, "fpCard"),
                    FpGuestLeft = Int(b, "fpGuestLeft"),
                    FpWrongDrink = Int(b, "fpWrongDrink"),
                    CardsAtServed = Ints(b["cardsAtServed"]),
                    SetCompleteBeans = Int(b, "setCompleteBeans"),
                    TipRegular = Int(b, "tipRegular"),
                    TipClose = Int(b, "tipClose"),
                    PatienceFriend = (float)(double)b["patienceFriend"],
                    PatienceBest = (float)(double)b["patienceBest"]
                },
                Friendship = ReadArray(root["friendship"], f => new FriendshipLevel
                {
                    Title = (string)f["title"], Fp = Int(f, "fp"), Beans = Int(f, "beans")
                }),
                Guests = ReadArray(root["guests"], g => new GuestDef
                {
                    Id = (string)g["id"], Name = (string)g["name"], UnlockStars = Int(g, "unlockStars"),
                    Favorite = (string)g["favorite"], Bio = (string)g["bio"],
                    Items = ReadArray(g["items"], item => new ItemDef
                    {
                        Name = (string)item["name"], Icon = (char)Convert.ToInt32((string)item["icon"], 16)
                    })
                })
            };
            if (data.Guests.Length != Strings.GuestNames.Length)
                throw new InvalidDataException("meta.json must describe every guest portrait.");
            for (int i = 0; i < data.Guests.Length; i++)
                if (data.Guests[i].Name != Strings.GuestNames[i] || data.Guests[i].Items.Length != 4)
                    throw new InvalidDataException("Invalid guest order or item count in meta.json.");
            return data;
        }

        static int Int(Dictionary<string, object> data, string key) => (int)(double)data[key];

        static int[] Ints(object value) => ((List<object>)value).ConvertAll(v => (int)(double)v).ToArray();

        static T[] ReadArray<T>(object value, Func<Dictionary<string, object>, T> read) =>
            ((List<object>)value).ConvertAll(v => read((Dictionary<string, object>)v)).ToArray();
    }

    public sealed class Balance
    {
        public int[] CoinsStarSteps, CardsAtServed;
        public int CoinsReplay, CoinRate, DuplicateCardCoins;
        public int EnergyMax, EnergyRegenSeconds, EnergyEndless, EnergyShift, EnergyLevelLoss, EnergyFreeUpToLevel;
        public int FpWinFirst, FpWinReplay, FpServeGreen, FpServeYellow, FpServeRed, FpFavoriteMultiplier;
        public int FpCard, FpGuestLeft, FpWrongDrink, SetCompleteBeans, TipRegular, TipClose;
        public float PatienceFriend, PatienceBest;
    }

    public sealed class FriendshipLevel
    {
        public string Title;
        public int Fp, Beans;
    }

    public sealed class GuestDef
    {
        public string Id, Name, Favorite, Bio;
        public int UnlockStars;
        public ItemDef[] Items;
    }

    public sealed class ItemDef
    {
        public string Name;
        public char Icon;
    }
}
