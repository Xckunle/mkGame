using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>
    /// 玩法说明界面：可滚动的引导卡片列表。每张卡片包含标题与正文，
    /// 与 Web 版的教程小节保持一致。
    /// </summary>
    public sealed class HowToPlayController
    {
        private readonly SudokuApp _app;
        private readonly VisualElement _list;

        public HowToPlayController(SudokuApp app)
        {
            _app = app;
            _list = app.Query<VisualElement>("howto-list");

            app.Query<Button>("btn-back-howto").clicked += () =>
            {
                LogManager.Info("HowTo.ClickedBack");
                _app.ShowScreen(SudokuApp.Screens.Home);
                _app.RefreshAllCopy();
            };
        }

        public void Refresh()
        {
            GameCopyText copy = _app.Copy;

            _list.Clear();
            AddCard(copy.guideColorTitle, copy.guideColorBody);
            AddCard(copy.guideColumnTitle, copy.guideColumnBody);
            AddCard(copy.guideTouchTitle, copy.guideTouchBody);
            AddCard(copy.guideActionTitle, copy.guideActionBody);
            AddCard(copy.guideLivesTitle, copy.guideLivesBody);
        }

        private void AddCard(string title, string body)
        {
            var card = new VisualElement();
            card.AddToClassList("guide-card");

            var titleLabel = new Label(title);
            titleLabel.AddToClassList("guide-card-title");
            card.Add(titleLabel);

            var bodyLabel = new Label(body);
            bodyLabel.AddToClassList("guide-card-body");
            bodyLabel.style.whiteSpace = WhiteSpace.Normal;
            card.Add(bodyLabel);

            _list.Add(card);
        }
    }
}
