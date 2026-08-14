using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>设置界面：语言、音乐 / 音效、视觉反馈、动画、自动标记、重置。</summary>
    public sealed class SettingsController
    {
        private readonly SudokuApp _app;
        private readonly VisualElement _screen;
        private readonly Button _langEn;
        private readonly Button _langZh;
        private readonly Toggle _toggleMusic;
        private readonly Toggle _toggleSound;
        private readonly Toggle _toggleHaptics;
        private readonly Toggle _toggleReduced;
        private readonly Toggle _toggleAutoMark;
        private readonly Button _btnResetProgress;
        private bool _initialized;

        public SettingsController(SudokuApp app)
        {
            _app = app;
            _screen = app.GetScreen(SudokuApp.Screens.Settings);

            _langEn = _screen.Q<Button>("lang-en");
            _langZh = _screen.Q<Button>("lang-zh");
            _toggleMusic = _screen.Q<Toggle>("toggle-music");
            _toggleSound = _screen.Q<Toggle>("toggle-sound");
            _toggleHaptics = _screen.Q<Toggle>("toggle-haptics");
            _toggleReduced = _screen.Q<Toggle>("toggle-reduced");
            _toggleAutoMark = _screen.Q<Toggle>("toggle-automark");
            _btnResetProgress = _screen.Q<Button>("btn-reset-progress");

            _screen.Q<Button>("btn-back-settings").clicked += () =>
            {
                LogManager.Info("Settings.ClickedBack");
                _app.ShowScreen(SudokuApp.Screens.Home);
                _app.RefreshAllCopy();
            };

            _langEn.clicked += () => _app.SetLanguage(GameLanguage.En);
            _langZh.clicked += () => _app.SetLanguage(GameLanguage.Zh);

            _toggleMusic.RegisterValueChangedCallback(evt => _app.SetMusic(evt.newValue));
            _toggleSound.RegisterValueChangedCallback(evt =>
            {
                _app.Settings.SetSound(evt.newValue);
                LogManager.Info($"Settings.SetSound -> {evt.newValue}");
            });
            _toggleHaptics.RegisterValueChangedCallback(evt =>
            {
                _app.Settings.SetHaptics(evt.newValue);
                LogManager.Info($"Settings.SetHaptics -> {evt.newValue}");
            });
            _toggleReduced.RegisterValueChangedCallback(evt => _app.SetReducedMotion(evt.newValue));
            _toggleAutoMark.RegisterValueChangedCallback(evt =>
            {
                _app.Settings.SetAutoMark(evt.newValue);
                LogManager.Info($"Settings.SetAutoMark -> {evt.newValue}");
            });

            _btnResetProgress.clicked += ResetProgress;
        }

        public void Refresh()
        {
            GameCopyText copy = _app.Copy;
            GamePreferences preferences = _app.Settings.Current;

            _screen.Q<Label>("settings-title").text = copy.settings;
            _screen.Q<Label>("music-title").text = copy.music;
            _screen.Q<Label>("music-desc").text = copy.musicDescription;
            _screen.Q<Label>("sound-title").text = copy.sound;
            _screen.Q<Label>("sound-desc").text = copy.soundDescription;
            _screen.Q<Label>("haptics-title").text = copy.haptics;
            _screen.Q<Label>("haptics-desc").text = copy.hapticsDescription;
            _screen.Q<Label>("reduced-title").text = copy.reducedMotion;
            _screen.Q<Label>("reduced-desc").text = copy.reducedMotionDescription;
            _screen.Q<Label>("automark-title").text = copy.autoMark;
            _screen.Q<Label>("automark-desc").text = copy.autoMarkDescription;
            _screen.Q<Label>("reset-title").text = copy.resetConfirm;
            _screen.Q<Label>("reset-desc").text = copy.resetBody;
            _screen.Q<Label>("language").text = copy.language;
            _btnResetProgress.text = copy.reset;

            _langEn.EnableInClassList("selected", preferences.language == GameLanguage.En);
            _langZh.EnableInClassList("selected", preferences.language == GameLanguage.Zh);

            if (!_initialized)
            {
                _initialized = true;
                SetToggleSilently(_toggleMusic, preferences.music);
                SetToggleSilently(_toggleSound, preferences.sound);
                SetToggleSilently(_toggleHaptics, preferences.haptics);
                SetToggleSilently(_toggleReduced, preferences.reducedMotion);
                SetToggleSilently(_toggleAutoMark, preferences.autoMark);
            }
        }

        private static void SetToggleSilently(Toggle toggle, bool value)
        {
            toggle.SetValueWithoutNotify(value);
        }

        private void ResetProgress()
        {
            LogManager.Info("Settings.ResetProgress");
            _app.Save.ResetAllProgress();
            _app.RefreshAllCopy();
        }
    }
}
