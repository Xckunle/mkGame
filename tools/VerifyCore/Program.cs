using MimoDoku.Core;

/// <summary>
/// 独立的 PuzzleCore 性质测试驱动。通过 .NET SDK 运行，无需 Unity。
/// 退出码 = 失败的检查数（0 表示全部通过）。
/// </summary>
internal static class Program
{
    private static int _failures;

    private static void Check(string name, bool condition)
    {
        if (condition)
            Console.WriteLine("  ok   " + name);
        else
        {
            _failures++;
            Console.WriteLine("  FAIL " + name);
        }
    }

    private static void Main()
    {
        Console.WriteLine("== MimoDoku PuzzleCore verification ==");
        TestDailyIndex();
        TestLevelGeneration();
        TestApplyCat();
        TestHint();
        TestMistake();
        TestWin();
        TestUndo();

        Console.WriteLine();
        if (_failures == 0)
            Console.WriteLine("ALL CHECKS PASSED");
        else
            Console.WriteLine(_failures + " CHECK(S) FAILED");

        Environment.Exit(_failures);
    }

    private static void TestDailyIndex()
    {
        Console.WriteLine("[daily index]");
        const string date = "2026-08-13";
        int a = DailyIndex.GetDailyLevelIndex(date);
        int b = DailyIndex.GetDailyLevelIndex(date);
        Check("deterministic for same date", a == b);
        Check("in range [0,80)", a >= 0 && a < LevelGenerator.LEVEL_COUNT);

        var indices = new System.Collections.Generic.List<int>();
        bool allInRange = true;
        bool anyConsecutiveEqual = false;
        var start = new DateTime(2026, 1, 1);
        for (int i = 0; i < 60; i++)
        {
            string d = start.AddDays(i).ToString("yyyy-MM-dd");
            int idx = DailyIndex.GetDailyLevelIndex(d);
            if (idx < 0 || idx >= LevelGenerator.LEVEL_COUNT) allInRange = false;
            if (i > 0 && indices[i - 1] == idx) anyConsecutiveEqual = true;
            indices.Add(idx);
        }
        var distinct = new System.Collections.Generic.HashSet<int>(indices);
        Check("60 consecutive days all in range", allInRange);
        Check("60 days map to >= 40 distinct levels (good spread)", distinct.Count >= 40);
        Check("no two consecutive days pick the same level", !anyConsecutiveEqual);
        Console.WriteLine("       (distinct levels over 60 days = " + distinct.Count + ")");
    }

    private static void TestLevelGeneration()
    {
        Console.WriteLine("[level generation]");
        Check("exactly 80 levels", LevelGenerator.GameLevels.Length == LevelGenerator.LEVEL_COUNT);

        int invalid = 0;
        int nonUnique = 0;
        for (int i = 0; i < LevelGenerator.LEVEL_COUNT; i++)
        {
            GameLevel level = LevelGenerator.GameLevels[i];
            if (!PuzzleValidator.IsValidSolution(level)) invalid++;
            if (PuzzleValidator.CountSolutions(level, 2) != 1) nonUnique++;
        }
        Check("all 80 levels have a valid solution", invalid == 0);
        Check("all 80 levels have a UNIQUE solution", nonUnique == 0);
    }

    private static void TestApplyCat()
    {
        Console.WriteLine("[auto-mark / applyCat]");
        GameLevel level = LevelGenerator.GetLevel(0);
        var game = new PuzzleGame(level) { AutoMark = true };
        int solCol = level.Solution[0];

        bool placed = game.PlaceCat(0, solCol);
        Check("placing at the correct cell returns true", placed);
        Check("the placed cell is a Cat", game.Cells[0][solCol] == CellState.Cat);

        bool rowOk = true;
        for (int c = 0; c < level.Size; c++)
            if (c != solCol && game.Cells[0][c] != CellState.AutoMarked) rowOk = false;
        Check("entire same row becomes auto-marked", rowOk);

        bool colOk = true;
        for (int r = 0; r < level.Size; r++)
            if (r != 0 && game.Cells[r][solCol] != CellState.AutoMarked) colOk = false;
        Check("entire same column becomes auto-marked", colOk);

        // 已放置的猫永远不会被 auto-mark 覆盖。
        var game2 = new PuzzleGame(level) { AutoMark = true };
        game2.PlaceCat(0, level.Solution[0]);
        game2.PlaceCat(1, level.Solution[1]);
        Check("previously placed cats remain Cat after a new placement",
            game2.Cells[0][level.Solution[0]] == CellState.Cat &&
            game2.Cells[1][level.Solution[1]] == CellState.Cat);
    }

    private static void TestHint()
    {
        Console.WriteLine("[hint]");
        GameLevel level = LevelGenerator.GetLevel(0);
        var game = new PuzzleGame(level);
        bool used = game.ShowHint();
        Check("hint succeeds on an empty board", used);
        Check("hint consumes the single allowed hint", game.HintsRemaining == 0);
        Check("hint places the first unsolved row's correct cat",
            game.Cells[0][level.Solution[0]] == CellState.Cat);

        bool second = game.ShowHint();
        Check("no hint available after the first one", !second);
    }

    private static void TestMistake()
    {
        Console.WriteLine("[mistake handling]");
        GameLevel level = LevelGenerator.GetLevel(0);
        var game = new PuzzleGame(level);
        int wrong = (level.Solution[0] + 1) % level.Size;
        bool placed = game.PlaceCat(0, wrong);
        Check("wrong column placement returns false", !placed);
        Check("wrong placement costs a heart", game.Hearts == PuzzleGame.STARTING_HEARTS - 1);
        Check("wrong placement leaves no cat on the board", game.CatCount == 0);
        Check("the wrong cell is not marked as a cat", game.Cells[0][wrong] != CellState.Cat);
    }

    private static void TestWin()
    {
        Console.WriteLine("[win condition]");
        GameLevel level = LevelGenerator.GetLevel(0);
        var game = new PuzzleGame(level) { AutoMark = true };
        for (int r = 0; r < level.Size; r++)
            game.PlaceCat(r, level.Solution[r]);
        Check("all correct placements -> complete", game.IsComplete);
        Check("no hearts lost when all placements correct", game.Hearts == PuzzleGame.STARTING_HEARTS);
    }

    private static void TestUndo()
    {
        Console.WriteLine("[undo]");
        GameLevel level = LevelGenerator.GetLevel(0);
        var game = new PuzzleGame(level);
        game.MarkCell(2, 3);
        Check("manual mark sets Marked", game.Cells[2][3] == CellState.Marked);
        Check("snapshot recorded", game.History.Count == 1);
        bool undone = game.Undo();
        Check("undo returns true", undone);
        Check("undo clears the mark", game.Cells[2][3] == CellState.Empty);
        Check("undo clears the snapshot", game.History.Count == 0);
    }
}
