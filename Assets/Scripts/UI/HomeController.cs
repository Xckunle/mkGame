using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>首页菜单：标题、副标题、主要操作与菜单按钮。</summary>
    public sealed class HomeController
    {
        private readonly SudokuApp _app;
        private readonly VisualElement _screen;
        private readonly Label _subtitle;

        public HomeController(SudokuApp app)
        {
            _app = app;
            _screen = app.GetScreen(SudokuApp.Screens.Home);
            _subtitle = app.Query<Label>("menu-subtitle");

            _screen.Q<Button>("btn-play").clicked += OnPlay;
            _screen.Q<Button>("btn-daily").clicked += OnDaily;
            _screen.Q<Button>("btn-ranking").clicked += OnRanking;
            _screen.Q<Button>("btn-howto").clicked += OnHowTo;
            _screen.Q<Button>("btn-settings").clicked += OnSettings;

            UIAnim.CatIdle(_app, app.Query<VisualElement>("menu-cat"));
        }

        public void Refresh()
        {
            GameCopyText copy = _app.Copy;
            _screen.Q<Label>("menu-title").text = copy.homeTitle;
            _subtitle.text = copy.homeSubtitle;
            _screen.Q<Button>("btn-play").text = copy.levels;
            _screen.Q<Button>("btn-daily").text = copy.dailyPuzzle;
            _screen.Q<Button>("btn-ranking").text = copy.leaderboard;
            _screen.Q<Button>("btn-howto").text = copy.howToPlay;
            _screen.Q<Button>("btn-settings").text = copy.settings;
        }

        private void OnPlay()
        {
            LogManager.Info("Home.ClickedPlay");
            _app.Save.SetActiveLevel(_app.Save.ReadProgress().activeLevelIndex);
            _app.ShowScreen(SudokuApp.Screens.Levels);
            _app.RefreshAllCopy();
        }

        private void OnDaily()
        {
            LogManager.Info("Home.ClickedDaily");
            _app.OpenDaily();
        }

        private void OnRanking()
        {
            LogManager.Info("Home.ClickedRanking");
            _app.ShowScreen(SudokuApp.Screens.Ranking);
            _app.RefreshAllCopy();
        }

        private void OnHowTo()
        {
            LogManager.Info("Home.ClickedHowTo");
            _app.OpenHowTo();
        }

        private void OnSettings()
        {
            LogManager.Info("Home.ClickedSettings");
            _app.ShowScreen(SudokuApp.Screens.Settings);
            _app.RefreshAllCopy();
        }
    }
}
