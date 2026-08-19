using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace MKG.Sudoku.UI
{
    /// <summary>
    /// UI 动效工具类：基于 DOTween 对 UI Toolkit 的 VisualElement 做补间动画。
    /// 仅补齐 USS transition 无法实现的节点（屏幕转场、对话框、盘面时序动效）。
    /// 所有方法首行统一短路 ReducedMotion，保证与 #app-root.reduce-motion 双保险。
    ///
    /// 注：DOTween 的 UIToolkit 模块提供 DOMove/DOMoveX/Y/DOScale/DORotate 等扩展，
    /// 但不含 VisualElement 的 DOFade/DOKill，故淡入淡出用 DOTween.To 直写 style.opacity，
    /// Kill 用静态 DOTween.Kill(target)。
    /// </summary>
    public static class UIAnim
    {
        // -- 动效规格（对齐 UI 设计规范 §3.3，克制 ease-out） -----------------
        private const float ScreenDuration = 0.22f;
        private const float ScreenOffset = 24f;
        private const float DialogInDuration = 0.24f;
        private const float DialogOutDuration = 0.18f;
        private const float DialogScaleFrom = 0.85f;
        private const float DialogMoveY = 12f;
        private const float CellLandDuration = 0.26f;
        private const float CellLandStagger = 0.02f;
        private const float CellLandOffset = 8f;
        private const float StampDuration = 0.2f;
        private const float StampScaleFrom = 0.6f;
        private const float CelebrateAmp = 6f;

        private static void Kill(VisualElement e) => DOTween.Kill(e);

        private static Tweener Fade(VisualElement e, float end, float duration)
            => DOTween.To(() => e.style.opacity.value, x => e.style.opacity = x, end, duration);

        /// <summary>屏幕转场：旧屏淡出+轻微左移，新屏从右滑入+淡入。并行执行。</summary>
        public static void TransitionTo(SudokuApp app, string oldScreen, string newScreen)
        {
            if (app == null)
            {
                return;
            }

            VisualElement next = app.GetScreen(newScreen);
            VisualElement prev = oldScreen != null ? app.GetScreen(oldScreen) : null;

            // ReducedMotion / 无目标：直接显隐。
            if (app.ReducedMotion || next == null)
            {
                if (prev != null)
                {
                    Kill(prev);
                    prev.style.display = DisplayStyle.None;
                }

                if (next != null)
                {
                    Kill(next);
                    next.style.display = DisplayStyle.Flex;
                    next.style.opacity = 1f;
                    next.style.translate = new Translate(0f, 0f, 0f);
                }

                return;
            }

            if (prev != null && prev != next)
            {
                Kill(prev);
                prev.style.display = DisplayStyle.Flex;
                Fade(prev, 0f, ScreenDuration).SetEase(Ease.OutCubic);
                prev.DOMoveX(-ScreenOffset, ScreenDuration).SetEase(Ease.OutCubic)
                    .OnComplete(() => prev.style.display = DisplayStyle.None);
            }

            Kill(next);
            next.style.display = DisplayStyle.Flex;
            next.style.opacity = 0f;
            next.style.translate = new Translate(ScreenOffset, 0f, 0f);
            Fade(next, 1f, ScreenDuration).SetEase(Ease.OutCubic);
            next.DOMoveX(0f, ScreenDuration).SetEase(Ease.OutCubic);
        }

        /// <summary>对话框进场：遮罩淡入 + 卡片从 scale(0.85)/translateY(12) 轻弹到位。</summary>
        public static void PopDialogIn(SudokuApp app, VisualElement overlay, VisualElement card)
        {
            if (app == null || overlay == null)
            {
                return;
            }

            if (app.ReducedMotion)
            {
                overlay.style.display = DisplayStyle.Flex;
                if (card != null)
                {
                    Kill(card);
                    card.style.opacity = 1f;
                    card.style.scale = new Scale(Vector2.one);
                    card.style.translate = new Translate(0f, 0f, 0f);
                }

                return;
            }

            Kill(overlay);
            overlay.style.display = DisplayStyle.Flex;
            overlay.style.opacity = 0f;
            Fade(overlay, 1f, DialogOutDuration).SetEase(Ease.OutCubic);

            if (card != null)
            {
                Kill(card);
                card.style.opacity = 0f;
                card.style.scale = new Scale(new Vector2(DialogScaleFrom, DialogScaleFrom));
                card.style.translate = new Translate(0f, DialogMoveY, 0f);
                Fade(card, 1f, DialogInDuration).SetEase(Ease.OutCubic);
                card.DOScale(1f, DialogInDuration).SetEase(Ease.OutBack);
                card.DOMoveY(0f, DialogInDuration).SetEase(Ease.OutBack);
            }
        }

        /// <summary>对话框退场：卡片缩回 + 遮罩淡出，完成后隐藏。</summary>
        public static void PopDialogOut(SudokuApp app, VisualElement overlay, VisualElement card)
        {
            if (app == null || overlay == null)
            {
                return;
            }

            if (app.ReducedMotion)
            {
                Kill(overlay);
                overlay.style.display = DisplayStyle.None;
                return;
            }

            Kill(overlay);
            Fade(overlay, 0f, DialogOutDuration).SetEase(Ease.OutCubic)
                .OnComplete(() => overlay.style.display = DisplayStyle.None);

            if (card != null)
            {
                Kill(card);
                card.DOScale(DialogScaleFrom, DialogOutDuration).SetEase(Ease.OutCubic);
                card.DOMoveY(DialogMoveY, DialogOutDuration).SetEase(Ease.OutCubic);
            }
        }

        /// <summary>盘面逐格入场（landing）：错峰淡入+上浮。每次建盘前 Kill 旧 tween。</summary>
        public static void CellLanding(SudokuApp app, VisualElement[,] cells)
        {
            if (app == null || cells == null || app.ReducedMotion)
            {
                return;
            }

            int size = cells.GetLength(0);
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    VisualElement cell = cells[r, c];
                    if (cell == null)
                    {
                        continue;
                    }

                    Kill(cell);
                    cell.style.opacity = 0f;
                    cell.style.translate = new Translate(0f, CellLandOffset, 0f);
                    float delay = (r + c) * CellLandStagger;
                    Fade(cell, 1f, CellLandDuration).SetEase(Ease.OutCubic).SetDelay(delay);
                    cell.DOMoveY(0f, CellLandDuration).SetEase(Ease.OutCubic).SetDelay(delay);
                }
            }
        }

        /// <summary>落子盖章（stamping）：标记元素从 scale(0.6) 弹性放大到位。</summary>
        public static void CellStamp(SudokuApp app, VisualElement cell)
        {
            if (app == null || cell == null || app.ReducedMotion)
            {
                return;
            }

            VisualElement mark = cell.Q<VisualElement>(null, "cell-mark");
            if (mark == null)
            {
                return;
            }

            Kill(mark);
            mark.style.opacity = 0f;
            mark.style.scale = new Scale(new Vector2(StampScaleFrom, StampScaleFrom));
            Fade(mark, 1f, StampDuration).SetEase(Ease.OutCubic);
            mark.DOScale(1f, StampDuration).SetEase(Ease.OutBack);
        }

        /// <summary>通关庆祝（celebrating）：对 is-cat 格子做波浪式跳动。</summary>
        public static void Celebrate(SudokuApp app, VisualElement[,] cells)
        {
            if (app == null || cells == null || app.ReducedMotion)
            {
                return;
            }

            int size = cells.GetLength(0);
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    VisualElement cell = cells[r, c];
                    if (cell == null || !cell.ClassListContains("is-cat"))
                    {
                        continue;
                    }

                    Kill(cell);
                    float delay = (r + c) * CellLandStagger;
                    cell.DOMoveY(-CelebrateAmp, 0.25f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(2, LoopType.Yoyo)
                        .SetDelay(delay);
                }
            }
        }

        /// <summary>
        /// 菜单猫待机动效：缓慢上飘 → 顶部边界减速停顿 → 眨眼 → 缓慢下飘，无限循环。
        /// 漂浮（translate）与眨眼（class/image）在同一个 Sequence 内联动，避免互相 Kill。
        /// 幅度 14px、单程 1.6s（InOutSine 端点自然减速），贴合"缓慢漂浮到边界再眨眼"的节奏。
        /// </summary>
        public static void CatIdle(SudokuApp app, VisualElement menuCat)
        {
            if (app == null || menuCat == null || app.ReducedMotion)
            {
                return;
            }

            const float amplitude = 14f;     // 漂浮幅度
            const float drift = 1.6f;        // 单程漂浮时长（缓慢）
            const float pauseTop = 0.35f;    // 顶部停留（眨眼窗口）
            const float blinkClose = 0.08f;  // 闭眼时长
            const float blinkOpen = 0.08f;   // 睁眼时长

            Kill(menuCat);
            menuCat.style.translate = new Translate(0f, 0f, 0f);
            SetMenuCatImage(menuCat, SudokuApp.MenuCatHappy);

            Sequence seq = DOTween.Sequence();
            seq.SetTarget(menuCat);
            // 上飘（缓慢，端点减速）
            seq.Append(menuCat.DOMoveY(-amplitude, drift).SetEase(Ease.InOutSine));
            // 顶部停顿 + 眨眼
            seq.AppendInterval(pauseTop);
            seq.AppendCallback(() => SetMenuCatImage(menuCat, SudokuApp.MenuCatWink));
            seq.AppendInterval(blinkClose);
            seq.AppendCallback(() => SetMenuCatImage(menuCat, SudokuApp.MenuCatHappy));
            seq.AppendInterval(blinkOpen + pauseTop);
            // 下飘
            seq.Append(menuCat.DOMoveY(0f, drift).SetEase(Ease.InOutSine));
            // 底部短暂停留后循环
            seq.AppendInterval(pauseTop);
            seq.SetLoops(-1, LoopType.Restart);
        }

        private static void SetMenuCatImage(VisualElement element, Texture2D texture)
        {
            if (element == null || texture == null)
                return;
            element.style.backgroundImage = new StyleBackground(texture);
        }
    }
}
