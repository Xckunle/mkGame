using System;
using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>
    /// UI Toolkit 构建的入口。挂到任意带 UIDocument 的 GameObject 上
    /// （缺失时自动创建）。从 Resources 加载 SudokuRoot.uxml，
    /// 装配所有界面控制器并显示首页菜单。
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SudokuApp : MonoBehaviour
    {
        [SerializeField] private PanelSettings panelSettingsOverride;

        private UIDocument _uiDocument;
        private VisualElement _root;
        private SaveService _save;
        private Preferences _settings;
        private AudioManager _audio;

        private HomeController _home;
        private LevelSelectController _levelSelect;
        private GameplayController _gameplay;
        private RankingController _ranking;
        private SettingsController _settingsScreen;
        private HowToPlayController _howToPlay;

        private string _currentScreen;

        public GameCopyText Copy => GameCopy.Get(_settings.Current.language);
        public GameLanguage Language => _settings.Current.language;
        public SaveService Save => _save;
        public AudioManager Audio => _audio;
        public Preferences Settings => _settings;
        public bool ReducedMotion => _settings.Current.reducedMotion;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
            if (_uiDocument.panelSettings == null)
            {
                _uiDocument.panelSettings =
                    panelSettingsOverride != null
                        ? panelSettingsOverride
                        : Resources.GetBuiltinResource<PanelSettings>("DefaultRuntimePanelSettings.panelSettings");
            }

            _save = new SaveService();
            _settings = new Preferences(_save);
            _audio = new AudioManager(_settings);
        }

        private void Start()
        {
            _audio.PlayMusic();

            VisualTreeAsset asset = Resources.Load<VisualTreeAsset>("UI/UXML/SudokuRoot");
            if (asset == null)
            {
                LogManager.Error("SudokuRoot.uxml not found under Resources/UI.");
                return;
            }

            _root = asset.Instantiate();
            _root.style.flexGrow = 1;
            _uiDocument.rootVisualElement.Add(_root);

            LoadStyleSheets();
            ApplyRuntimeResources();
            ApplyReducedMotion();

            _home = new HomeController(this);
            _levelSelect = new LevelSelectController(this);
            _gameplay = new GameplayController(this);
            _ranking = new RankingController(this);
            _settingsScreen = new SettingsController(this);
            _howToPlay = new HowToPlayController(this);

            ShowScreen(Screens.Home);
            _home.Refresh();
            LogManager.Info($"UI initialized, controllers={string.Join(",", new[] { "home", "levels", "gameplay", "ranking", "settings", "howto" })}");
        }

        private void OnDestroy()
        {
            if (_gameplay != null)
            {
                _gameplay.Dispose();
            }
        }

        private void Update()
        {
            _gameplay?.Tick(Time.deltaTime);
        }

        // -- 界面导航 ------------------------------------------------

        public static class Screens
        {
            public const string Home = "screen-home";
            public const string Levels = "screen-levels";
            public const string Gameplay = "screen-gameplay";
            public const string Ranking = "screen-ranking";
            public const string Settings = "screen-settings";
            public const string HowTo = "screen-howto";
        }

        public void ShowScreen(string screenName)
        {
            if (screenName == _currentScreen)
            {
                return;
            }

            string previous = _currentScreen;
            _currentScreen = screenName;
            UIAnim.TransitionTo(this, previous, screenName);
            LogManager.Info($"ShowScreen -> {screenName}");
        }

        public VisualElement GetScreen(string screenName)
        {
            return _root.Q<VisualElement>(screenName);
        }

        public T Query<T>(string name) where T : VisualElement
        {
            return _root.Q<T>(name);
        }

        // -- 语言 / 偏好设置 ------------------------------------------

        public void SetLanguage(GameLanguage language)
        {
            _settings.SetLanguage(language);
            RefreshAllCopy();
            ApplyReducedMotion();
            LogManager.Info($"SetLanguage -> {language}");
        }

        public void SetMusic(bool value)
        {
            _settings.SetMusic(value);
            _audio.SetMusicEnabled(value);
            LogManager.Info($"SetMusic -> {value}");
        }

        public void SetReducedMotion(bool value)
        {
            _settings.SetReducedMotion(value);
            ApplyReducedMotion();
            LogManager.Info($"SetReducedMotion -> {value}");
        }

        // -- 样式表 / 字体 / 图片加载（打包后 project:// 引用失效，改为 Resources 加载） --

        private static readonly string[] StyleSheetPaths =
        {
            "UI/USS/SudokuTheme",
            "UI/USS/SudokuPanels",
            "UI/USS/SudokuGameplay",
            "UI/USS/SudokuMotion",
        };

        public static Font AppFont { get; private set; }
        public static Texture2D IconCat { get; private set; }
        public static Texture2D IconFish { get; private set; }
        public static Texture2D MenuCatHappy { get; private set; }
        public static Texture2D MenuCatWink { get; private set; }

        private void LoadStyleSheets()
        {
            foreach (string path in StyleSheetPaths)
            {
                StyleSheet sheet = Resources.Load<StyleSheet>(path);
                if (sheet == null)
                {
                    LogManager.Error($"StyleSheet not found: {path}");
                    continue;
                }
                _root.styleSheets.Add(sheet);
            }
        }

        private void ApplyRuntimeResources()
        {
            AppFont = LoadResource<Font>("Fonts/mengyati");
            IconCat = LoadResource<Texture2D>("Icons/Icon-Cat");
            IconFish = LoadResource<Texture2D>("Icons/Icon-Fish");
            MenuCatHappy = LoadResource<Texture2D>("Art/mimodoku-cat-happy");
            MenuCatWink = LoadResource<Texture2D>("Art/mimodoku-cat-wink");

            if (AppFont != null)
                _root.style.unityFont = AppFont;

            SetBackgroundImage("menu-cat", MenuCatHappy);
            SetBackgroundImage("cat-progress", IconCat);
            for (int i = 0; i < 3; i++)
                SetBackgroundImage($"fish-{i}", IconFish);
        }

        private T LoadResource<T>(string path) where T : UnityEngine.Object
        {
            T asset = Resources.Load<T>(path);
            if (asset == null)
                LogManager.Error($"Resource not found: {path}");
            return asset;
        }

        private void SetBackgroundImage(string elementName, Texture2D texture)
        {
            VisualElement element = _root.Q(elementName);
            if (element == null || texture == null)
                return;
            element.style.backgroundImage = new StyleBackground(texture);
        }

        public void ApplyReducedMotion()
        {
            if (_root == null)
            {
                return;
            }

            if (ReducedMotion)
            {
                _root.AddToClassList("reduce-motion");
            }
            else
            {
                _root.RemoveFromClassList("reduce-motion");
            }
        }

        public void RefreshAllCopy()
        {
            _home?.Refresh();
            _levelSelect?.Refresh();
            _gameplay?.RefreshCopy();
            _ranking?.Refresh();
            _settingsScreen?.Refresh();
            _howToPlay?.Refresh();
        }

        public void OpenLevel(int index, GameMode mode, string date = null)
        {
            LogManager.Info($"OpenLevel index={index}, mode={mode}, date={date ?? "null"}");
            _gameplay.StartLevel(index, mode, date);
            ShowScreen(Screens.Gameplay);
        }

        public void OpenDaily()
        {
            LogManager.Info("OpenDaily");
            _gameplay.StartDaily();
            ShowScreen(Screens.Gameplay);
        }

        public void OpenHowTo()
        {
            _howToPlay.Refresh();
            ShowScreen(Screens.HowTo);
            LogManager.Info("OpenHowTo");
        }
    }
}
