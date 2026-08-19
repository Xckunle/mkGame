using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>
    /// 关卡选择界面：由关卡卡片组成的换行网格。卡片根据持久化的
    /// 进度反映已完成 / 当前 / 未解锁三种状态。
    /// </summary>
    public sealed class LevelSelectController
    {
        private readonly SudokuApp _app;
        private readonly VisualElement _grid;
        private readonly Label _summary;
        private readonly Label _title;

        public LevelSelectController(SudokuApp app)
        {
            _app = app;
            _grid = app.Query<VisualElement>("level-grid");
            _summary = app.Query<Label>("levels-summary");
            _title = app.Query<Label>("levels-title");

            app.Query<Button>("btn-back-levels").clicked += () =>
            {
                LogManager.Info("LevelSelect.ClickedBack");
                _app.ShowScreen(SudokuApp.Screens.Home);
                _app.RefreshAllCopy();
            };
        }

        public void Refresh()
        {
            GameCopyText copy = _app.Copy;
            GameProgress progress = _app.Save.ReadProgress();
            int total = LevelLibrary.GameLevels.Length;

            _summary.text = $"{progress.unlockedLevelIndex + 1} / {total}";
            _title.text = copy.levels;
            _grid.Clear();
            for (int index = 0; index < total; index++)
            {
                int levelIndex = index;
                bool locked = index > progress.unlockedLevelIndex;
                bool completed = index < progress.unlockedLevelIndex;
                bool current = index == progress.unlockedLevelIndex;

                Button card = new Button();
                card.AddToClassList("level-tile");
                if (completed)
                {
                    card.AddToClassList("done");
                }

                if (current)
                {
                    card.AddToClassList("current");
                }

                if (locked)
                {
                    card.AddToClassList("locked");
                }

                card.tooltip = $"{copy.level} {LevelLibrary.GameLevels[levelIndex].id}";

                // state 先添加，作为卡片顶行；无状态文案时不占位（避免空 Label 挤压布局）
                string stateText = completed ? copy.completedLabel : current ? copy.currentLevel : "";
                if (!string.IsNullOrEmpty(stateText))
                {
                    var state = new Label(stateText);
                    state.AddToClassList("level-tile-state");
                    card.Add(state);
                }

                var number = new Label(LevelLibrary.GameLevels[levelIndex].id.ToString());
                number.AddToClassList("level-tile-number");
                card.Add(number);

                var size = new Label($"{LevelLibrary.GameLevels[levelIndex].solution.Length} \u00d7 {LevelLibrary.GameLevels[levelIndex].solution.Length}");
                size.AddToClassList("level-tile-size");
                card.Add(size);

                card.SetEnabled(!locked);
                card.clicked += () => OnLevelClicked(levelIndex);

                _grid.Add(card);
            }
        }

        private void OnLevelClicked(int index)
        {
            GameProgress progress = _app.Save.ReadProgress();
            if (index > progress.unlockedLevelIndex)
            {
                return;
            }

            _app.Save.SetActiveLevel(index);
            LogManager.Info($"LevelSelect.ClickedLevel index={index}");
            _app.OpenLevel(index, GameMode.Levels);
        }
    }
}
