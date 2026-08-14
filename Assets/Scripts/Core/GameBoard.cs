using System;
using System.Collections.Generic;

namespace MKG.Sudoku.Core
{
    /// <summary>单个棋盘格的状态。</summary>
    public enum CellState
    {
        Empty,
        Marked,
        Cat,
        AutoMarked,
    }

    /// <summary>供撤销栈使用的某一时刻快照。</summary>
    public struct GameSnapshot
    {
        public CellState[,] cells;
        public int hearts;
    }

    /// <summary>猫咪放置尝试的结果。</summary>
    public enum PlaceResult
    {
        Placed,
        HintPlaced,
        Mistake,
        Blocked,
    }

    /// <summary>
    /// 纯棋盘游戏状态。不依赖 UnityEngine；持有谜题规则：
    /// 猫咪放置、自动标记、提示、撤销历史、爱心与胜负。
    /// </summary>
    public sealed class BoardGame
    {
        public const int MaxHearts = 3;
        public const int MaxHints = 1;
        public const int MaxHistory = 256;

        public GameLevel Level { get; }
        public int Size { get; }

        public CellState[,] Cells { get; private set; }
        public int Hearts { get; private set; }
        public int HintsUsed { get; private set; }
        public int HintsRemaining => MaxHints - HintsUsed;

        /// <summary>撤销历史，最早的在前。绝不超过 <see cref="MaxHistory"/>。</summary>
        public List<GameSnapshot> History { get; } = new List<GameSnapshot>();

        public int CatCount { get; private set; }
        public bool IsComplete => CatCount == Size;
        public bool IsGameOver => Hearts <= 0;

        public BoardGame(GameLevel level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            Size = level.solution.Length;
            Cells = CreateEmptyBoard(Size);
            Hearts = MaxHearts;
            CatCount = 0;
        }

        public static CellState[,] CreateEmptyBoard(int size)
        {
            var cells = new CellState[size, size];
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    cells[r, c] = CellState.Empty;
                }
            }

            return cells;
        }

        public static CellState[,] CloneBoard(CellState[,] source)
        {
            int size = source.GetLength(0);
            var copy = new CellState[size, size];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        /// <summary>
        /// 放置猫咪后，自动标记所有按行 / 列 / 区域 / 不相邻规则
        /// （切比雪夫距离 &lt;= 1）无法放置猫咪的格子。
        /// </summary>
        public static CellState[,] ApplyCat(CellState[,] board, int placedRow, int placedCol, int[][] regions)
        {
            int size = board.GetLength(0);
            var result = CloneBoard(board);
            result[placedRow, placedCol] = CellState.Cat;

            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    if (result[r, c] == CellState.Cat)
                    {
                        continue;
                    }

                    bool sameRow = r == placedRow;
                    bool sameCol = c == placedCol;
                    bool sameRegion = regions[r][c] == regions[placedRow][placedCol];
                    bool touches = Math.Max(Math.Abs(r - placedRow), Math.Abs(c - placedCol)) <= 1;

                    if (sameRow || sameCol || sameRegion || touches)
                    {
                        result[r, c] = CellState.AutoMarked;
                    }
                }
            }

            return result;
        }

        /// <summary>将快照推入撤销栈，最多保留 MaxHistory 条。</summary>
        public void SaveSnapshot()
        {
            History.Add(new GameSnapshot { cells = CloneBoard(Cells), hearts = Hearts });
            if (History.Count > MaxHistory)
            {
                History.RemoveAt(0);
            }
        }

        /// <summary>尝试放置猫咪。返回结果并刷新胜负状态。</summary>
        public PlaceResult PlaceCat(int row, int col, bool isHint = false)
        {
            if (Cells[row, col] == CellState.Cat)
            {
                return PlaceResult.Blocked;
            }

            SaveSnapshot();

            if (Level.solution[row] == col)
            {
                Cells = ApplyCat(Cells, row, col, Level.regions);
                CatCount++;
                if (isHint)
                {
                    HintsUsed++;
                }

                return isHint ? PlaceResult.HintPlaced : PlaceResult.Placed;
            }

            Hearts--;
            return PlaceResult.Mistake;
        }

        /// <summary>在空格 / 标记格上切换手动标记。</summary>
        public void ToggleMark(int row, int col)
        {
            if (Cells[row, col] == CellState.Cat || IsComplete || IsGameOver)
            {
                return;
            }

            SaveSnapshot();
            Cells[row, col] = Cells[row, col] == CellState.Marked ? CellState.Empty : CellState.Marked;
        }

        /// <summary>揭示第一个未解行的正确猫咪位置。</summary>
        public bool TryRevealHint(out int hintRow, out int hintCol)
        {
            hintRow = -1;
            hintCol = -1;

            if (HintsUsed >= MaxHints || IsComplete || IsGameOver)
            {
                return false;
            }

            for (int r = 0; r < Size; r++)
            {
                if (Cells[r, Level.solution[r]] != CellState.Cat)
                {
                    hintRow = r;
                    hintCol = Level.solution[r];
                    return true;
                }
            }

            return false;
        }

        /// <summary>撤销最近一次操作。没有可撤销内容时返回 false。</summary>
        public bool Undo()
        {
            if (History.Count == 0)
            {
                return false;
            }

            GameSnapshot snapshot = History[History.Count - 1];
            History.RemoveAt(History.Count - 1);

            Cells = snapshot.cells;
            Hearts = snapshot.hearts;
            RecomputeCatCount();
            return true;
        }

        /// <summary>将棋盘重置为初始状态，保留当前关卡。</summary>
        public void Reset()
        {
            Cells = CreateEmptyBoard(Size);
            Hearts = MaxHearts;
            HintsUsed = 0;
            CatCount = 0;
            History.Clear();
        }

        /// <summary>恢复完全序列化的对局（用于存档 / 读档流程）。</summary>
        public void Restore(CellState[,] cells, int hearts, int hintsUsed, List<GameSnapshot> history)
        {
            Cells = CloneBoard(cells);
            Hearts = hearts;
            HintsUsed = hintsUsed;
            History.Clear();
            History.AddRange(history);
            RecomputeCatCount();
        }

        private void RecomputeCatCount()
        {
            int count = 0;
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (Cells[r, c] == CellState.Cat)
                    {
                        count++;
                    }
                }
            }

            CatCount = count;
        }
    }
}
