using System;
using UnityEngine;
using UnityEngine.UIElements;
using MimoDoku.Core;

namespace MimoDoku.UI;

/// <summary>
/// UI Toolkit 游戏画面控制器（Phase 1 最小可玩切片）。
/// 手动接线：在 SampleScene 中给一个 GameObject 挂 UIDocument 组件，
/// 把 Gameplay.uxml 拖到 Source Asset、把 PanelSettings 拖到 Panel Settings，
/// 再把本脚本挂到同一 GameObject。Play 时 UIDocument 实例化 UXML，本控制器接管交互。
/// 交互约定（仅鼠标）：左键单击 = 切换手动标记；双击 = 放猫 / 收猫。
/// </summary>
[RequireComponent(typeof(UIDocument))]
public sealed class GameplayController : MonoBehaviour
{
    // 切片默认载入的关卡索引（第 1 关，size 5，最简单）。
    private const int DefaultLevelIndex = 0;

    // 单击标记延迟时长（毫秒）。双击会取消该延迟并改为放/收猫。
    private const long MarkDelayMs = 220;

    private UIDocument _ui = null!;
    private PuzzleGame _game = null!;
    private VisualElement _boardRoot = null!;
    private VisualElement _heartsRoot = null!;
    private Label _status = null!;
    private Label _levelLabel = null!;

    private VisualElement[][] _cellRefs = System.Array.Empty<VisualElement[]>();
    private readonly Color[] _regionColors = new Color[LevelGenerator.RegionColors.Length];

    private IVisualElementScheduledItem? _pendingMarkItem;

    private void Awake()
    {
        _ui = GetComponent<UIDocument>();
    }

    private void Start()
    {
        BuildSession(DefaultLevelIndex);
    }

    private void BuildSession(int levelIndex)
    {
        _game = new PuzzleGame(LevelGenerator.GetLevel(levelIndex));

        // UXML 已由 UIDocument（Inspector 中配置的 Source Asset）实例化到 rootVisualElement，
        // 样式 Gameplay.uss 也通过 UXML 内的 <ui:Style> 引用一并加载，无需代码 Resources.Load。
        _boardRoot = _ui.rootVisualElement.Q<VisualElement>("BoardRoot")!;
        _heartsRoot = _ui.rootVisualElement.Q<VisualElement>("Hearts")!;
        _status = _ui.rootVisualElement.Q<Label>("Status")!;
        _levelLabel = _ui.rootVisualElement.Q<Label>("LevelLabel")!;

        for (int i = 0; i < _regionColors.Length; i++)
            ColorUtility.TryParseHtmlString(LevelGenerator.RegionColors[i], out _regionColors[i]);

        BindControls();
        BuildBoard();
        RefreshAll();
    }

    private void BindControls()
    {
        _ui.rootVisualElement.Q<Button>("BtnHint")?.RegisterCallback<ClickEvent>(_ => OnHint());
        _ui.rootVisualElement.Q<Button>("BtnUndo")?.RegisterCallback<ClickEvent>(_ => OnUndo());
        _ui.rootVisualElement.Q<Button>("BtnRestart")?.RegisterCallback<ClickEvent>(_ => BuildSession(DefaultLevelIndex));

        var toggle = _ui.rootVisualElement.Q<Toggle>("ToggleAutoMark");
        if (toggle != null)
        {
            toggle.value = _game.AutoMark;
            toggle.RegisterValueChangedCallback(evt => _game.AutoMark = evt.newValue);
        }
    }

    private void BuildBoard()
    {
        int size = _game.Level.Size;
        _boardRoot.Clear();
        var cells = new VisualElement[size][];

        for (int r = 0; r < size; r++)
        {
            cells[r] = new VisualElement[size];
            var rowEl = new VisualElement();
            rowEl.AddToClassList("board-row");
            for (int c = 0; c < size; c++)
            {
                var cell = new VisualElement();
                cell.AddToClassList("cell");
                cell.userData = (r, c);
                int region = _game.Level.Regions[r][c];
                cell.style.backgroundColor = new StyleColor(_regionColors[region % _regionColors.Length]);
                cell.RegisterCallback<ClickEvent>(OnCellClick);
                rowEl.Add(cell);
                cells[r][c] = cell;
            }
            _boardRoot.Add(rowEl);
        }

        _cellRefs = cells;
    }

    private void OnCellClick(ClickEvent evt)
    {
        if (evt.currentTarget is not VisualElement cell) return;
        if (cell.userData is ValueTuple<int, int> t)
        {
            int row = t.Item1;
            int col = t.Item2;

            if (evt.clickCount >= 2)
            {
                CancelPendingMark();
                PlaceOrRemoveCat(row, col);
            }
            else
            {
                ScheduleMark(row, col);
            }
        }
    }

    private void ScheduleMark(int row, int col)
    {
        CancelPendingMark();
        _pendingMarkItem = _ui.rootVisualElement.schedule.Execute(() =>
        {
            _pendingMarkItem = null;
            if (_game.MarkCell(row, col)) RefreshCell(row, col);
        }).StartingIn(MarkDelayMs);
    }

    private void CancelPendingMark()
    {
        _pendingMarkItem?.Pause();
        _pendingMarkItem = null;
    }

    private void PlaceOrRemoveCat(int row, int col)
    {
        bool ok = _game.Cells[row][col] == CellState.Cat
            ? _game.RemoveCat(row, col)
            : _game.PlaceCat(row, col, false);

        if (ok) RefreshAll();
        else RefreshCell(row, col);

        if (_game.IsComplete) ShowStatus("YOU WIN!");
        else if (_game.IsFailed) ShowStatus("GAME OVER");
    }

    private void OnHint()
    {
        if (_game.ShowHint()) RefreshAll();
        RefreshHud();
    }

    private void OnUndo()
    {
        if (_game.Undo()) RefreshAll();
    }

    private void ShowStatus(string text)
    {
        _status.text = text;
    }

    private void RefreshAll()
    {
        int size = _game.Level.Size;
        for (int r = 0; r < size; r++)
            for (int c = 0; c < size; c++)
                RefreshCell(r, c);
        RefreshHud();
        if (!_game.IsComplete && !_game.IsFailed) ShowStatus("");
    }

    private void RefreshCell(int row, int col)
    {
        var cell = _cellRefs[row][col];
        cell.Clear();
        cell.RemoveFromClassList("cat");
        cell.RemoveFromClassList("marked");
        cell.RemoveFromClassList("auto");

        switch (_game.Cells[row][col])
        {
            case CellState.Cat:
                cell.AddToClassList("cat");
                cell.Add(new VisualElement { name = "token" }.AddUssClass("cat-token"));
                break;
            case CellState.Marked:
                cell.AddToClassList("marked");
                cell.Add(new VisualElement { name = "dot" }.AddUssClass("mark-dot"));
                break;
            case CellState.AutoMarked:
                cell.AddToClassList("auto");
                cell.Add(new VisualElement { name = "dot" }.AddUssClass("auto-dot"));
                break;
        }
    }

    private void RefreshHud()
    {
        _heartsRoot.Clear();
        for (int i = 0; i < _game.Hearts; i++)
            _heartsRoot.Add(new VisualElement { name = "heart" }.AddUssClass("heart"));

        _levelLabel.text = "Level " + _game.Level.Id;
    }
}

internal static class VisualElementExtensions
{
    internal static VisualElement AddUssClass(this VisualElement el, string ussClass)
    {
        el.AddToClassList(ussClass);
        return el;
    }
}