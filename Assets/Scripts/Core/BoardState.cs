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
        public Portion[] Portions;
    }

    public sealed class BoardState
    {
        public int Capacity = 4;
        public List<List<Portion>> Jugs = new List<List<Portion>>();
        public int[] Filled = new int[0];
        public char[][] Poured = new char[0][];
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
                if (Recipe.Length == 0) return false;
                for (int i = 0; i < Recipe.Length; i++)
                    if (!CupDone(i)) return false;
                return true;
            }
        }

        public bool CupDone(int cup)
        {
            if (cup < 0 || cup >= Recipe.Length) return false;
            if (Filled[cup] < Recipe[cup].Length) return false;
            EnsurePoured();
            for (int i = 0; i < Recipe[cup].Length; i++)
                if (Poured[cup][i] != Recipe[cup][i]) return false;
            return true;
        }

        public bool OrderFailed()
        {
            EnsurePoured();
            for (int c = 0; c < Recipe.Length; c++)
            {
                int n = Filled[c];
                if (n > Recipe[c].Length) n = Recipe[c].Length;
                for (int i = 0; i < n; i++)
                    if (Poured[c][i] != '\0' && Poured[c][i] != Recipe[c][i]) return true;
            }
            return false;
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
            board.Poured = new char[level.Drinks.Length][];
            for (int i = 0; i < level.Drinks.Length; i++)
            {
                board.Recipe[i] = catalog.Recipes[level.Drinks[i]];
                board.Poured[i] = new char[board.Recipe[i].Length];
            }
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

        public bool CanPourCup(int from, int cup, bool requireRecipe = true)
        {
            int amount = CupAmount(from, cup);
            if (amount == 0) return false;
            if (!requireRecipe) return true;
            var source = Jugs[from];
            char ingredient = source[source.Count - 1].Code;
            for (int i = 0; i < amount; i++)
                if (Recipe[cup][Filled[cup] + i] != ingredient) return false;
            return true;
        }

        public bool Can(PourMove move)
        {
            return move.Kind == PourKind.Cup ? CanPourCup(move.From, move.To) : CanPourJug(move.From, move.To);
        }

        public int Amount(PourMove move)
        {
            return move.Kind == PourKind.Cup ? CupAmount(move.From, move.To) : JugAmount(move.From, move.To);
        }

        int JugAmount(int from, int to)
        {
            if (!CanPourJug(from, to)) return 0;
            int run = Run(Jugs[from]);
            int space = Capacity - Jugs[to].Count;
            return run < space ? run : space;
        }

        int CupAmount(int from, int cup)
        {
            if (from < 0 || from >= Jugs.Count || cup < 0 || cup >= Recipe.Length) return 0;
            var source = Jugs[from];
            int space = Recipe[cup].Length - Filled[cup];
            return source.Count == 0 || space <= 0 ? 0 : System.Math.Min(Run(source), space);
        }

        static int Run(List<Portion> src)
        {
            char code = src[src.Count - 1].Code;
            int n = 1;
            for (int i = src.Count - 2; i >= 0; i--)
            {
                if (!src[i].Revealed || src[i].Code != code) break;
                n++;
            }
            return n;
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
            var source = Jugs[from];
            if (source[source.Count - 1].Code == need) return Strings.TooManyLayers;
            return guestName + " needs " + Strings.Ingredient(need) + " next";
        }

        public MoveRecord Commit(PourMove move)
        {
            var src = Jugs[move.From];
            int count = Amount(move);
            if (count < 1) throw new System.InvalidOperationException("The selected vessels cannot transfer liquid.");
            int start = src.Count - count;
            var snapshot = new Portion[count];
            var moved = new Portion[count];
            for (int i = 0; i < count; i++)
            {
                moved[i] = src[start + i];
                snapshot[i] = moved[i].Clone();
            }
            var top = snapshot[count - 1];
            var record = new MoveRecord
            {
                Move = move,
                Code = top.Code,
                PortionId = top.Id,
                Revealed = top.Revealed,
                MovesBefore = MovesUsed,
                Portions = snapshot
            };
            src.RemoveRange(start, count);
            if (src.Count > 0) src[src.Count - 1].Revealed = true;
            if (move.Kind == PourKind.Cup)
            {
                EnsurePoured();
                int at = Filled[move.To];
                for (int i = 0; i < count && at + i < Poured[move.To].Length; i++)
                    Poured[move.To][at + i] = moved[i].Code;
                Filled[move.To] += count;
            }
            else
            {
                var dst = Jugs[move.To];
                for (int i = 0; i < count; i++) dst.Add(moved[i]);
            }
            MovesUsed++;
            return record;
        }

        public void Revert(MoveRecord record)
        {
            int count = record.Portions != null && record.Portions.Length > 0 ? record.Portions.Length : 1;
            if (record.Move.Kind == PourKind.Cup)
            {
                EnsurePoured();
                int at = Filled[record.Move.To] - count;
                if (at < 0) at = 0;
                Filled[record.Move.To] = at;
                for (int i = at; i < Poured[record.Move.To].Length; i++) Poured[record.Move.To][i] = '\0';
            }
            else
            {
                var dst = Jugs[record.Move.To];
                dst.RemoveRange(dst.Count - count, count);
            }
            var src = Jugs[record.Move.From];
            if (record.Portions != null && record.Portions.Length > 0)
            {
                for (int i = 0; i < record.Portions.Length; i++) src.Add(record.Portions[i].Clone());
            }
            else
            {
                src.Add(new Portion
                {
                    Code = record.Code,
                    Id = record.PortionId,
                    Revealed = true
                });
            }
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
            EnsurePoured();
            var cups = new string[Poured.Length];
            for (int i = 0; i < Poured.Length; i++)
            {
                int n = Filled[i];
                if (n < 0) n = 0;
                if (n > Poured[i].Length) n = Poured[i].Length;
                cups[i] = n == 0 ? "-" : new string(Poured[i], 0, n);
            }
            return string.Join("|", parts) + "|" + string.Join(",", cups);
        }

        public void EnsurePoured()
        {
            int n = Recipe == null ? 0 : Recipe.Length;
            if (Poured == null || Poured.Length != n) Poured = new char[n][];
            for (int i = 0; i < n; i++)
            {
                int len = Recipe[i] == null ? 0 : Recipe[i].Length;
                if (Poured[i] != null && Poured[i].Length == len) continue;
                var slot = new char[len];
                if (Poured[i] != null)
                {
                    int copy = Poured[i].Length < len ? Poured[i].Length : len;
                    for (int k = 0; k < copy; k++) slot[k] = Poured[i][k];
                }
                Poured[i] = slot;
            }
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
            EnsurePoured();
            copy.Poured = new char[Poured.Length][];
            for (int i = 0; i < Poured.Length; i++) copy.Poured[i] = (char[])Poured[i].Clone();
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
