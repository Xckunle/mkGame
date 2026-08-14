using System;
using System.Collections.Generic;
using System.Globalization;

namespace MKG.Sudoku.Core
{
    public enum GameMode
    {
        Levels,
        Daily,
    }

    /// <summary>稳定的存储键名，与 Web 版（v1 结构）保持一致。</summary>
    public static class StorageKeys
    {
        public const string ActiveGameSession = "game-active-session-v1";
        public const string GameProgress = "game-progress-v1";
        public const string GameScores = "game-scores-v1";
        public const string GameTutorialSeen = "game-tutorial-seen-v1";
        public const string GamePreferences = "game-preferences-v1";
    }

    /// <summary>一条上榜的完成记录，按用时升序排列。</summary>
    [Serializable]
    public struct GameScore
    {
        public string date;
        public int level;
        public GameMode mode;
        public int seconds;

        public GameScore(string date, int level, GameMode mode, int seconds)
        {
            this.date = date;
            this.level = level;
            this.mode = mode;
            this.seconds = seconds;
        }
    }

    /// <summary>关卡列表中的进度。</summary>
    [Serializable]
    public struct GameProgress
    {
        public int activeLevelIndex;
        public int unlockedLevelIndex;

        public GameProgress(int activeLevelIndex, int unlockedLevelIndex)
        {
            this.activeLevelIndex = activeLevelIndex;
            this.unlockedLevelIndex = unlockedLevelIndex;
        }

        public static GameProgress Default => new GameProgress(0, 0);
    }

    /// <summary>
    /// 可序列化的撤销条目。格子以行优先存为扁平数组
    /// （Unity JsonUtility 不支持多维数组）。
    /// </summary>
    [Serializable]
    public struct SessionSnapshot
    {
        public int size;
        public CellState[] cells;
        public int hearts;

        public SessionSnapshot(int size, CellState[] cells, int hearts)
        {
            this.size = size;
            this.cells = cells;
            this.hearts = hearts;
        }
    }

    /// <summary>带版本号、可恢复的进行中游戏。</summary>
    [Serializable]
    public struct ActiveGameSession
    {
        public const int Version = 1;

        public string version;
        public GameMode mode;
        public int levelId;
        public string date;
        public int size;
        public CellState[] cells; // size * size，行优先
        public int hearts;
        public int hintsRemaining;
        public int elapsedSeconds;
        public SessionSnapshot[] history;

        public ActiveGameSession(
            GameMode mode,
            int levelId,
            string date,
            int size,
            CellState[] cells,
            int hearts,
            int hintsRemaining,
            int elapsedSeconds,
            SessionSnapshot[] history)
        {
            version = Version.ToString(CultureInfo.InvariantCulture);
            this.mode = mode;
            this.levelId = levelId;
            this.date = date;
            this.size = size;
            this.cells = cells;
            this.hearts = hearts;
            this.hintsRemaining = hintsRemaining;
            this.elapsedSeconds = elapsedSeconds;
            this.history = history;
        }
    }

    /// <summary>
    /// 对持久化数据的防御性校验。任何未通过校验的数据都会被丢弃并
    /// 替换为默认值，确保损坏的存档不会阻碍游玩。
    /// </summary>
    public static class SaveGuard
    {
        public static bool IsIntegerBetween(int value, int minimum, int maximum)
        {
            return value >= minimum && value <= maximum;
        }

        public static bool IsCellStateValue(int value)
        {
            return value >= 0 && value <= 3;
        }

        public static bool IsCellState(CellState value)
        {
            return value >= CellState.Empty && value <= CellState.AutoMarked;
        }

        public static bool IsBoard(CellState[] cells, int size)
        {
            if (cells == null || cells.Length != size * size)
            {
                return false;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                if (!IsCellState(cells[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsSnapshot(SessionSnapshot snapshot, int size)
        {
            return IsBoard(snapshot.cells, size) && IsIntegerBetween(snapshot.hearts, 0, 3);
        }

        public static bool IsGameScore(GameScore score)
        {
            bool dateValid = score.date != null &&
                System.Text.RegularExpressions.Regex.IsMatch(score.date, "^\\d{4}-\\d{2}-\\d{2}$");
            return dateValid &&
                IsIntegerBetween(score.level, 1, int.MaxValue) &&
                (score.mode == GameMode.Daily || score.mode == GameMode.Levels) &&
                IsIntegerBetween(score.seconds, 0, int.MaxValue);
        }
    }

    /// <summary>供计分、每日谜题和 UI 共用的日期 / 时间辅助。</summary>
    public static class GameTime
    {
        /// <summary>本地日期，格式 yyyy-MM-dd，与 Web 版的键生成器一致。</summary>
        public static string GetLocalDateKey(DateTime date)
        {
            return date.Year.ToString("D4") + "-" +
                date.Month.ToString("D2") + "-" +
                date.Day.ToString("D2");
        }

        public static string GetTodayKey()
        {
            return GetLocalDateKey(DateTime.Now);
        }

        public static string FormatGameTime(int seconds)
        {
            int minutes = seconds / 60;
            int remainder = seconds % 60;
            return minutes + ":" + remainder.ToString("D2");
        }
    }

    /// <summary>
    /// 内存数据存储，外加供存储适配器使用的 JSON 序列化 / 反序列化。
    /// 适配器（Unity 侧的 SaveService）负责持久化，对应 Web 版中
    /// localStorage / sessionStorage 的分工。
    /// </summary>
    public static class GameRepository
    {
        public static GameProgress ReadProgress(int levelCount)
        {
            return new GameProgress(0, 0);
        }

        /// <summary>过滤、按升序排序、截取前 20 名（仅关卡模式）。</summary>
        public static List<GameScore> NormalizeLevelScores(List<GameScore> scores)
        {
            var result = new List<GameScore>(scores.Count);
            foreach (GameScore score in scores)
            {
                if (SaveGuard.IsGameScore(score) && score.mode == GameMode.Levels)
                {
                    result.Add(score);
                }
            }

            result.Sort((a, b) => a.seconds.CompareTo(b.seconds));
            if (result.Count > 20)
            {
                result.RemoveRange(20, result.Count - 20);
            }

            return result;
        }

        public static bool HasSeenTutorial(bool stored)
        {
            return stored;
        }

        public static void SanitizeProgress(ref GameProgress progress, int levelCount)
        {
            int maximumIndex = Math.Max(0, levelCount - 1);
            progress.unlockedLevelIndex = Math.Clamp(progress.unlockedLevelIndex, 0, maximumIndex);
            progress.activeLevelIndex = Math.Clamp(
                Math.Min(progress.activeLevelIndex, progress.unlockedLevelIndex),
                0,
                maximumIndex);
        }
    }
}
