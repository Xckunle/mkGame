using System;
using System.Collections.Generic;

namespace MimoDoku.Core;

/// <summary>
/// 有状态、零 Unity 依赖的谜题引擎，驱动一局游戏会话。对应网页版
/// GameplayPage 的状态机：放/收猫、手动标记、auto-mark、提示、
/// 撤销、生命数，以及完成判定。
/// </summary>
public sealed class PuzzleGame
{
    public const int STARTING_HEARTS = 3;
    public const int HINTS_PER_GAME = 1;

    private readonly GameLevel _level;

    public GameLevel Level => _level;
    public CellState[][] Cells { get; private set; } = System.Array.Empty<CellState[]>();
    public int Hearts { get; private set; } = STARTING_HEARTS;
    public int HintsRemaining { get; private set; } = HINTS_PER_GAME;
    public System.Collections.Generic.List<GameSnapshot> History { get; } = new();
    public int ElapsedSeconds { get; set; }

    /// <summary>为 true 时，放猫会自动标记冲突格子（网页版偏好设置）。</summary>
    public bool AutoMark { get; set; } = true;

    public bool IsComplete => CatCount == _level.Size;
    public bool IsFailed => Hearts <= 0;

    public int CatCount
    {
        get
        {
            int n = 0;
            for (int r = 0; r < _level.Size; r++)
                for (int c = 0; c < _level.Size; c++)
                    if (Cells[r][c] == CellState.Cat) n++;
            return n;
        }
    }

    public PuzzleGame(GameLevel level)
    {
        _level = level;
        Cells = CreateEmptyBoard(level.Size);
    }

    /// <summary>构建一个 size × size 的空棋盘（所有格子均为 Empty）。</summary>
    public static CellState[][] CreateEmptyBoard(int size)
    {
        var board = new CellState[size][];
        for (int r = 0; r < size; r++)
            board[r] = new CellState[size];
        return board;
    }

    /// <summary>深拷贝整张棋盘（交错数组 CellState[][]）。</summary>
    public static CellState[][] Clone(CellState[][] cells)
    {
        int size = cells.Length;
        var copy = new CellState[size][];
        for (int r = 0; r < size; r++)
            copy[r] = (CellState[])cells[r].Clone();
        return copy;
    }

    /// <summary>
    /// 标记所有与 (row,column) 处猫冲突的格子：同行、同列、同区域，
    /// 或 Chebyshev 距离 &lt;= 1 的 8 邻域格子。
    /// </summary>
    public static CellState[][] ApplyCat(CellState[][] cells, int row, int column, int[][] regions)
    {
        int size = cells.Length;
        int catRegion = regions[row][column];
        var result = new CellState[size][];

        for (int r = 0; r < size; r++)
        {
            result[r] = new CellState[size];
            for (int c = 0; c < size; c++)
            {
                if (r == row && c == column) { result[r][c] = CellState.Cat; continue; }
                if (cells[r][c] == CellState.Cat) { result[r][c] = CellState.Cat; continue; }

                bool sharesRow = r == row;
                bool sharesColumn = c == column;
                bool sharesRegion = regions[r][c] == catRegion;
                bool touches = System.Math.Abs(r - row) <= 1 && System.Math.Abs(c - column) <= 1;

                result[r][c] = (sharesRow || sharesColumn || sharesRegion || touches)
                    ? CellState.AutoMarked
                    : cells[r][c];
            }
        }
        return result;
    }

    private void SaveSnapshot()
    {
        History.Add(new GameSnapshot { Cells = Clone(Cells), Hearts = Hearts });
    }

    /// <summary>
    /// 尝试在 (row,column) 放一只猫。放错列会扣除一颗生命且不放置任何猫。
    /// 若成功放上猫（或命中提示）则返回 true。
    /// </summary>
    public bool PlaceCat(int row, int column, bool isHint = false)
    {
        if (IsComplete || IsFailed || Cells[row][column] == CellState.Cat) return false;
        SaveSnapshot();

        if (_level.Solution[row] != column)
        {
            Hearts = System.Math.Max(0, Hearts - 1);
            return false;
        }

        Cells = AutoMark
            ? ApplyCat(Cells, row, column, _level.Regions)
            : PlaceSingle(Cells, row, column);
        return true;
    }

    private static CellState[][] PlaceSingle(CellState[][] cells, int row, int column)
    {
        var next = Clone(cells);
        next[row][column] = CellState.Cat;
        return next;
    }

    /// <summary>在空/已标记格子上切换手动标记（猫格除外）。</summary>
    public bool MarkCell(int row, int column)
    {
        if (IsComplete || IsFailed || Cells[row][column] == CellState.Cat) return false;
        SaveSnapshot();
        Cells[row][column] = Cells[row][column] == CellState.Marked
            ? CellState.Empty
            : CellState.Marked;
        return true;
    }

    /// <summary>收回 (row,column) 处已放置的猫（仅当该格确为猫时）。</summary>
    public bool RemoveCat(int row, int column)
    {
        if (IsComplete || IsFailed || Cells[row][column] != CellState.Cat) return false;
        SaveSnapshot();
        Cells[row][column] = CellState.Empty;
        return true;
    }

    /// <summary>回退到上一个快照（棋盘 + 生命数）。</summary>
    public bool Undo()
    {
        if (History.Count == 0) return false;
        GameSnapshot prev = History[^1];
        Cells = Clone(prev.Cells);
        Hearts = prev.Hearts;
        History.RemoveAt(History.Count - 1);
        return true;
    }

    /// <summary>
    /// 揭示第一只尚未放对猫的解放行。当无提示可用或棋盘已解完时返回 false。
    /// </summary>
    public bool ShowHint()
    {
        if (HintsRemaining <= 0 || IsComplete) return false;
        int row = -1;
        for (int r = 0; r < _level.Size; r++)
        {
            if (Cells[r][_level.Solution[r]] != CellState.Cat)
            {
                row = r;
                break;
            }
        }
        if (row < 0) return false;

        HintsRemaining--;
        return PlaceCat(row, _level.Solution[row], isHint: true);
    }
}
