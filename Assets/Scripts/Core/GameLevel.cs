using System;

namespace MimoDoku.Core;

/// <summary>
/// 一个谜题的定义。对应网页版游戏的 GameLevel 类型。
/// regions[row][col] = 该格子所属区域 id；solution[row] = 该行猫所在的列。
/// </summary>
public sealed class GameLevel
{
    /// <summary>关卡标识（从 1 开始编号）。</summary>
    public int Id;
    /// <summary>regions[row][col] = 该格子所属的区域 id。</summary>
    public int[][] Regions = System.Array.Empty<int[]>();
    /// <summary>Solution[row] = 该行猫所在的列索引。</summary>
    public int[] Solution = System.Array.Empty<int>();

    /// <summary>棋盘为 size × size（每行一只猫）。</summary>
    public int Size => Solution.Length;
}
