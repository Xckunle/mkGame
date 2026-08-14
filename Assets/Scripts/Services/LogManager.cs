using UnityEngine;

namespace MKG.Sudoku.Services
{
    /// <summary>日志级别（数值越大越严重）。</summary>
    public enum LogLevel
    {
        Debug = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
        Fatal = 4,
    }

    /// <summary>
    /// 统一日志入口：封装 Debug 输出，带级别过滤与统一的 [Sudoku] 前缀。
    /// 开发阶段默认 Debug 全量输出；发布前可将 MinLevel 调高以屏蔽高频交互日志。
    /// </summary>
    public static class LogManager
    {
        private const string Prefix = "[Sudoku] ";

        /// <summary>低于该级别的日志将被丢弃。</summary>
        public static LogLevel MinLevel { get; set; } = LogLevel.Debug;

        public static void Debug(string message) => Write(LogLevel.Debug, message);

        public static void Info(string message) => Write(LogLevel.Info, message);

        public static void Warning(string message) => Write(LogLevel.Warning, message);

        public static void Error(string message) => Write(LogLevel.Error, message);

        public static void Fatal(string message) => Write(LogLevel.Fatal, message);

        private static void Write(LogLevel level, string message)
        {
            if (level < MinLevel)
            {
                return;
            }

            string formatted = $"{Prefix}{level.ToString().ToUpperInvariant()} {message}";
            switch (level)
            {
                case LogLevel.Warning:
                    UnityEngine.Debug.LogWarning(formatted);
                    break;
                case LogLevel.Error:
                case LogLevel.Fatal:
                    UnityEngine.Debug.LogError(formatted);
                    break;
                default:
                    UnityEngine.Debug.Log(formatted);
                    break;
            }
        }
    }
}
