using System;
using System.Collections.Generic;

namespace MimoDoku.Core;

/// <summary>
/// 对 GameLevel 做纯逻辑校验：解是否合法、区域约束，以及
/// "不相邻（含对角）" 的 Chebyshev 规则。另提供小型回溯求解器，
/// 用于断言每个生成的关卡都有唯一解。
/// </summary>
public static class PuzzleValidator
{
    /// <summary>
    /// 当关卡的解满足全部规则时为 true：
    /// 每行/每列各一只猫（排列），每个区域恰有一只猫，
    /// 且任意两只猫的 Chebyshev 距离都不在 &lt;= 1 范围内（不相邻，含对角）。
    /// </summary>
    public static bool IsValidSolution(GameLevel level)
    {
        int size = level.Size;
        int[] sol = level.Solution;
        if (sol.Length != size) return false;

        var colUsed = new bool[size];
        for (int r = 0; r < size; r++)
        {
            int c = sol[r];
            if (c < 0 || c >= size) return false;
            if (colUsed[c]) return false;
            colUsed[c] = true;

            // 与上一行的猫不相邻（含对角）。
            if (r > 0 && System.Math.Abs(sol[r] - sol[r - 1]) <= 1) return false;
        }

        // 每个区域必须恰好包含一只已解的猫。
        var regionSeen = new System.Collections.Generic.HashSet<int>();
        for (int r = 0; r < size; r++)
            for (int c = 0; c < size; c++)
                regionSeen.Add(level.Regions[r][c]);

        var regionCatCount = new System.Collections.Generic.Dictionary<int, int>();
        for (int r = 0; r < size; r++)
        {
            int reg = level.Regions[r][sol[r]];
            regionCatCount.TryGetValue(reg, out int n);
            regionCatCount[reg] = n + 1;
        }

        if (regionCatCount.Count != regionSeen.Count) return false;
        foreach (int count in regionCatCount.Values)
            if (count != 1) return false;

        return true;
    }

    /// <summary>
    /// 统计解的数量，最多数到 <paramref name="limit"/> 个。结构良好的关卡恰好有 1 个解。
    /// </summary>
    public static int CountSolutions(GameLevel level, int limit = 2)
    {
        int size = level.Size;
        int[][] regions = level.Regions;
        var regionCount = new System.Collections.Generic.Dictionary<int, int>();
        var colUsed = new bool[size];
        int[] cols = new int[size];
        int found = 0;

        void Backtrack(int row)
        {
            if (found >= limit) return;
            if (row == size)
            {
                found++;
                return;
            }
            for (int c = 0; c < size; c++)
            {
                if (colUsed[c]) continue;
                if (row > 0 && System.Math.Abs(c - cols[row - 1]) <= 1) continue;

                int reg = regions[row][c];
                regionCount.TryGetValue(reg, out int rc);
                if (rc >= 1) continue; // 该区域已有猫

                colUsed[c] = true;
                cols[row] = c;
                regionCount[reg] = rc + 1;

                Backtrack(row + 1);

                colUsed[c] = false;
                if (regionCount[reg] == 1) regionCount.Remove(reg);
                else regionCount[reg] = rc;
            }
        }

        Backtrack(0);
        return found;
    }
}
