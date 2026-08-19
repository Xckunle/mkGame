using System;
using System.Collections.Generic;
using MKG.Sudoku.Core;
using MKG.Sudoku.Services;
using UnityEngine;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>
    /// 对局界面控制器。持有 BoardGame 状态机，运行时构建谜题网格，
    /// 接线格子交互（单击标记 / 双击放置 / 猫咪模式）、计时器、
    /// 存档恢复与结算弹窗。
    /// </summary>
    public sealed class GameplayController : IDisposable
    {
        private const float DoubleClickWindow = 0.3f;
        private const float SingleClickDelay = 0.22f;
        private const string MarkGlyph = "\u2715";     // 标记图标

        private readonly SudokuApp _app;
        private readonly VisualElement _screen;
        private readonly Label _title;
        private readonly Label _catCount;
        private readonly Label _needPrompt;
        private readonly Image _fish0;
        private readonly Image _fish1;
        private readonly Image _fish2;
        private readonly Label _timer;
        private readonly Label _announcement;
        private readonly VisualElement _boardElement;
        private readonly Button _btnMark;
        private readonly Button _btnCat;
        private readonly Button _btnUndo;
        private readonly Button _btnHint;
        private readonly Button _btnReset;
        private readonly Button _ruleColor;
        private readonly Button _ruleLine;
        private readonly Button _ruleTouch;

        private readonly VisualElement _dialogOverlay;
        private readonly Label _dialogTitle;
        private readonly Label _dialogBody;
        private readonly Button _dialogCancel;
        private readonly Button _dialogConfirm;

        private BoardGame _board;
        private GameMode _mode;
        private int _levelIndex;
        private string _date;
        private bool _toolCat;
        private bool _sessionReady;
        private bool _recordedScore;
        private int _elapsedSeconds;
        private float _accumulator;
        private bool _tutorialSeen;

        private VisualElement[,] _cells;
        private VisualElement _lastPlacedCell;
        private readonly Dictionary<(int, int), float> _lastClickTime = new Dictionary<(int, int), float>();
        private readonly Dictionary<(int, int), float> _pendingSingle = new Dictionary<(int, int), float>();

        private enum DialogKind
        {
            None,
            ResetConfirm,
            ExitConfirm,
            Tutorial,
            Result,
        }

        private DialogKind _dialogKind;
        private Action _dialogConfirmAction;
        private int _tutorialStep;

        public GameplayController(SudokuApp app)
        {
            _app = app;
            _screen = app.GetScreen(SudokuApp.Screens.Gameplay);

            _title = app.Query<Label>("game-title");
            _catCount = app.Query<Label>("cat-count");
            _fish0 = app.Query<Image>("fish-0");
            _fish1 = app.Query<Image>("fish-1");
            _fish2 = app.Query<Image>("fish-2");
            _timer = app.Query<Label>("game-timer");
            _needPrompt = app.Query<Label>("game-help-link");
            _announcement = app.Query<Label>("game-announcement");
            _boardElement = app.Query<VisualElement>("puzzle-board");

            _btnMark = app.Query<Button>("btn-mark");
            _btnCat = app.Query<Button>("btn-cat");
            _btnUndo = app.Query<Button>("btn-undo");
            _btnHint = app.Query<Button>("btn-hint");
            _btnReset = app.Query<Button>("btn-reset");
            _ruleColor = app.Query<Button>("rule-color");
            _ruleLine = app.Query<Button>("rule-line");
            _ruleTouch = app.Query<Button>("rule-touch");

            _dialogOverlay = app.Query<VisualElement>("dialog-overlay");
            _dialogTitle = app.Query<Label>("dialog-title");
            _dialogBody = app.Query<Label>("dialog-body");
            _dialogCancel = app.Query<Button>("dialog-cancel");
            _dialogConfirm = app.Query<Button>("dialog-confirm");

            _btnMark.clicked += () => SetToolMode(false);
            _btnCat.clicked += () => SetToolMode(true);
            _btnUndo.clicked += Undo;
            _btnHint.clicked += ShowHint;
            _btnReset.clicked += () => ShowDialog(DialogKind.ResetConfirm);
            _ruleColor.clicked += () => SetAnnouncement(_app.Copy.guideColorBody);
            _ruleLine.clicked += () => SetAnnouncement(_app.Copy.guideColumnBody);
            _ruleTouch.clicked += () => SetAnnouncement(_app.Copy.guideTouchBody);
            app.Query<Button>("btn-back-game").clicked += RequestExit;
            app.Query<Button>("btn-help").clicked += () => ShowDialog(DialogKind.Tutorial);

            _dialogCancel.clicked += CloseDialog;
            _dialogConfirm.clicked += () => _dialogConfirmAction?.Invoke();

            _tutorialSeen = app.Save.ReadTutorialSeen();
        }

        // -- 公共 API -----------------------------------------------------

        public void StartDaily()
        {
            StartLevel(LevelLibrary.GetDailyLevelIndex(GameTime.GetTodayKey()), GameMode.Daily, GameTime.GetTodayKey());
        }

        public void StartLevel(int index, GameMode mode, string date = null)
        {
            _mode = mode;
            _levelIndex = index;
            _date = date ?? GameTime.GetTodayKey();
            _elapsedSeconds = 0;
            _accumulator = 0;
            _recordedScore = false;
            _sessionReady = false;
            _pendingSingle.Clear();
            _lastClickTime.Clear();

            GameLevel level = LevelLibrary.GameLevels[_levelIndex];

            if (_mode == GameMode.Levels)
            {
                GameProgress progress = _app.Save.ReadProgress();
                if (index > progress.unlockedLevelIndex)
                {
                    index = progress.unlockedLevelIndex;
                    _levelIndex = index;
                    level = LevelLibrary.GameLevels[_levelIndex];
                }
            }

            // 如果存在匹配的会话则恢复。
            bool restored = false;
            if (_app.Save.TryReadSession(out ActiveGameSession session) &&
                session.mode == _mode &&
                session.levelId == level.id &&
                session.date == _date &&
                session.size == level.solution.Length)
            {
                _board = new BoardGame(level);
                _board.Restore(ToGrid(session.cells, session.size), session.hearts, BoardGame.MaxHints - session.hintsRemaining, ToHistory(session.history, session.size));
                _elapsedSeconds = session.elapsedSeconds;
                restored = true;
            }

            if (!restored)
            {
                _board = new BoardGame(level);
            }

            _sessionReady = true;
            BuildBoard();
            RefreshCopy();
            RefreshStatus();
            SetToolMode(_toolCat);
            SetAnnouncement(_app.Copy.doubleTap);
            LogManager.Info($"StartLevel index={_levelIndex}, mode={_mode}, restored={restored}, levelId={level.id}");

            if (_app.Save.ReadTutorialSeen() == false && _mode == GameMode.Levels)
            {
                ShowDialog(DialogKind.Tutorial);
            }
        }

        public void Tick(float deltaTime)
        {
            if (!_sessionReady || _board == null)
            {
                return;
            }

            // 待处理的单击定时器（标记模式）。
            var expired = new List<(int, int)>();
            foreach (KeyValuePair<(int, int), float> pair in _pendingSingle)
            {
                if (Time.realtimeSinceStartup - pair.Value >= SingleClickDelay)
                {
                    expired.Add(pair.Key);
                }
            }

            foreach ((int, int) key in expired)
            {
                _pendingSingle.Remove(key);
                MarkCell(key.Item1, key.Item2);
            }

            if (_board.IsComplete || _board.IsGameOver || _dialogKind == DialogKind.ResetConfirm)
            {
                return;
            }

            _accumulator += deltaTime;
            while (_accumulator >= 1f)
            {
                _accumulator -= 1f;
                _elapsedSeconds++;
                if (_timer != null)
                {
                    _timer.text = GameTime.FormatGameTime(_elapsedSeconds);
                }

                PersistSession();
            }
        }

        public void RefreshCopy()
        {
            if (_board == null)
            {
                return;
            }

            GameCopyText copy = _app.Copy;
            _title.text = _mode == GameMode.Daily ? copy.dailyPuzzle : $"{copy.level} {_board.Level.id}";
            _btnMark.text = copy.mark;
            _btnCat.text = copy.cat;
            _btnUndo.text = copy.undo;
            _btnHint.text = copy.hint;
            _btnReset.text = copy.reset;
            _ruleColor.text = copy.guideColorTitle;
            _ruleLine.text = copy.guideColumnTitle;
            _ruleTouch.text = copy.guideTouchTitle;
            _needPrompt.text = copy.needPrompt;
            RefreshStatus();
        }

        public void Dispose()
        {
            // 无需释放：所有回调都属于 UXML 层级。
        }

        // -- 格子交互 ------------------------------------------------

        private void OnCellClicked(int row, int col)
        {
            if (_board == null || _board.IsComplete || _board.IsGameOver)
            {
                return;
            }

            if (_toolCat)
            {
                PlaceCat(row, col);
                return;
            }

            LogManager.Debug($"CellClicked row={row}, col={col}");

            // 双击检测。
            (int, int) key = (row, col);
            float now = Time.realtimeSinceStartup;
            bool isDouble = _lastClickTime.TryGetValue(key, out float previous) && now - previous <= DoubleClickWindow;
            _lastClickTime[key] = now;

            if (isDouble)
            {
                _pendingSingle.Remove(key);
                PlaceCat(row, col);
                return;
            }

            _pendingSingle[key] = now;
        }

        private void MarkCell(int row, int col)
        {
            if (_board == null || _board.IsComplete || _board.IsGameOver)
            {
                return;
            }

            _board.ToggleMark(row, col);
            RefreshCell(row, col);
            RefreshStatus();
            PersistSession();
            _app.Audio.PlayMark();
            LogManager.Debug($"ToggleMark row={row}, col={col}");
        }

        private void PlaceCat(int row, int col, bool isHint = false)
        {
            if (_board == null || _board.IsComplete || _board.IsGameOver)
            {
                return;
            }

            PlaceResult result = _board.PlaceCat(row, col, isHint);
            LogManager.Debug($"PlaceCat row={row}, col={col}, result={result}, isHint={isHint}");

            if (result == PlaceResult.Blocked)
            {
                return;
            }

            if (result == PlaceResult.Mistake)
            {
                SetAnnouncement(_app.Copy.invalid);
                _app.Audio.PlayMistake();
                RefreshBoard();
                RefreshStatus();
                PersistSession();
                return;
            }

            RefreshBoard();
            SetLastPlacedHighlight(row, col);
            UIAnim.CellStamp(_app, _cells[row, col]);
            RefreshStatus();
            SetAnnouncement(isHint ? _app.Copy.hintUsed : _app.Copy.catPlaced);
            _app.Audio.PlayPlace();

            if (_board.IsComplete)
            {
                _app.Audio.PlayWin();
                HandleComplete();
                return;
            }

            PersistSession();
        }

        private void Undo()
        {
            if (_board == null || !_board.Undo())
            {
                return;
            }

            RefreshBoard();
            ClearLastPlacedHighlight();
            RefreshStatus();
            SetAnnouncement(_app.Copy.undo);
            _app.Audio.PlayMark();
            PersistSession();
            LogManager.Debug("Undo");
        }

        private void ShowHint()
        {
            if (_board == null || _board.HintsRemaining <= 0)
            {
                return;
            }

            if (!_board.TryRevealHint(out int row, out int col))
            {
                return;
            }

            LogManager.Info($"ShowHint revealed at row={row}, col={col}, hintsLeft={_board.HintsRemaining - 1}");
            PlaceCat(row, col, true);
        }

        // -- 胜负处理 ---------------------------------------------------

        private void HandleComplete()
        {
            PersistSession();
            _app.Save.ClearSession();

            if (_mode == GameMode.Levels && !_recordedScore)
            {
                _recordedScore = true;
                _app.Save.AddScore(new GameScore(_date, _board.Level.id, _mode, _elapsedSeconds));
                _app.Save.UnlockNext(_levelIndex);
            }

            LogManager.Info($"LevelComplete levelId={_board.Level.id}, elapsed={_elapsedSeconds}s, hearts={_board.Hearts}, mode={_mode}");
            UIAnim.Celebrate(_app, _cells);
            ShowDialog(DialogKind.Result);
        }

        private void HandleGameOver()
        {
            LogManager.Info($"GameOver levelId={_board?.Level.id}, elapsed={_elapsedSeconds}s");
            SetAnnouncement(_app.Copy.gameOver);
            ShowDialog(DialogKind.Result);
        }

        private void ResetLevel()
        {
            if (_board == null)
            {
                return;
            }

            _board.Reset();
            _elapsedSeconds = 0;
            _accumulator = 0;
            _recordedScore = false;
            RefreshBoard();
            ClearLastPlacedHighlight();
            RefreshStatus();
            SetAnnouncement(_app.Copy.doubleTap);
            _app.Save.ClearSession();
            CloseDialog();
            LogManager.Info("ResetLevel");
        }

        private void ExitGame()
        {
            _app.Save.ClearSession();
            CloseDialog();
            if (_mode == GameMode.Daily)
            {
                _app.ShowScreen(SudokuApp.Screens.Home);
            }
            else
            {
                _app.ShowScreen(SudokuApp.Screens.Levels);
                _app.RefreshAllCopy();
            }

            LogManager.Info($"ExitGame mode={_mode}");
        }

        private void RequestExit()
        {
            LogManager.Debug("RequestExit");
            if (_board != null && _board.History.Count > 0 && !_board.IsComplete && !_board.IsGameOver)
            {
                ShowDialog(DialogKind.ExitConfirm);
                return;
            }

            ExitGame();
        }

        // -- 棋盘渲染 ---------------------------------------------------

        private void BuildBoard()
        {
            _boardElement.Clear();
            _lastPlacedCell = null;
            int size = _board.Size;
            _cells = new VisualElement[size, size];

            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    var cell = new VisualElement();
                    cell.AddToClassList("puzzle-cell");
                    cell.style.flexGrow = 0;

                    // 通过区域样式类着色：优先级低于 :hover / .mistake，状态样式仍可覆盖（.is-cat 不再覆盖底色）。
                    int region = _board.Level.regions[r][c] % LevelLibrary.RegionColors.Length;
                    cell.AddToClassList($"cell-region-{region}");

                    // 区域交界加粗分隔线：仅当右/下邻格跨区域时打标（不假设规整 3×3）。
                    if (c + 1 < size && _board.Level.regions[r][c + 1] != _board.Level.regions[r][c])
                    {
                        cell.AddToClassList("cell-edge-r");
                    }

                    if (r + 1 < size && _board.Level.regions[r + 1][c] != _board.Level.regions[r][c])
                    {
                        cell.AddToClassList("cell-edge-b");
                    }

                    // hover 遮罩层：独立子元素叠加提亮，不替换区域底色（USS 中 background-color 是替换非叠加）。
                    // 添加在 mark/cat 之前，保证内容层不被遮罩盖住。
                    var overlay = new VisualElement();
                    overlay.AddToClassList("cell-overlay");
                    cell.Add(overlay);

                    var mark = new Label(MarkGlyph);
                    mark.AddToClassList("cell-mark");
                    cell.Add(mark);

                    var cat = new Image();
                    cat.AddToClassList("cell-cat");
                    cat.style.backgroundImage = new StyleBackground(SudokuApp.IconCat);
                    cell.Add(cat);

                    int row = r;
                    int col = c;
                    cell.RegisterCallback<ClickEvent>(_ => OnCellClicked(row, col));

                    _cells[r, c] = cell;
                    _boardElement.Add(cell);
                }
            }

            // 以像素设置格子尺寸，让每行正好容纳 size 个格子。
            _boardElement.RegisterCallback<GeometryChangedEvent>(OnBoardGeometryChanged);
            LayoutCells();
            UIAnim.CellLanding(_app, _cells);
        }

        private void OnBoardGeometryChanged(GeometryChangedEvent evt)
        {
            LayoutCells();
        }

        private void LayoutCells()
        {
            if (_cells == null || _boardElement == null)
            {
                return;
            }

            // contentRect.width 已排除 padding/border，可直接作为内容可用宽度
            float contentWidth = _boardElement.contentRect.width;
            if (float.IsNaN(contentWidth) || contentWidth <= 0f)
            {
                return;
            }

            // 间距 5px * (size - 1)：代码手算保证每行恰好 size 格（USS 不支持 gap，此处与样式无关）
            float gap = 5f;
            float available = contentWidth - gap * (_board.Size - 1);
            float cellSize = available / _board.Size;
            if (cellSize <= 1f)
            {
                return;
            }

            for (int r = 0; r < _board.Size; r++)
            {
                for (int c = 0; c < _board.Size; c++)
                {
                    VisualElement cell = _cells[r, c];
                    if (cell == null)
                    {
                        continue;
                    }

                    cell.style.width = cellSize;
                    cell.style.height = cellSize;
                }
            }
        }

        private void RefreshBoard()
        {
            if (_cells == null || _board == null)
            {
                return;
            }

            int size = _board.Size;
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    RefreshCell(r, c);
                }
            }
        }

        private void SetLastPlacedHighlight(int row, int col)
        {
            ClearLastPlacedHighlight();

            VisualElement cell = _cells[row, col];
            if (cell == null)
            {
                return;
            }

            cell.AddToClassList("is-last-placed");
            _lastPlacedCell = cell;
        }

        private void ClearLastPlacedHighlight()
        {
            if (_lastPlacedCell == null)
            {
                return;
            }

            _lastPlacedCell.RemoveFromClassList("is-last-placed");
            _lastPlacedCell = null;
        }

        private void RefreshCell(int row, int col)
        {
            VisualElement cell = _cells[row, col];
            if (cell == null)
            {
                return;
            }

            CellState state = _board.Cells[row, col];
            cell.EnableInClassList("is-cat", state == CellState.Cat);
            cell.EnableInClassList("is-marked", state == CellState.Marked);
            cell.EnableInClassList("is-automarked", state == CellState.AutoMarked);
        }

        private void RefreshStatus()
        {
            if (_board == null)
            {
                return;
            }

            _catCount.text = $"{_board.CatCount} / {_board.Size}";

            bool fish0 = _board.Hearts > 0;
            bool fish1 = _board.Hearts > 1;
            bool fish2 = _board.Hearts > 2;
            _fish0.EnableInClassList("active", fish0);
            _fish1.EnableInClassList("active", fish1);
            _fish2.EnableInClassList("active", fish2);

            _btnUndo.SetEnabled(_board.History.Count > 0);
            _btnHint.SetEnabled(_board.HintsRemaining > 0 && !_board.IsComplete && !_board.IsGameOver);
            _btnHint.text = _app.Copy.hint;

            _timer.text = GameTime.FormatGameTime(_elapsedSeconds);

            if (_board.IsGameOver && !_board.IsComplete)
            {
                HandleGameOver();
            }
        }

        private void SetToolMode(bool catMode)
        {
            _toolCat = catMode;
            if (_btnMark != null)
            {
                _btnMark.EnableInClassList("active", !catMode);
                _btnCat.EnableInClassList("active", catMode);
            }

            LogManager.Debug($"SetToolMode cat={catMode}");
        }

        private void SetAnnouncement(string text)
        {
            if (_announcement != null)
            {
                _announcement.text = text;
            }
        }

        // -- 弹窗 -----------------------------------------------------------

        private void ShowDialog(DialogKind kind)
        {
            _dialogKind = kind;
            GameCopyText copy = _app.Copy;
            UIAnim.PopDialogIn(_app, _dialogOverlay, _dialogOverlay.Q<VisualElement>("dialog-card"));
            LogManager.Info($"ShowDialog kind={kind}");

            switch (kind)
            {
                case DialogKind.ResetConfirm:
                {
                    _dialogTitle.text = copy.resetConfirm;
                    _dialogBody.text = copy.resetBody;
                    _dialogCancel.text = copy.keepPlaying;
                    _dialogCancel.style.display = DisplayStyle.Flex;
                    _dialogCancel.clicked -= _dialogCancelClicked;
                    _dialogCancel.clicked += _dialogCancelClicked;
                    _dialogConfirm.text = copy.resetGame;
                    _dialogConfirmAction = ResetLevel;
                    break;
                }
                case DialogKind.ExitConfirm:
                {
                    _dialogTitle.text = copy.exitTitle;
                    _dialogBody.text = copy.exitBody;
                    _dialogCancel.text = copy.keepPlaying;
                    _dialogCancel.style.display = DisplayStyle.Flex;
                    _dialogCancel.clicked -= _dialogCancelClicked;
                    _dialogCancel.clicked += _dialogCancelClicked;
                    _dialogConfirm.text = copy.exitGame;
                    _dialogConfirmAction = ExitGame;
                    break;
                }
                case DialogKind.Tutorial:
                {
                    _tutorialStep = 0;
                    RenderTutorialStep();
                    break;
                }
                case DialogKind.Result:
                {
                    _dialogCancel.style.display = DisplayStyle.None;
                    if (_board.IsComplete)
                    {
                        _dialogTitle.text = copy.CompletionTitle(_board.Hearts, _board.HintsUsed > 0);
                        _dialogBody.text = copy.completedBody;
                        _dialogConfirm.text = _mode == GameMode.Daily || _levelIndex >= LevelLibrary.GameLevels.Length - 1
                            ? copy.next
                            : copy._continue;
                    }
                    else
                    {
                        _dialogTitle.text = copy.gameOver;
                        _dialogBody.text = copy.gameOverBody;
                        _dialogConfirm.text = copy.restart;
                    }

                    _dialogConfirmAction = _board.IsComplete ? ContinueGame : ResetLevel;
                    break;
                }
            }
        }

        private void _dialogCancelClicked()
        {
            CloseDialog();
        }

        private void RenderTutorialStep()
        {
            GameCopyText copy = _app.Copy;
            string[] titles =
            {
                copy.guideColorTitle,
                copy.guideColumnTitle,
                copy.guideTouchTitle,
                copy.guideActionTitle,
                copy.guideLivesTitle,
            };
            string[] bodies =
            {
                copy.guideColorBody,
                copy.guideColumnBody,
                copy.guideTouchBody,
                copy.guideActionBody,
                copy.guideLivesBody,
            };

            int index = Mathf.Clamp(_tutorialStep, 0, titles.Length - 1);
            _dialogTitle.text = titles[index];
            _dialogBody.text = bodies[index];
            _dialogCancel.text = copy.nextTutorial;
            _dialogCancel.style.display = DisplayStyle.Flex;
            _dialogCancel.clicked -= _dialogCancelClicked;
            _dialogCancel.clicked += _dialogCancelClicked;
            _dialogConfirm.text = index >= titles.Length - 1 ? copy.playNow : copy.nextTutorial;
            _dialogConfirmAction = index >= titles.Length - 1 ? FinishTutorial : NextTutorial;
        }

        private void NextTutorial()
        {
            _tutorialStep++;
            LogManager.Debug($"Tutorial.Next step={_tutorialStep}");
            RenderTutorialStep();
        }

        private void FinishTutorial()
        {
            _app.Save.WriteTutorialSeen(true);
            CloseDialog();
            LogManager.Info("Tutorial.Finish");
        }

        private void CloseDialog()
        {
            _dialogKind = DialogKind.None;
            UIAnim.PopDialogOut(_app, _dialogOverlay, _dialogOverlay.Q<VisualElement>("dialog-card"));
            LogManager.Debug("CloseDialog");
        }

        private void ContinueGame()
        {
            CloseDialog();
            LogManager.Info($"ContinueGame to next level (index={_levelIndex + 1})");

            if (_mode == GameMode.Daily || _levelIndex >= LevelLibrary.GameLevels.Length - 1)
            {
                ResetLevel();
                return;
            }

            StartLevel(_levelIndex + 1, _mode, _date);
        }

        // -- 持久化辅助 -----------------------------------------------------

        private void PersistSession()
        {
            if (!_sessionReady || _board == null || _board.IsComplete || _board.IsGameOver)
            {
                return;
            }

            _app.Save.WriteSession(new ActiveGameSession(
                _mode,
                _board.Level.id,
                _date,
                _board.Size,
                ToFlat(_board.Cells),
                _board.Hearts,
                _board.HintsRemaining,
                _elapsedSeconds,
                ToSnapshots(_board.History)));
        }

        private static CellState[] ToFlat(CellState[,] cells)
        {
            int size = cells.GetLength(0);
            var flat = new CellState[size * size];
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    flat[r * size + c] = cells[r, c];
                }
            }

            return flat;
        }

        private static CellState[,] ToGrid(CellState[] flat, int size)
        {
            var grid = new CellState[size, size];
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    grid[r, c] = flat[r * size + c];
                }
            }

            return grid;
        }

        private static SessionSnapshot[] ToSnapshots(List<GameSnapshot> history)
        {
            var snapshots = new SessionSnapshot[history.Count];
            for (int i = 0; i < history.Count; i++)
            {
                snapshots[i] = new SessionSnapshot(
                    history[i].cells.GetLength(0),
                    ToFlat(history[i].cells),
                    history[i].hearts);
            }

            return snapshots;
        }

        private static List<GameSnapshot> ToHistory(SessionSnapshot[] snapshots, int size)
        {
            var history = new List<GameSnapshot>(snapshots.Length);
            foreach (SessionSnapshot snapshot in snapshots)
            {
                history.Add(new GameSnapshot
                {
                    cells = ToGrid(snapshot.cells, snapshot.size > 0 ? snapshot.size : size),
                    hearts = snapshot.hearts,
                });
            }

            return history;
        }
    }
}
