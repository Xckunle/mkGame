using System;

namespace MKG.Sudoku.Core
{
    /// <summary>
    /// 单个确定性的猫咪放置谜题。
    /// 每个解条目代表该行的猫咪列。区域连续、恰好包含一只已解猫咪，
    /// 且在行 / 列 / 不相邻规则下具有唯一解。
    /// </summary>
    [Serializable]
    public sealed class GameLevel
    {
        public int id;
        public int[][] regions;
        public int[] solution;
    }

    /// <summary>
    /// 确定性的 80 关关卡库，外加每日（FNV-1a）索引。
    /// 纯逻辑，不依赖 UnityEngine，可进行无头单元测试。
    /// </summary>
    public static class LevelLibrary
    {
        private const string DailyNamespace = "mimodoku:";

        private enum BoardTransform
        {
            Identity,
            Horizontal,
            Vertical,
            Rotate,
        }

        private static readonly GameLevel[] BaseLevels =
        {
            new GameLevel
            {
                id = 1,
                solution = new[] { 1, 3, 0, 2, 4 },
                regions = new[]
                {
                    new[] { 2, 0, 0, 1, 1 },
                    new[] { 2, 1, 1, 1, 4 },
                    new[] { 2, 1, 1, 1, 4 },
                    new[] { 2, 1, 3, 1, 4 },
                    new[] { 2, 1, 1, 4, 4 },
                },
            },
            new GameLevel
            {
                id = 2,
                solution = new[] { 4, 1, 3, 0, 2 },
                regions = new[]
                {
                    new[] { 1, 1, 1, 0, 0 },
                    new[] { 1, 1, 2, 2, 0 },
                    new[] { 2, 2, 2, 2, 0 },
                    new[] { 3, 4, 4, 0, 0 },
                    new[] { 3, 3, 4, 0, 0 },
                },
            },
            new GameLevel
            {
                id = 3,
                solution = new[] { 5, 3, 1, 4, 2, 0 },
                regions = new[]
                {
                    new[] { 1, 1, 1, 1, 0, 0 },
                    new[] { 1, 1, 1, 1, 1, 3 },
                    new[] { 2, 2, 4, 1, 3, 3 },
                    new[] { 2, 2, 4, 1, 3, 3 },
                    new[] { 2, 4, 4, 3, 3, 3 },
                    new[] { 5, 4, 4, 3, 3, 3 },
                },
            },
            new GameLevel
            {
                id = 4,
                solution = new[] { 5, 0, 4, 1, 3, 6, 2 },
                regions = new[]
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
            new GameLevel
            {
                id = 5,
                solution = new[] { 4, 1, 5, 2, 6, 3, 7, 0 },
                regions = new[]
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
            new GameLevel
            {
                id = 6,
                solution = new[] { 3, 6, 2, 5, 1, 4, 0, 7 },
                regions = new[]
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

        private static readonly BoardTransform[] Transforms =
        {
            BoardTransform.Identity,
            BoardTransform.Horizontal,
            BoardTransform.Vertical,
            BoardTransform.Rotate,
        };

        private static GameLevel TransformLevel(GameLevel level, int id, BoardTransform transform)
        {
            int size = level.solution.Length;
            int colorOffset = (id - 1) % size;

            int[][] RemapColors(int[][] regions)
            {
                var result = new int[size][];
                for (int r = 0; r < size; r++)
                {
                    result[r] = new int[size];
                    for (int c = 0; c < size; c++)
                    {
                        result[r][c] = (regions[r][c] + colorOffset) % size;
                    }
                }

                return result;
            }

            switch (transform)
            {
                case BoardTransform.Horizontal:
                {
                    int[][] regions = new int[size][];
                    for (int r = 0; r < size; r++)
                    {
                        regions[r] = new int[size];
                        for (int c = 0; c < size; c++)
                        {
                            regions[r][c] = level.regions[r][size - 1 - c];
                        }
                    }

                    var solution = new int[size];
                    for (int r = 0; r < size; r++)
                    {
                        solution[r] = size - 1 - level.solution[r];
                    }

                    return new GameLevel { id = id, regions = RemapColors(regions), solution = solution };
                }
                case BoardTransform.Vertical:
                {
                    int[][] regions = new int[size][];
                    for (int r = 0; r < size; r++)
                    {
                        regions[r] = new int[size];
                        for (int c = 0; c < size; c++)
                        {
                            regions[r][c] = level.regions[size - 1 - r][c];
                        }
                    }

                    var solution = new int[size];
                    for (int r = 0; r < size; r++)
                    {
                        solution[r] = level.solution[size - 1 - r];
                    }

                    return new GameLevel { id = id, regions = RemapColors(regions), solution = solution };
                }
                case BoardTransform.Rotate:
                {
                    int[][] regions = new int[size][];
                    for (int r = 0; r < size; r++)
                    {
                        regions[r] = new int[size];
                        for (int c = 0; c < size; c++)
                        {
                            regions[r][c] = level.regions[size - 1 - r][size - 1 - c];
                        }
                    }

                    var solution = new int[size];
                    for (int r = 0; r < size; r++)
                    {
                        solution[r] = size - 1 - level.solution[size - 1 - r];
                    }

                    return new GameLevel { id = id, regions = RemapColors(regions), solution = solution };
                }
                default:
                {
                    return new GameLevel
                    {
                        id = id,
                        regions = RemapColors(level.regions),
                        solution = (int[])level.solution.Clone(),
                    };
                }
            }
        }

        private static int GetBaseLevelIndex(int index)
        {
            if (index < 8) return index % 3;
            if (index < 28) return 2 + (index % 2);
            return 4 + (index % 2);
        }

        /// <summary>
        /// 80 个确定性关卡，由已验证单解的棋盘经保对称变换生成。
        /// 后续关卡尺寸逐步增大。
        /// </summary>
        public static readonly GameLevel[] GameLevels = BuildGameLevels();

        private static GameLevel[] BuildGameLevels()
        {
            var levels = new GameLevel[80];
            for (int index = 0; index < 80; index++)
            {
                GameLevel baseLevel = BaseLevels[GetBaseLevelIndex(index)];
                BoardTransform transform = Transforms[(index / 2) % Transforms.Length];
                levels[index] = TransformLevel(baseLevel, index + 1, transform);
            }

            return levels;
        }

        /// <summary>
        /// FNV-1a 使相邻日期不会映射到相邻关卡，让每日挑战更有变化，
        /// 而不是按顺序推进关卡。忠实移植 Web 实现，使用 32 位无符号运算。
        /// </summary>
        public static int GetDailyLevelIndex(string date)
        {
            const uint offsetBasis = 2166136261u;
            const uint prime = 16777619u;

            uint hash = offsetBasis;
            string input = DailyNamespace + date;
            for (int i = 0; i < input.Length; i++)
            {
                hash ^= (uint)input[i];
                hash *= prime;
            }

            return (int)(hash % (uint)GameLevels.Length);
        }

        public static readonly string[] RegionColors =
        {
            "#79c96b", "#f3c451", "#ec7fa5", "#74a8dc", "#a68fd4",
            "#d98661", "#55c0c4", "#d08ac1", "#b6d85e",
        };
    }
}
