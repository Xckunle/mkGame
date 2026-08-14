using System;
using System.Collections.Generic;
using MKG.Sudoku.Core;
using UnityEngine;

namespace MKG.Sudoku.Services
{
    /// <summary>
    /// Unity 持久化适配器。对应 Web 版中 localStorage/sessionStorage 的分工：
    /// 每个值都存放在 PlayerPrefs 稳定、带版本号的键下，读取时由
    /// <see cref="SaveGuard"/> 做防御性校验。
    /// </summary>
    public sealed class SaveService
    {
        // -- 游戏进度 -----------------------------------------------

        public GameProgress ReadProgress()
        {
            string json = PlayerPrefs.GetString(StorageKeys.GameProgress, "");
            if (string.IsNullOrEmpty(json))
            {
                return GameProgress.Default;
            }

            try
            {
                GameProgress progress = JsonUtility.FromJson<GameProgress>(json);
                GameRepository.SanitizeProgress(ref progress, LevelLibrary.GameLevels.Length);
                return progress;
            }
            catch (Exception)
            {
                return GameProgress.Default;
            }
        }

        public void WriteProgress(GameProgress progress)
        {
            GameRepository.SanitizeProgress(ref progress, LevelLibrary.GameLevels.Length);
            PlayerPrefs.SetString(StorageKeys.GameProgress, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        public void UnlockNext(int completedIndex)
        {
            GameProgress progress = ReadProgress();
            int next = Math.Min(completedIndex + 1, LevelLibrary.GameLevels.Length - 1);
            if (next > progress.unlockedLevelIndex)
            {
                progress.unlockedLevelIndex = next;
                WriteProgress(progress);
            }
        }

        public void SetActiveLevel(int index)
        {
            GameProgress progress = ReadProgress();
            progress.activeLevelIndex = Math.Clamp(index, 0, LevelLibrary.GameLevels.Length - 1);
            WriteProgress(progress);
        }

        // -- 成绩 -----------------------------------------------------

        public List<GameScore> ReadScores()
        {
            string json = PlayerPrefs.GetString(StorageKeys.GameScores, "");
            if (string.IsNullOrEmpty(json))
            {
                return new List<GameScore>();
            }

            try
            {
                var wrapper = JsonUtility.FromJson<ScoreList>(json);
                return GameRepository.NormalizeLevelScores(wrapper != null ? wrapper.scores : new List<GameScore>());
            }
            catch (Exception)
            {
                return new List<GameScore>();
            }
        }

        public void AddScore(GameScore score)
        {
            List<GameScore> scores = ReadScores();
            scores.Add(score);
            scores = GameRepository.NormalizeLevelScores(scores);

            var wrapper = new ScoreList { scores = scores };
            PlayerPrefs.SetString(StorageKeys.GameScores, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }

        // -- 教学是否已看 --------------------------------------------

        public bool ReadTutorialSeen()
        {
            return PlayerPrefs.GetInt(StorageKeys.GameTutorialSeen, 0) == 1;
        }

        public void WriteTutorialSeen(bool seen)
        {
            PlayerPrefs.SetInt(StorageKeys.GameTutorialSeen, seen ? 1 : 0);
            PlayerPrefs.Save();
        }

        // -- 当前对局会话 -------------------------------------------

        public bool TryReadSession(out ActiveGameSession session)
        {
            string json = PlayerPrefs.GetString(StorageKeys.ActiveGameSession, "");
            if (string.IsNullOrEmpty(json))
            {
                session = default;
                return false;
            }

            try
            {
                session = JsonUtility.FromJson<ActiveGameSession>(json);
                if (session.version != ActiveGameSession.Version.ToString() ||
                    session.cells == null ||
                    session.cells.Length != session.size * session.size)
                {
                    session = default;
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                session = default;
                return false;
            }
        }

        public void WriteSession(ActiveGameSession session)
        {
            PlayerPrefs.SetString(StorageKeys.ActiveGameSession, JsonUtility.ToJson(session));
            PlayerPrefs.Save();
        }

        public void ClearSession()
        {
            PlayerPrefs.DeleteKey(StorageKeys.ActiveGameSession);
            PlayerPrefs.Save();
        }

        // -- 偏好设置 -----------------------------------------------

        public GamePreferences ReadPreferences()
        {
            string json = PlayerPrefs.GetString(StorageKeys.GamePreferences, "");
            if (string.IsNullOrEmpty(json))
            {
                return GamePreferences.Default;
            }

            try
            {
                return JsonUtility.FromJson<GamePreferences>(json).Sanitized();
            }
            catch (Exception)
            {
                return GamePreferences.Default;
            }
        }

        public void WritePreferences(GamePreferences preferences)
        {
            PlayerPrefs.SetString(StorageKeys.GamePreferences, JsonUtility.ToJson(preferences.Sanitized()));
            PlayerPrefs.Save();
        }

        public void ResetAllProgress()
        {
            PlayerPrefs.DeleteKey(StorageKeys.GameProgress);
            PlayerPrefs.DeleteKey(StorageKeys.GameScores);
            PlayerPrefs.DeleteKey(StorageKeys.GameTutorialSeen);
            PlayerPrefs.DeleteKey(StorageKeys.ActiveGameSession);
            PlayerPrefs.Save();
        }

        /// <summary>供成绩数组使用的 JsonUtility 兼容包装。</summary>
        [Serializable]
        private sealed class ScoreList
        {
            public List<GameScore> scores = new List<GameScore>();
        }
    }
}
