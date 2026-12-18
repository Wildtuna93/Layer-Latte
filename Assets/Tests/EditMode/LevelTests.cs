using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace LayerLatte
{
    public class LevelTests
    {
        Catalog catalog;

        [SetUp]
        public void Load()
        {
            string path = Path.Combine(Application.dataPath, "Resources/levels.json");
            catalog = LevelData.LoadFromFile(path);
        }

        [Test]
        public void AllLevelsLoadAndBalance()
        {
            Assert.AreEqual(30, catalog.Levels.Count);
            for (int i = 0; i < catalog.Levels.Count; i++)
            {
                var level = catalog.Levels[i];
                Assert.AreEqual(i + 1, level.Id);
                var need = new Dictionary<char, int>();
                var have = new Dictionary<char, int>();
                for (int g = 0; g < level.Drinks.Length; g++)
                {
                    var recipe = catalog.Recipes[level.Drinks[g]];
                    for (int k = 0; k < recipe.Length; k++) Add(need, recipe[k]);
                }
                for (int j = 0; j < level.Jugs.Count; j++)
                    for (int k = 0; k < level.Jugs[j].Length; k++) Add(have, level.Jugs[j][k]);
                Assert.AreEqual(need.Count, have.Count, "level " + level.Id);
                foreach (var pair in need)
                    Assert.AreEqual(pair.Value, have[pair.Key], "level " + level.Id + " " + pair.Key);
            }
        }

        [Test]
        [Timeout(180000)]
        public void SolverMatchesMinMoves()
        {
            for (int i = 0; i < catalog.Levels.Count; i++)
            {
                var level = catalog.Levels[i];
                var board = BoardState.FromLevel(level, catalog);
                int moves = CountMoves(board);
                Assert.AreEqual(level.MinMoves, moves, "level " + level.Id);
            }
        }

        [Test]
        public void IllegalPoursDoNotSpendAMove()
        {
            var board = BoardState.FromLevel(catalog.Get(1), catalog);
            int before = board.MovesUsed;
            Assert.IsFalse(board.CanPourCup(0, 0));
            Assert.AreEqual(before, board.MovesUsed);
            var blocked = new BoardState();
            blocked.Capacity = 1;
            blocked.Recipe = new[] { new[] { 'F' } };
            blocked.Filled = new[] { 0 };
            blocked.Jugs.Add(Stack('E'));
            blocked.Jugs.Add(Stack('M'));
            Assert.IsFalse(blocked.CanPourJug(0, 1));
            Assert.IsFalse(blocked.CanPourCup(0, 0));
            Assert.IsFalse(blocked.HasAnyMove());
        }

        [Test]
        public void UndoRestoresStacksAndMove()
        {
            var board = BoardState.FromLevel(catalog.Get(1), catalog);
            var before = board.Clone();
            var move = new PourMove(1, PourKind.Cup, 0);
            Assert.IsTrue(board.Can(move));
            var record = board.Commit(move);
            Assert.AreEqual(before.MovesUsed + 1, board.MovesUsed);
            board.Revert(record);
            Assert.IsTrue(board.SameStack(before));
        }

        [Test]
        public void StarsFollowThresholdsAndExtraMovesCap()
        {
            var board = BoardState.FromLevel(catalog.Get(1), catalog);
            board.MovesUsed = 3;
            Assert.AreEqual(3, board.Stars());
            board.MovesUsed = 6;
            Assert.AreEqual(2, board.Stars());
            board.MovesUsed = 7;
            Assert.AreEqual(1, board.Stars());
            board.ExtraMovesTaken = true;
            board.MovesUsed = 3;
            Assert.AreEqual(1, board.Stars());
        }

        static int CountMoves(BoardState board)
        {
            int guard = 0;
            while (!board.IsWin)
            {
                PourMove move;
                bool found = Solver.TryBestMove(board, out move);
                if (!found) return -1;
                board.Commit(move);
                guard++;
                if (guard > 40) return -2;
            }
            return board.MovesUsed;
        }

        static List<Portion> Stack(char code)
        {
            return new List<Portion> { new Portion { Code = code, Id = 1, Revealed = true } };
        }

        static void Add(Dictionary<char, int> map, char code)
        {
            int value;
            map.TryGetValue(code, out value);
            map[code] = value + 1;
        }
    }
}
