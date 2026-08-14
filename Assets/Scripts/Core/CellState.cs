using System;

namespace MimoDoku.Core;

/// <summary>
/// 单个棋盘格子的状态，对应网页版游戏里的 CellState 联合类型。
/// </summary>
public enum CellState
{
    Empty = 0,
    Cat = 1,
    Marked = 2,
    AutoMarked = 3,
}

/// <summary>
/// 棋盘状态在撤销栈中的不可变快照。
/// 对应网页版游戏的 GameSnapshot（格子 + 生命数）。
/// </summary>
public sealed class GameSnapshot
{
    /// <summary>撤销栈中捕获的棋盘状态。</summary>
    public CellState[][] Cells = System.Array.Empty<CellState[]>();
    /// <summary>与棋盘一并捕获的生命数。</summary>
    public int Hearts;
}
