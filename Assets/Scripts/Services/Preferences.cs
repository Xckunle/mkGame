using System;
using MKG.Sudoku.Core;

namespace MKG.Sudoku.Services
{
    /// <summary>
    /// 可序列化的偏好快照，与 Web 版的 GamePreferences 类型对应。
    /// 字段名与默认值与 game-preferences.tsx 完全一致。
    /// </summary>
    [Serializable]
    public struct GamePreferences
    {
        public bool autoMark;
        public bool haptics;
        public GameLanguage language;
        public bool music;
        public bool reducedMotion;
        public bool sound;

        public static GamePreferences Default => new GamePreferences
        {
            autoMark = true,
            haptics = true,
            language = ApplicationLanguage(),
            music = true,
            reducedMotion = false,
            sound = true,
        };

        private static GameLanguage ApplicationLanguage()
        {
            try
            {
                string tag = UnityEngine.Application.systemLanguage.ToString().ToLowerInvariant();
                return tag.StartsWith("chinese", StringComparison.Ordinal) ? GameLanguage.Zh : GameLanguage.En;
            }
            catch (Exception)
            {
                return GameLanguage.En;
            }
        }

        public GamePreferences Sanitized()
        {
            GamePreferences result = this;
            result.language = (language == GameLanguage.En || language == GameLanguage.Zh)
                ? language
                : GameLanguage.En;
            return result;
        }
    }

    /// <summary>偏好设置的内存持有者，通过 SaveService 持久化。</summary>
    public sealed class Preferences
    {
        private readonly SaveService _save;

        public GamePreferences Current { get; private set; }

        public event Action LanguageChanged;

        public Preferences(SaveService save)
        {
            _save = save;
            Current = _save.ReadPreferences();
        }

        public void SetLanguage(GameLanguage language)
        {
            if (Current.language == language)
            {
                return;
            }

            GamePreferences updated = Current;
            updated.language = language;
            Current = updated;
            Persist();
            LanguageChanged?.Invoke();
        }

        public void SetAutoMark(bool value)
        {
            if (Current.autoMark == value)
            {
                return;
            }

            GamePreferences updated = Current;
            updated.autoMark = value;
            Current = updated;
            Persist();
        }

        public void SetHaptics(bool value)
        {
            if (Current.haptics == value)
            {
                return;
            }

            GamePreferences updated = Current;
            updated.haptics = value;
            Current = updated;
            Persist();
        }

        public void SetMusic(bool value)
        {
            if (Current.music == value)
            {
                return;
            }

            GamePreferences updated = Current;
            updated.music = value;
            Current = updated;
            Persist();
        }

        public void SetSound(bool value)
        {
            if (Current.sound == value)
            {
                return;
            }

            GamePreferences updated = Current;
            updated.sound = value;
            Current = updated;
            Persist();
        }

        public void SetReducedMotion(bool value)
        {
            if (Current.reducedMotion == value)
            {
                return;
            }

            GamePreferences updated = Current;
            updated.reducedMotion = value;
            Current = updated;
            Persist();
        }

        private void Persist()
        {
            _save.WritePreferences(Current);
        }
    }
}
