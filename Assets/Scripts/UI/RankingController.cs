using System.Collections.Generic;
using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>本地排行榜：本设备上的最快用时，优者在前。</summary>
    public sealed class RankingController
    {
        private readonly SudokuApp _app;
        private readonly VisualElement _list;
        private readonly Label _summary;

        public RankingController(SudokuApp app)
        {
            _app = app;
            _list = app.Query<VisualElement>("ranking-list");
            _summary = app.Query<Label>("ranking-summary");

            app.Query<Button>("btn-back-ranking").clicked += () =>
            {
                LogManager.Info("Ranking.ClickedBack");
                _app.ShowScreen(SudokuApp.Screens.Home);
                _app.RefreshAllCopy();
            };
        }

        public void Refresh()
        {
            GameCopyText copy = _app.Copy;
            List<GameScore> scores = _app.Save.ReadScores();

            _summary.text = $"{copy.localRanking}";

            _list.Clear();
            if (scores.Count == 0)
            {
                var empty = new VisualElement();
                empty.AddToClassList("standalone-empty");
                var cat = new Label("\U0001F431");
                cat.AddToClassList("empty-cat");
                empty.Add(cat);
                var noScores = new Label(copy.noScores);
                noScores.AddToClassList("no-scores-label");
                empty.Add(noScores);
                _list.Add(empty);
                return;
            }

            for (int i = 0; i < scores.Count; i++)
            {
                GameScore score = scores[i];
                var row = new VisualElement();
                row.AddToClassList("ranking-row");

                var rank = new Label($"#{i + 1}");
                rank.AddToClassList("ranking-rank");
                row.Add(rank);

                var date = new Label(score.date);
                date.AddToClassList("ranking-date");
                row.Add(date);

                var time = new Label(GameTime.FormatGameTime(score.seconds));
                time.AddToClassList("ranking-time");
                row.Add(time);

                _list.Add(row);
            }
        }
    }
}
