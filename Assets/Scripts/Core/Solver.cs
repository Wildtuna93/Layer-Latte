using System.Collections.Generic;

namespace LayerLatte
{
    public static class Solver
    {
        public const int StateLimit = 1500000;

        // The visibility bit stays with a layer until it reaches the top of its jug.
        const byte HiddenLayer = 0x80;

        static readonly char[] Codes = { '\0', 'E', 'M', 'F', 'S', 'K', 'G', 'B' };

        public static byte Code(char c)
        {
            for (byte i = 1; i < Codes.Length; i++)
                if (Codes[i] == c) return i;
            return 0;
        }

        public static bool TryBestMove(BoardState board, out PourMove move)
        {
            move = default;
            int jugCount = board.Jugs.Count;
            int cupCount = board.Recipe.Length;
            var startJugs = new byte[jugCount][];
            var goal = new byte[cupCount];
            var recipe = new byte[cupCount][];
            for (int i = 0; i < jugCount; i++)
            {
                startJugs[i] = new byte[board.Jugs[i].Count];
                for (int k = 0; k < board.Jugs[i].Count; k++)
                {
                    var portion = board.Jugs[i][k];
                    byte ingredient = Code(portion.Code);
                    startJugs[i][k] = portion.Revealed ? ingredient : (byte)(ingredient | HiddenLayer);
                }
            }
            for (int c = 0; c < cupCount; c++)
            {
                goal[c] = (byte)board.Recipe[c].Length;
                recipe[c] = new byte[board.Recipe[c].Length];
                for (int k = 0; k < board.Recipe[c].Length; k++)
                    recipe[c][k] = Code(board.Recipe[c][k]);
            }
            var fill = new byte[cupCount];
            for (int i = 0; i < cupCount; i++) fill[i] = (byte)board.Filled[i];

            var seen = new HashSet<string>();
            var queue = new Queue<Node>();
            var root = new Node { Jugs = startJugs, Fill = fill, First = null, IsRoot = true };
            queue.Enqueue(root);
            seen.Add(Key(startJugs, fill));
            int capacity = board.Capacity;

            while (queue.Count > 0)
            {
                if (seen.Count > StateLimit) return false;
                var node = queue.Dequeue();
                if (FilledGoal(node.Fill, goal))
                {
                    if (node.First.HasValue)
                    {
                        move = node.First.Value;
                        return true;
                    }
                    return false;
                }
                for (int a = 0; a < jugCount; a++)
                {
                    var src = node.Jugs[a];
                    if (src.Length == 0) continue;
                    byte top = Ingredient(src[src.Length - 1]);
                    int run = RunLength(src);
                    for (int c = 0; c < cupCount; c++)
                    {
                        int space = goal[c] - node.Fill[c];
                        if (space <= 0) continue;
                        int count = run < space ? run : space;
                        bool match = count > 0;
                        for (int k = 0; k < count; k++)
                        {
                            if (recipe[c][node.Fill[c] + k] != top) match = false;
                        }
                        if (!match) continue;
                        var pour = new PourMove(a, PourKind.Cup, c);
                        var nextJugs = CopyJugs(node.Jugs);
                        nextJugs[a] = Trim(src, count);
                        var nextFill = (byte[])node.Fill.Clone();
                        nextFill[c] = (byte)(nextFill[c] + count);
                        TryEnqueue(seen, queue, nextJugs, nextFill, node, pour);
                    }
                    for (int b = 0; b < jugCount; b++)
                    {
                        if (b == a) continue;
                        var dst = node.Jugs[b];
                        if (dst.Length >= capacity) continue;
                        if (dst.Length > 0 && Ingredient(dst[dst.Length - 1]) != top) continue;
                        int space = capacity - dst.Length;
                        int count = run < space ? run : space;
                        if (count <= 0) continue;
                        if (dst.Length == 0 && count == src.Length) continue;
                        var pour = new PourMove(a, PourKind.Jug, b);
                        var nextJugs = CopyJugs(node.Jugs);
                        nextJugs[a] = Trim(src, count);
                        var grown = new byte[dst.Length + count];
                        for (int k = 0; k < dst.Length; k++) grown[k] = dst[k];
                        for (int k = 0; k < count; k++) grown[dst.Length + k] = top;
                        nextJugs[b] = grown;
                        TryEnqueue(seen, queue, nextJugs, node.Fill, node, pour);
                    }
                }
            }
            return false;
        }

        static void TryEnqueue(HashSet<string> seen, Queue<Node> queue, byte[][] jugs, byte[] fill, Node parent, PourMove pour)
        {
            string key = Key(jugs, fill);
            if (!seen.Add(key)) return;
            queue.Enqueue(new Node
            {
                Jugs = jugs,
                Fill = fill,
                First = parent.IsRoot ? pour : parent.First,
                IsRoot = false
            });
        }

        static bool FilledGoal(byte[] fill, byte[] goal)
        {
            for (int i = 0; i < fill.Length; i++)
                if (fill[i] != goal[i]) return false;
            return true;
        }

        static byte[][] CopyJugs(byte[][] jugs)
        {
            var copy = new byte[jugs.Length][];
            for (int i = 0; i < jugs.Length; i++) copy[i] = jugs[i];
            return copy;
        }

        static byte Ingredient(byte layer) { return (byte)(layer & ~HiddenLayer); }

        static int RunLength(byte[] src)
        {
            byte top = Ingredient(src[src.Length - 1]);
            int n = 1;
            for (int i = src.Length - 2; i >= 0; i--)
            {
                if (src[i] != top) break;
                n++;
            }
            return n;
        }

        static byte[] Trim(byte[] src, int count)
        {
            var next = new byte[src.Length - count];
            for (int i = 0; i < next.Length; i++) next[i] = src[i];
            if (next.Length > 0) next[next.Length - 1] = Ingredient(next[next.Length - 1]);
            return next;
        }

        static string Key(byte[][] jugs, byte[] fill)
        {
            var parts = new string[jugs.Length + 1];
            for (int i = 0; i < jugs.Length; i++)
            {
                if (jugs[i].Length == 0) parts[i] = "-";
                else
                {
                    var chars = new char[jugs[i].Length];
                    for (int k = 0; k < jugs[i].Length; k++)
                    {
                        byte layer = jugs[i][k];
                        char code = Codes[Ingredient(layer)];
                        chars[k] = (layer & HiddenLayer) != 0 ? char.ToLowerInvariant(code) : code;
                    }
                    parts[i] = new string(chars);
                }
            }
            var fills = new string[fill.Length];
            for (int i = 0; i < fill.Length; i++) fills[i] = fill[i].ToString();
            parts[jugs.Length] = string.Join(",", fills);
            return string.Join("|", parts);
        }

        sealed class Node
        {
            public byte[][] Jugs;
            public byte[] Fill;
            public PourMove? First;
            public bool IsRoot;
        }
    }
}
