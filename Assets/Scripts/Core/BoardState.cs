using System.Collections.Generic;

namespace LayerLatte
{
    public enum PourKind { Jug, Cup }

    public struct PourMove
    {
        public int From;
        public PourKind Kind;
        public int To;

        public PourMove(int from, PourKind kind, int to)
        {
            From = from;
            Kind = kind;
            To = to;
        }

        public override string ToString()
        {
            return Kind == PourKind.Cup ? From + ">c" + To : From + ">" + To;
        }
    }

    public sealed class Portion
    {
        public char Code;
        public int Id;
        public bool Revealed;

        public Portion Clone()
        {
            return new Portion { Code = Code, Id = Id, Revealed = Revealed };
        }
    }

    public sealed class MoveRecord
    {
        public PourMove Move;
        public char Code;
        public int PortionId;
        public bool Revealed;
        public int MovesBefore;
    }

    public sealed class BoardState
    {
        public int Capacity = 4;
        public List<List<Portion>> Jugs = new List<List<Portion>>();
        public int[] Filled = new int[0];
        public char[][] Recipe = new char[0][];
        public string[] DrinkIds = new string[0];
        public int MovesUsed;
        public int MoveLimit;
        public int[] StarThresholds = new int[3];
        public bool ExtraMovesTaken;
        public bool HiddenLayers;
        public int NextId = 1;

        public int MoveBudget { get { return MoveLimit + (ExtraMovesTaken ? 5 : 0); } }
        public int MovesLeft { get { return MoveBudget - MovesUsed; } }

        public bool IsWin
        {
            get
            {
                for (int i = 0; i < Recipe.Length; i++)
                    if (Filled[i] < Recipe[i].Length) return false;
                return Recipe.Length > 0;
            }
        }

        public bool OutOfMoves { get { return !IsWin && MovesUsed >= MoveBudget; } }

        public static BoardState FromLevel(LevelDef level, Catalog catalog)
        {
            var board = new BoardState();
            board.Capacity = level.JugCapacity;
            board.MoveLimit = level.MoveLimit;
            board.StarThresholds = (int[])level.Stars.Clone();
            board.HiddenLayers = level.HiddenLayers;
            board.DrinkIds = (string[])level.Drinks.Clone();
            board.Recipe = new char[level.Drinks.Length][];
            board.Filled = new int[level.Drinks.Length];
            for (int i = 0; i < level.Drinks.Length; i++)
                board.Recipe[i] = catalog.Recipes[level.Drinks[i]];
            for (int j = 0; j < level.Jugs.Count; j++)
            {
                var stack = new List<Portion>();
                string codes = level.Jugs[j];
                for (int i = 0; i < codes.Length; i++)
                {
                    stack.Add(new Portion
                    {
                        Code = codes[i],
                        Id = board.NextId++,
                        Revealed = !level.HiddenLayers
                    });
                }
                if (level.HiddenLayers && stack.Count > 0)
                    stack[stack.Count - 1].Revealed = true;
                board.Jugs.Add(stack);
            }
            return board;
        }

        public bool CanPourJug(int from, int to)
        {
            if (from == to) return false;
            if (from < 0 || to < 0 || from >= Jugs.Count || to >= Jugs.Count) return false;
            var src = Jugs[from];
            if (src.Count == 0) return false;
            var dst = Jugs[to];
            if (dst.Count >= Capacity) return false;
            if (dst.Count > 0 && dst[dst.Count - 1].Code != src[src.Count - 1].Code) return false;
            return true;
        }

        public bool CanPourCup(int from, int cup)
        {
            if (from < 0 || from >= Jugs.Count || cup < 0 || cup >= Recipe.Length) return false;
            var src = Jugs[from];
            if (src.Count == 0) return false;
            if (Filled[cup] >= Recipe[cup].Length) return false;
            return src[src.Count - 1].Code == Recipe[cup][Filled[cup]];
        }

        public bool Can(PourMove move)
        {
            return move.Kind == PourKind.Cup ? CanPourCup(move.From, move.To) : CanPourJug(move.From, move.To);
        }

        public string JugRefusal(int from, int to)
        {
            if (from < 0 || Jugs[from].Count == 0) return Strings.JugEmpty;
            if (Jugs[to].Count >= Capacity) return Strings.JugFull;
            return Strings.SameIngredient;
        }

        public string CupRefusal(int from, int cup, string guestName)
        {
            if (from < 0 || Jugs[from].Count == 0) return Strings.JugEmpty;
            if (Filled[cup] >= Recipe[cup].Length) return guestName + " already has a drink";
            char need = Recipe[cup][Filled[cup]];
            return guestName + " needs " + Strings.Ingredient(need) + " next";
        }

        public MoveRecord Commit(PourMove move)
        {
            var src = Jugs[move.From];
            var portion = src[src.Count - 1];
            var record = new MoveRecord
            {
                Move = move,
                Code = portion.Code,
                PortionId = portion.Id,
                Revealed = portion.Revealed,
                MovesBefore = MovesUsed
            };
            src.RemoveAt(src.Count - 1);
            if (src.Count > 0) src[src.Count - 1].Revealed = true;
            if (move.Kind == PourKind.Cup) Filled[move.To]++;
            else Jugs[move.To].Add(portion);
            MovesUsed++;
            return record;
        }

        public void Revert(MoveRecord record)
        {
            var portion = new Portion
            {
                Code = record.Code,
                Id = record.PortionId,
                Revealed = true
            };
            if (record.Move.Kind == PourKind.Cup) Filled[record.Move.To]--;
            else
            {
                var dst = Jugs[record.Move.To];
                dst.RemoveAt(dst.Count - 1);
            }
            Jugs[record.Move.From].Add(portion);
            MovesUsed = record.MovesBefore;
        }

        public void AddEmptyJug()
        {
            Jugs.Add(new List<Portion>());
        }

        public bool HasAnyMove()
        {
            for (int a = 0; a < Jugs.Count; a++)
            {
                if (Jugs[a].Count == 0) continue;
                for (int c = 0; c < Recipe.Length; c++)
                    if (CanPourCup(a, c)) return true;
                for (int b = 0; b < Jugs.Count; b++)
                    if (CanPourJug(a, b)) return true;
            }
            return false;
        }

        public int Stars()
        {
            int stars;
            if (MovesUsed <= StarThresholds[2]) stars = 3;
            else if (MovesUsed <= StarThresholds[1]) stars = 2;
            else stars = 1;
            if (ExtraMovesTaken) stars = 1;
            return stars;
        }

        public int ForecastStars()
        {
            if (ExtraMovesTaken) return 1;
            int stars = 3;
            if (MovesUsed > StarThresholds[2]) stars = 2;
            if (MovesUsed > StarThresholds[1]) stars = 1;
            return stars;
        }

        public string Key()
        {
            var parts = new string[Jugs.Count];
            for (int i = 0; i < Jugs.Count; i++)
            {
                if (Jugs[i].Count == 0) parts[i] = "-";
                else
                {
                    var chars = new char[Jugs[i].Count];
                    for (int k = 0; k < Jugs[i].Count; k++) chars[k] = Jugs[i][k].Code;
                    parts[i] = new string(chars);
                }
            }
            return string.Join("|", parts) + "|" + string.Join(",", Filled);
        }

        public bool SameStack(BoardState other)
        {
            if (MovesUsed != other.MovesUsed) return false;
            if (Filled.Length != other.Filled.Length) return false;
            for (int i = 0; i < Filled.Length; i++)
                if (Filled[i] != other.Filled[i]) return false;
            if (Jugs.Count != other.Jugs.Count) return false;
            for (int j = 0; j < Jugs.Count; j++)
            {
                if (Jugs[j].Count != other.Jugs[j].Count) return false;
                for (int k = 0; k < Jugs[j].Count; k++)
                {
                    if (Jugs[j][k].Code != other.Jugs[j][k].Code) return false;
                    if (Jugs[j][k].Id != other.Jugs[j][k].Id) return false;
                }
            }
            return true;
        }

        public BoardState Clone()
        {
            var copy = new BoardState();
            copy.Capacity = Capacity;
            copy.Filled = (int[])Filled.Clone();
            copy.Recipe = Recipe;
            copy.DrinkIds = DrinkIds;
            copy.MovesUsed = MovesUsed;
            copy.MoveLimit = MoveLimit;
            copy.StarThresholds = StarThresholds;
            copy.ExtraMovesTaken = ExtraMovesTaken;
            copy.HiddenLayers = HiddenLayers;
            copy.NextId = NextId;
            for (int i = 0; i < Jugs.Count; i++)
            {
                var stack = new List<Portion>();
                for (int k = 0; k < Jugs[i].Count; k++) stack.Add(Jugs[i][k].Clone());
                copy.Jugs.Add(stack);
            }
            return copy;
        }
    }
}
