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
        public void ShortestSolutionEarnsThreeStarsOnEveryLevel()
        {
            for (int i = 0; i < catalog.Levels.Count; i++)
            {
                var level = catalog.Levels[i];
                var board = BoardState.FromLevel(level, catalog);
                int moves = CountMoves(board);
                Assert.Greater(moves, 0, "level " + level.Id + " must be solvable");
                Assert.AreEqual(level.MinMoves, moves, "level " + level.Id);
                Assert.LessOrEqual(moves, level.MoveLimit, "level " + level.Id);
                Assert.IsTrue(board.IsWin, "level " + level.Id);
                Assert.AreEqual(3, board.Stars(), "earned stars for level " + level.Id);
                Assert.AreEqual(3, board.ForecastStars(), "preview stars for level " + level.Id);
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
        public void StackedSameLiquidPoursTogether()
        {
            var board = new BoardState();
            board.Capacity = 4;
            board.Recipe = new[] { new[] { 'E', 'M', 'M' } };
            board.Filled = new[] { 1 };
            board.Jugs.Add(Stack('E', 'M', 'M'));
            board.Jugs.Add(Stack('M'));
            var intoJug = new PourMove(0, PourKind.Jug, 1);
            Assert.AreEqual(2, board.Amount(intoJug));
            board.Commit(intoJug);
            Assert.AreEqual(1, board.Jugs[0].Count);
            Assert.AreEqual('E', board.Jugs[0][0].Code);
            Assert.AreEqual(3, board.Jugs[1].Count);
            Assert.AreEqual(1, board.MovesUsed);

            board = new BoardState();
            board.Capacity = 4;
            board.Recipe = new[] { new[] { 'F', 'F' } };
            board.Filled = new[] { 0 };
            board.Jugs.Add(Stack('E', 'F', 'F'));
            var intoCup = new PourMove(0, PourKind.Cup, 0);
            Assert.AreEqual(2, board.Amount(intoCup));
            var record = board.Commit(intoCup);
            Assert.AreEqual(2, board.Filled[0]);
            Assert.AreEqual(1, board.Jugs[0].Count);
            board.Revert(record);
            Assert.AreEqual(0, board.Filled[0]);
            Assert.AreEqual(3, board.Jugs[0].Count);
            Assert.AreEqual('F', board.Jugs[0][2].Code);

            board = new BoardState();
            board.Capacity = 4;
            board.Recipe = new[] { new[] { 'E', 'M', 'F' } };
            board.Filled = new[] { 1 };
            board.EnsurePoured();
            board.Poured[0][0] = 'E';
            board.Jugs.Add(Stack('S', 'M', 'M'));
            var latte = new PourMove(0, PourKind.Cup, 0);
            Assert.IsFalse(board.CanPourCup(0, 0));
            Assert.IsTrue(board.CanPourCup(0, 0, requireRecipe: false));
            Assert.AreEqual(2, board.Amount(latte));
            board.Commit(latte);
            Assert.AreEqual(3, board.Filled[0]);
            Assert.AreEqual('M', board.Poured[0][1]);
            Assert.AreEqual('M', board.Poured[0][2]);
            Assert.AreEqual(1, board.Jugs[0].Count);
            Assert.IsTrue(board.OrderFailed());
            Assert.IsFalse(board.IsWin);
        }

        [TestCase(PourKind.Jug)]
        [TestCase(PourKind.Cup)]
        public void AHiddenMatchingLayerNeedsItsOwnPour(PourKind kind)
        {
            var board = new BoardState();
            board.HiddenLayers = true;
            board.Recipe = new[] { new[] { 'M', 'M' } };
            board.Filled = new[] { 0 };
            board.Jugs.Add(Stack('M', 'M', 'M'));
            board.Jugs[0][0].Revealed = false;
            board.Jugs[0][1].Revealed = false;
            board.Jugs.Add(new List<Portion>());

            var pour = new PourMove(0, kind, kind == PourKind.Jug ? 1 : 0);
            Assert.AreEqual(1, board.Amount(pour));
            Assert.IsTrue(board.Can(pour));
            var record = board.Commit(pour);

            Assert.AreEqual(1, record.Portions.Length);
            Assert.IsTrue(board.Jugs[0][1].Revealed);
            Assert.IsFalse(board.Jugs[0][0].Revealed);
            Assert.AreEqual(1, board.Amount(pour));
            if (kind == PourKind.Cup) Assert.AreEqual(1, board.Filled[0]);
            else Assert.AreEqual(1, board.Jugs[1].Count);
        }

        [Test]
        public void HintCanUseVisibleMilkWithoutCommittingTheHiddenMilk()
        {
            var board = new BoardState();
            board.HiddenLayers = true;
            board.Recipe = new[] { new[] { 'M', 'F', 'M' } };
            board.Filled = new[] { 0 };
            board.Jugs.Add(Stack('M', 'M'));
            board.Jugs[0][0].Revealed = false;
            board.Jugs.Add(Stack('F'));

            Assert.IsTrue(Solver.TryBestMove(board, out var first));
            Assert.AreEqual(PourKind.Cup, first.Kind);
            Assert.AreEqual(0, first.From);
            Assert.AreEqual(1, board.Amount(first));
            board.Commit(first);
            Assert.AreEqual(3, CountMoves(board));
            Assert.IsTrue(board.IsWin);
        }

        [Test]
        public void WrongFirstLayerCanBePouredWithoutRecipeProtection()
        {
            var board = BoardState.FromLevel(catalog.Get(6), catalog);
            var move = new PourMove(0, PourKind.Cup, 0);
            Assert.IsFalse(board.CanPourCup(0, 0));
            Assert.IsTrue(board.CanPourCup(0, 0, requireRecipe: false));
            Assert.AreEqual(1, board.Amount(move));
            board.Commit(move);
            Assert.AreEqual('F', board.Poured[0][0]);
            Assert.AreEqual(1, board.MovesUsed);
            Assert.IsTrue(board.OrderFailed());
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

        static List<Portion> Stack(params char[] codes)
        {
            var stack = new List<Portion>();
            for (int i = 0; i < codes.Length; i++)
                stack.Add(new Portion { Code = codes[i], Id = i + 1, Revealed = true });
            return stack;
        }

        static void Add(Dictionary<char, int> map, char code)
        {
            int value;
            map.TryGetValue(code, out value);
            map[code] = value + 1;
        }
    }
}
