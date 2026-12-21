namespace LayerLatte
{
    public static class Strings
    {
        public const string Play = "Play";
        public const string Levels = "Levels";
        public const string HowToPlay = "How to Play";
        public const string LeaveCafe = "Leave the café?";
        public const string Stay = "Stay";
        public const string Exit = "Exit";
        public const string Hard = "Hard";
        public const string Served = "Served!";
        public const string Xl = "XL";
        public const string JugFull = "Jug is full";
        public const string SameIngredient = "Only on the same ingredient";
        public const string PickJug = "Pick a jug first";
        public const string JugEmpty = "This jug is empty";
        public const string NoMore = "No more this level";
        public const string TryUndo = "Try Undo first";
        public const string Espresso = "Espresso";
        public const string Milk = "Milk";
        public const string Foam = "Foam";
        public const string Chocolate = "Chocolate";
        public const string Caramel = "Caramel";
        public const string Matcha = "Matcha";
        public const string Berry = "Berry";
        public const string Undo = "Undo";
        public const string Hint = "Hint";
        public const string ExtraJug = "Extra Jug";
        public const string TutorRecipe = "Emma wants a Latte. Build it from the bottom up!";
        public const string TutorPick = "Tap a jug to pick it up";
        public const string TutorPour = "Now tap the glass to pour";
        public const string TutorMilk = "Next: Milk";
        public const string TutorFoam = "Last: Foam";
        public const string TutorDone = "Perfect! Emma is happy.";
        public const string CoachPour = "Stuck? Pour into another jug — on top of the same ingredient or into an empty one.";
        public const string CoachUndo = "Made a mistake? Undo it.";
        public const string CoachHint = "Hint shows the best next move.";
        public const string CoachJug = "Need more room? Add an empty jug.";
        public const string CoachHidden = "Hidden layers reveal themselves when they reach the top.";
        public const string CoachXl = "XL glasses need five layers!";
        public const string NewRecipe = "New recipe!";
        public const string GotIt = "Got it";
        public const string Paused = "Paused";
        public const string Resume = "Resume";
        public const string Restart = "Restart";
        public const string MainMenu = "Main Menu";
        public const string RestartAsk = "Restart this level?";
        public const string RestartShiftAsk = "Start a new shift?";
        public const string LeaveShiftAsk = "Leave the shift?";
        public const string Leave = "Leave";
        public static string RestartLevelWarning(int energy) => $"Restarting now counts as a loss.\nYou will lose {energy} energy.";
        public static string RestartShiftWarning(int energy) => $"This shift ends now. A new one costs {energy} energy.\nCoins earned so far are kept.";
        public static string LeaveShiftWarning(int energy) => $"This shift ends now and the {energy} energy you spent won't come back.\nCoins earned so far are kept.";
        public const string Cancel = "Cancel";
        public const string OutOfMoves = "Out of moves!";
        public const string TakeFive = "Take 5 more moves and finish the order?";
        public const string PlusFive = "+5 Moves";
        public const string GiveUp = "Give up";
        public const string NoMoves = "No moves left";
        public const string Blocked = "Every jug is blocked. Try a booster or start over.";
        public const string OrderComplete = "Order complete!";
        public const string NewBest = "New best!";
        public const string Next = "Next";
        public const string MoreSoon = "More levels coming soon!";
        public const string Oops = "Oops! Order failed";
        public const string SoClose = "So close! Try again?";
        public const string WrongDrink = "The drink doesn't match the order.";
        public const string TooManyLayers = "Too many matching layers would pour at once.";
        public const string TryAgain = "Try Again";
        public const string TipEmpty = "Tip: keep one jug empty as long as you can.";
        public const string TipCheck = "Tip: check what every guest needs before pouring.";
        public const string TipHint = "Tip: Hint never wastes a move.";
        public const string How1 = "Every guest orders a drink. The recipe shows its layers.";
        public const string How2 = "Tap a jug, then a glass. The top layer pours in if it is next in the recipe.";
        public const string How3 = "Pour between jugs onto the same ingredient or into an empty jug.";
        public const string How4 = "Serve everyone before you run out of moves. Fewer moves, more stars!";
        public const string Statistics = "Statistics";
        public const string LevelsCompleted = "Levels completed";
        public const string Stars = "Stars";
        public const string DrinksServed = "Drinks served";
        public const string LayersPoured = "Layers poured";
        public const string PerfectLevels = "Perfect levels";
        public const string FavoriteDrink = "Favorite drink";
        public const string RecipeBook = "Recipe book";
        public const string Unknown = "???";
        public const string Close = "Close";
        public const string Settings = "Settings";
        public const string Music = "Music";
        public const string Sounds = "Sounds";
        public const string Vibration = "Vibration";
        public const string ShowMoves = "Show possible moves";
        public const string ResetProgress = "Reset progress";
        public const string ResetAsk = "Reset all progress?";
        public const string ResetWarning = "Levels, stars, coins, guests and statistics will be lost.";
        public const string Reset = "Reset";
        public const string ProgressReset = "Progress reset";
        public const string Version = "v0.1";
        public const string FavoriteEmpty = "—";

        public static readonly string[] Tips = { TipEmpty, TipCheck, TipHint };

        public static readonly string[] GuestNames =
        {
            "Emma", "Jack", "Rose", "Leo", "Maya", "Oliver",
            "Hiro", "Sofia", "Arthur", "Zara", "Omar", "Lily"
        };

        public static string Level(int n) { return "Level " + n; }
        public static string StarsOf() { return ""; }
        public static string FinishFirst(int n) { return "Finish level " + n + " first"; }
        public static string UnlocksAt(int n) { return "Unlocks at level " + n; }
        public static string Lv(int n) { return "Lv " + n; }
        public static string Moves(int n) { return "Moves: " + n; }
        public static string Best(int n) { return "Best: " + n; }
        public static string ServedTimes(int n) { return "Served " + n + " times"; }
        public static string StarCount(int have) { return have + " / 90"; }

        public static string Ingredient(char code)
        {
            switch (code)
            {
                case 'E': return Espresso;
                case 'M': return Milk;
                case 'F': return Foam;
                case 'S': return Chocolate;
                case 'K': return Caramel;
                case 'G': return Matcha;
                case 'B': return Berry;
                default: return "";
            }
        }

        public static string Drink(string id)
        {
            switch (id)
            {
                case "latte": return "Latte";
                case "cappuccino": return "Cappuccino";
                case "mocha": return "Mocha";
                case "caramel_latte": return "Caramel Latte";
                case "matcha_latte": return "Matcha Latte";
                case "berry_raf": return "Berry Raf";
                case "hot_chocolate": return "Hot Chocolate";
                case "big_mocha": return "Big Mocha";
                case "big_berry_latte": return "Big Berry Latte";
                default: return id;
            }
        }

        public const string Guests = "Guests";
        public const string GuestNew = "NEW";
        public const string GuestLocked = "???";
        public const string Items = "Items";
        public const string MaxLevel = "Max level";
        public const string PerkTip1 = "Tips +1 coin per order";
        public const string PerkPatience15 = "+15% patience in Endless and Shift";
        public const string PerkTip3 = "Tips +3 coins per order";
        public const string PerkBest = "+30% patience, double tips for their favorite";
        public const string NewItem = "New item!";
        public const string TapToOpen = "Tap to open";
        public const string Duplicate = "Duplicate";
        public const string Collect = "Collect";
        public const string EnergyToastFull = "Energy is full";
        public const string NotEnoughEnergy = "Not enough energy";
        public const string EnoughEnergyNow = "You have enough energy now!";
        public const string Ok = "OK";
        public const string CoinsEarned = "Coins earned";
        public const string GoldenBeans = "Golden beans";
        public const string GuestsMet = "Guests met";
        public const string BestFriends = "Best friends";
        public const string ShiftRecord = "Shift best score";
        public const string ItemsFound = "Items found";
        public static string GuestsCount(int n) => $"{n} / 12 guests";
        public static string GuestLockedToast(int n, string name) => $"Collect {n} stars to meet {name}";
        public static string NewGuest(string name) => $"New guest: {name}!";
        public static string Favorite(string drink) => $"Favorite: {drink}";
        public const string EarnFriendship = "Serve their drinks and find their items to earn friendship points.";
        public static string FriendshipRank(string title) => $"Friendship · {title}";
        public static string FriendshipProgress(int earned, int needed, string next) => $"{earned} / {needed} FP to {next}";
        public static string FriendshipUp(string name, string title) => $"{name} is now your {title}!";
        public static string ItemOwner(string name) => $"{name}'s item";
        public static string ItemProgress(int n) => $"{n} / 4";
        public static string SetComplete(int n) => $"Set complete! +{n}";
        public static string EnergyNext(string time) => $"+1 in {time}";
        public static string EnergyToastNext(string time) => $"+1 energy in {time}";
        public static string NeedEnergy(int n) => $"You need {n} energy.";
        public static string NextEnergyIn(string time) => $"Next energy in {time}";
        public static string EnergyLoss(int n) => $"Energy −{n}";

        // Endless mode
        public const string EndlessTitle = "Endless";
        public const string Endless = "Endless";
        public const string TimedShift = "Shift";
        public const string ShiftDuration = "2 min";
        public const string ShiftTimeUp = "Time’s up!";
        public const string ShiftJugsRestocked = "Jugs restocked";
        public static string ShiftOrdersServed(int count) { return count == 1 ? "1 order served" : count + " orders served"; }
        public const string NewRecord = "New record!";
        public const string ShiftOver = "Shift over!";
        public static string ScoreLabel(int score) { return "Score " + score; }
        public static string BestLabel(int best) { return "Best " + best; }
        public static string ComboLabel(float mult) { return "Combo x" + mult.ToString("0.#"); }
        public static string TiredOfWaiting(string name) { return name + " got tired of waiting"; }
    }

    public static class Icons
    {
        public const string BarChart = "\uE26B";
        public const string Settings = "\uE8B8";
        public const string Star = "\uF09A";
        public const string ArrowBack = "\uE5C4";
        public const string Lock = "\uE899";
        public const string Pause = "\uE034";
        public const string WaterDrop = "\uE798";
        public const string Check = "\uE668";
        public const string Music = "\uE405";
        public const string MusicOff = "\uE440";
        public const string Volume = "\uE050";
        public const string VolumeOff = "\uE04F";
        public const string Vibration = "\uF2CB";
        public const string Lightbulb = "\uE90F";
        public const string Close = "\uE5CD";
        public const string ChevronLeft = "\uE5CB";
        public const string ChevronRight = "\uE5CC";
        public const string Replay = "\uE042";
        public const string Grid = "\uE9B0";
        public const string Bolt = "\uEA0B";
        public const string Coin = "\uE263";
        public const string Heart = "\uE87E";
        public const string Trophy = "\uEA23";
        public const string Cafe = "\uEB44";
        public const string Touch = "\uE913";
        public const string Undo = "\uE166";
        public const string AddBox = "\uE146";

    }
}
