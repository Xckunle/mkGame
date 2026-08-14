using System;

namespace MimoDoku.Core;

/// <summary>
/// 每日挑战的关卡选取。忠实移植自网页版的 getDailyLevelIndex：
/// 对 "mimodoku:&lt;YYYY-MM-DD&gt;" 做 FNV-1a 哈希，再对关卡数取模。
/// Math.imul 的 32 位溢出语义用 unchecked uint 运算精确复刻。
/// </summary>
public static class DailyIndex
{
    private const uint FnvOffset = 2166136261u;
    private const uint FnvPrime = 16777619u;

    public static int GetDailyLevelIndex(string date)
    {
        uint hash = FnvOffset;
        string input = "mimodoku:" + date;
        foreach (char ch in input)
        {
            hash ^= (uint)ch;
            hash = unchecked(hash * FnvPrime);
        }
        return (int)(hash % (uint)LevelGenerator.LEVEL_COUNT);
    }
}
