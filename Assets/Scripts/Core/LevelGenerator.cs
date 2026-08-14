using System;
using System.Linq;

namespace MimoDoku.Core;

/// <summary>
/// 以确定性方式生成 80 个关卡，并计算每日挑战的索引哈希。
/// 忠实移植自网页版工程（src/game/levels.ts）：
/// 6 个基础关卡 × 4 种对称变换 × 一组确定性的基础/变换映射，
/// 并对每个关卡的区域颜色做重映射。
/// </summary>
public static class LevelGenerator
{
    /// <summary>生成的关卡总数（6 个基础关卡 × 4 种变换）。</summary>
    public const int LEVEL_COUNT = 80;

    private enum BoardTransform { Horizontal, Identity, Rotate, Vertical }

    private static readonly BoardTransform[] _transforms =
    {
        BoardTransform.Identity,
        BoardTransform.Horizontal,
        BoardTransform.Vertical,
        BoardTransform.Rotate,
    };

    /// <summary>区域调色板（9 种颜色），保留以与网页版保持一致。</summary>
    public static readonly string[] RegionColors =
    {
        "#79c96b", "#f3c451", "#ec7fa5", "#74a8dc", "#a68fd4",
        "#d98661", "#55c0c4", "#d08ac1", "#b6d85e",
    };

    private static readonly GameLevel[] _baseLevels =
    {
        // 关卡 1（尺寸 5）
        new GameLevel
        {
            Id = 1,
            Solution = new[] { 1, 3, 0, 2, 4 },
            Regions = new[]
            {
                new[] { 2, 0, 0, 1, 1 },
                new[] { 2, 1, 1, 1, 4 },
                new[] { 2, 1, 1, 1, 4 },
                new[] { 2, 1, 3, 1, 4 },
                new[] { 2, 1, 1, 4, 4 },
            },
        },
        // 关卡 2（尺寸 5）
        new GameLevel
        {
            Id = 2,
            Solution = new[] { 4, 1, 3, 0, 2 },
            Regions = new[]
            {
                new[] { 1, 1, 1, 0, 0 },
                new[] { 1, 1, 2, 2, 0 },
                new[] { 2, 2, 2, 2, 0 },
                new[] { 3, 4, 4, 0, 0 },
                new[] { 3, 3, 4, 0, 0 },
            },
        },
        // 关卡 3（尺寸 6）
        new GameLevel
        {
            Id = 3,
            Solution = new[] { 5, 3, 1, 4, 2, 0 },
            Regions = new[]
            {
                new[] { 1, 1, 1, 1, 0, 0 },
                new[] { 1, 1, 1, 1, 1, 3 },
                new[] { 2, 2, 4, 1, 3, 3 },
                new[] { 2, 2, 4, 1, 3, 3 },
                new[] { 2, 4, 4, 3, 3, 3 },
                new[] { 5, 4, 4, 3, 3, 3 },
            },
        },
        // 关卡 4（尺寸 7）
        new GameLevel
        {
            Id = 4,
            Solution = new[] { 5, 0, 4, 1, 3, 6, 2 },
            Regions = new[]
            {
                new[] { 3, 3, 3, 3, 0, 0, 0 },
                new[] { 1, 3, 3, 2, 2, 0, 0 },
                new[] { 3, 3, 3, 3, 2, 0, 0 },
                new[] { 3, 3, 3, 2, 2, 5, 5 },
                new[] { 3, 3, 3, 4, 2, 5, 5 },
                new[] { 3, 3, 3, 3, 3, 3, 5 },
                new[] { 6, 6, 6, 3, 3, 3, 5 },
            },
        },
        // 关卡 5（尺寸 8）
        new GameLevel
        {
            Id = 5,
            Solution = new[] { 4, 1, 5, 2, 6, 3, 7, 0 },
            Regions = new[]
            {
                new[] { 3, 1, 0, 0, 0, 2, 2, 2 },
                new[] { 3, 1, 0, 0, 0, 2, 2, 2 },
                new[] { 3, 3, 3, 5, 5, 2, 2, 2 },
                new[] { 3, 3, 3, 5, 5, 2, 2, 2 },
                new[] { 5, 5, 5, 5, 5, 2, 4, 6 },
                new[] { 5, 5, 5, 5, 2, 2, 4, 6 },
                new[] { 5, 5, 5, 5, 5, 5, 6, 6 },
                new[] { 7, 7, 5, 5, 5, 6, 6, 6 },
            },
        },
        // 关卡 6（尺寸 8）
        new GameLevel
        {
            Id = 6,
            Solution = new[] { 3, 6, 2, 5, 1, 4, 0, 7 },
            Regions = new[]
            {
                new[] { 2, 2, 2, 0, 0, 0, 1, 3 },
                new[] { 2, 2, 2, 0, 0, 0, 1, 3 },
                new[] { 2, 2, 2, 5, 5, 3, 3, 3 },
                new[] { 2, 2, 2, 5, 5, 3, 3, 3 },
                new[] { 6, 4, 2, 5, 5, 5, 5, 5 },
                new[] { 6, 4, 2, 2, 5, 5, 5, 5 },
                new[] { 6, 6, 5, 5, 5, 5, 5, 5 },
                new[] { 6, 6, 6, 5, 5, 5, 7, 7 },
            },
        },
    };

    private static GameLevel TransformLevel(GameLevel level, int id, BoardTransform transform)
    {
        int size = level.Size;
        int colorOffset = (id - 1) % size;

        int Remap(int region) => (region + colorOffset) % size;

        int[][] TransformRegions(int[][] regions)
        {
            switch (transform)
            {
                case BoardTransform.Horizontal:
                    return regions.Select(row => row.Reverse().Select(Remap).ToArray()).ToArray();
                case BoardTransform.Vertical:
                    return regions.Reverse().Select(row => row.Select(Remap).ToArray()).ToArray();
                case BoardTransform.Rotate:
                    return regions
                        .Reverse()
                        .Select(row => row.Reverse().Select(Remap).ToArray())
                        .ToArray();
                default: // 恒等变换（原样）
                    return regions.Select(row => row.Select(Remap).ToArray()).ToArray();
            }
        }

        int[] TransformSolution(int[] solution)
        {
            switch (transform)
            {
                case BoardTransform.Horizontal:
                    return solution.Select(c => size - 1 - c).ToArray();
                case BoardTransform.Vertical:
                    return solution.Reverse().ToArray();
                case BoardTransform.Rotate:
                    return solution.Reverse().Select(c => size - 1 - c).ToArray();
                default: // 恒等变换（原样）
                    return (int[])solution.Clone();
            }
        }

        return new GameLevel
        {
            Id = id,
            Regions = TransformRegions(level.Regions),
            Solution = TransformSolution(level.Solution),
        };
    }

    private static int GetBaseLevelIndex(int index)
    {
        if (index < 8) return index % 3;
        if (index < 28) return 2 + (index % 2);
        return 4 + (index % 2);
    }

    /// <summary>80 个确定性关卡，仅生成一次。</summary>
    public static readonly GameLevel[] GameLevels = BuildLevels();

    private static GameLevel[] BuildLevels()
    {
        var levels = new GameLevel[LEVEL_COUNT];
        for (int index = 0; index < LEVEL_COUNT; index++)
        {
            GameLevel baseLevel = _baseLevels[GetBaseLevelIndex(index)] ?? _baseLevels[0];
            BoardTransform transform = _transforms[(index / 2) % _transforms.Length];
            levels[index] = TransformLevel(baseLevel, index + 1, transform);
        }
        return levels;
    }

    /// <summary>返回索引 <paramref name="index"/> 对应的关卡；越界时钳制为第一个关卡。</summary>
    public static GameLevel GetLevel(int index)
    {
        if (index < 0 || index >= LEVEL_COUNT)
            index = 0;
        return GameLevels[index];
    }
}
