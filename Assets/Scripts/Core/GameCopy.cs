namespace MKG.Sudoku.Core
{
    public enum GameLanguage
    {
        En,
        Zh,
    }

    /// <summary>
    /// 全部 UI 文案（中英双语），与 Web 版 game-copy.ts 保持一致。
    /// </summary>
    public sealed class GameCopyText
    {
        public string needPrompt;
        public string autoMark;
        public string autoMarkDescription;
        public string backToGame;
        public string homeTitle;
        public string cat;
        public string catPlaced;
        public string chooseLevel;
        public string completedBody;
        public string completedLabel;
        public string _continue;
        public string currentLevel;
        public string dailyPuzzle;
        public string doubleTap;
        public string exitBody;
        public string exitGame;
        public string exitTitle;
        public string gameControls;
        public string gameModes;
        public string gameOver;
        public string gameOverBody;
        public string gameStatus;
        public string guideActionBody;
        public string guideActionTitle;
        public string guideColorBody;
        public string guideColorTitle;
        public string guideColumnBody;
        public string guideColumnTitle;
        public string guideLivesBody;
        public string guideLivesTitle;
        public string guideTouchBody;
        public string guideTouchTitle;
        public string haptics;
        public string hapticsDescription;
        public string help;
        public string homeSettings;
        public string homeSubtitle;
        public string hint;
        public string hintUsed;
        public string howToPlay;
        public string invalid;
        public string keepPlaying;
        public string language;
        public string leaderboard;
        public string level;
        public string levels;
        public string localRanking;
        public string mark;
        public string next;
        public string nextTutorial;
        public string noScores;
        public string openDaily;
        public string openRanking;
        public string playNow;
        public string preferences;
        public string music;
        public string musicDescription;
        public string reducedMotion;
        public string reducedMotionDescription;
        public string reset;
        public string resetBody;
        public string resetConfirm;
        public string resetGame;
        public string restart;
        public string settings;
        public string sound;
        public string soundDescription;
        public string totalLevels;
        public string time;
        public string tutorialProgress;
        public string undo;

        /// <summary>玩家使用了多少次辅助（失去的小鱼 + 提示）。</summary>
        public string CompletionTitle(int fishRemaining, bool hintUsed)
        {
            int assists = 3 - fishRemaining + (hintUsed ? 1 : 0);
            if (assists <= 0) return Perfect;
            if (assists == 1) return Excellent;
            return GoodJob;
        }

        public string FishRemaining(int count) => string.Format(FishRemainingFormat, count);
        public string HintRemaining(int count) => string.Format(HintRemainingFormat, count);
        public string PuzzleBoard(int level) => string.Format(PuzzleBoardFormat, level);
        public string PuzzleCell(int level, int row, int column, string state) =>
            string.Format(PuzzleCellFormat, level, row, column, state);

        // 供上述方法使用的本地化格式片段
        public string Perfect;
        public string Excellent;
        public string GoodJob;
        public string FishRemainingFormat;
        public string HintRemainingFormat;
        public string PuzzleBoardFormat;
        public string PuzzleCellFormat;
    }

    public static class GameCopy
    {
        public static GameCopyText Get(GameLanguage language)
        {
            return language == GameLanguage.Zh ? Zh : En;
        }

        public static readonly GameCopyText En = new GameCopyText
        {
            needPrompt = "Need Help?",
            autoMark = "Automatic X marks",
            autoMarkDescription = "Mark impossible cells after placing a cat.",
            backToGame = "Back to game",
            homeTitle = "Sudoku for Cats",
            cat = "Cat",
            catPlaced = "A cat found its perfect territory.",
            chooseLevel = "Choose a level",
            completedBody = "Every cat has a cozy territory of its own.",
            completedLabel = "Completed",
            _continue = "Next level",
            currentLevel = "Current",
            dailyPuzzle = "Daily Puzzle",
            doubleTap = "Click once to mark; double-click to place a cat.",
            exitBody = "Your current board progress will be lost.",
            exitGame = "Exit game",
            exitTitle = "Exit this puzzle?",
            gameControls = "Game controls",
            gameModes = "Game modes",
            gameOver = "Out of fish",
            gameOverBody = "The cats need a little more space. Try this board again.",
            gameStatus = "Game status",
            guideActionBody =
                "Click once to add an X. Double-click a tile—or select Cat—to place a cat.",
            guideActionTitle = "Mark your deductions",
            guideColorBody = "Every connected color territory must contain exactly one cat.",
            guideColorTitle = "One cat in every color",
            guideColumnBody = "Each row and column can contain only one cat.",
            guideColumnTitle = "One cat in each row and column",
            guideLivesBody = "An incorrect cat costs one fish. Lose all three and the board restarts.",
            guideLivesTitle = "Only three chances",
            guideTouchBody =
                "Cats cannot occupy horizontally, vertically, or diagonally adjacent cells.",
            guideTouchTitle = "Cats cannot be adjacent",
            haptics = "Visual feedback",
            hapticsDescription = "Show a pulsing highlight for moves and mistakes.",
            help = "How to play",
            homeSettings = "Settings",
            homeSubtitle = "A cozy Sudoku puzzle for clever cat lovers.",
            hint = "Hint",
            hintUsed = "A cat showed you where it likes to sit.",
            howToPlay = "How to play",
            invalid = "That tile is not safe. You lost a fish.",
            keepPlaying = "Continue playing",
            language = "Game language",
            leaderboard = "Ranking",
            level = "Level",
            levels = "Levels",
            localRanking = "Times ranked on this device",
            mark = "Mark",
            next = "Play again",
            nextTutorial = "Next",
            noScores = "Complete a puzzle to record your first time.",
            openDaily = "Open daily challenge",
            openRanking = "View times ranked on this device",
            playNow = "Start playing",
            preferences = "Preferences",
            music = "Background music",
            musicDescription = "Play the cozy music loop while you solve.",
            reducedMotion = "Reduce motion",
            reducedMotionDescription = "Turn off decorative movement and transitions.",
            reset = "Reset",
            resetBody = "The current board and fish will return to their starting state.",
            resetConfirm = "Start over?",
            resetGame = "Reset puzzle",
            restart = "Try again",
            settings = "Game settings",
            sound = "Sound effects",
            soundDescription = "Play gentle sounds for moves and mistakes.",
            totalLevels = "80 logic challenges",
            time = "Time",
            tutorialProgress = "Tutorial step",
            undo = "Undo",
            Perfect = "Perfect!",
            Excellent = "Excellent!",
            GoodJob = "Good job!",
            FishRemainingFormat = "{0} fish remaining",
            HintRemainingFormat = "Hint, {0} remaining",
            PuzzleBoardFormat = "Level {0} puzzle board",
            PuzzleCellFormat = "Level {0}, row {1}, column {2}, {3}",
        };

        public static readonly GameCopyText Zh = new GameCopyText
        {
            needPrompt = "需要帮助？",
            autoMark = "自动标记叉号",
            autoMarkDescription = "放猫后自动标记不能放猫的格子。",
            backToGame = "返回游戏",
            homeTitle = "猫咪数独",
            cat = "猫咪",
            catPlaced = "猫咪找到了自己的专属领地。",
            chooseLevel = "选择关卡",
            completedBody = "每只猫都找到了互不打扰的舒适领地。",
            completedLabel = "已完成",
            _continue = "下一关",
            currentLevel = "当前",
            dailyPuzzle = "每日挑战",
            doubleTap = "单击格子标记叉号，双击格子放置猫咪。",
            exitBody = "退出后，当前棋盘进度将不会保留。",
            exitGame = "退出游戏",
            exitTitle = "退出当前游戏？",
            gameControls = "游戏操作",
            gameModes = "游戏模式",
            gameOver = "小鱼用完了",
            gameOverBody = "猫咪们需要更多空间，重新试试这一关吧。",
            gameStatus = "游戏状态",
            guideActionBody = "单击格子标记叉号；双击格子或选择“猫咪”来放置猫咪。",
            guideActionTitle = "标记你的推理",
            guideColorBody = "每种颜色领地中只能放一只猫咪。",
            guideColorTitle = "每种颜色一只猫",
            guideColumnBody = "每一行和每一列都只能放一只猫咪。",
            guideColumnTitle = "同行同列各一只猫",
            guideLivesBody = "放错一只猫会失去一条小鱼，失去三条小鱼后需要重来。",
            guideLivesTitle = "只有三次机会",
            guideTouchBody = "任意两只猫咪都不能放在横向、纵向或斜向相邻的格子里。",
            guideTouchTitle = "猫咪不能放在相邻格子",
            haptics = "视觉反馈",
            hapticsDescription = "移动或出错时显示高亮脉冲提示。",
            help = "玩法介绍",
            homeSettings = "游戏设置",
            homeSubtitle = "给聪明猫奴的治愈系数独游戏。",
            hint = "提示",
            hintUsed = "一只猫咪悄悄告诉了你它喜欢的位置。",
            howToPlay = "玩法介绍",
            invalid = "这个位置不安全，失去一条小鱼。",
            keepPlaying = "继续游戏",
            language = "游戏语言",
            leaderboard = "排行榜",
            level = "关卡",
            levels = "关卡",
            localRanking = "当前设备用时排行榜",
            mark = "标记",
            next = "再玩一次",
            nextTutorial = "下一步",
            noScores = "完成任意棋盘后，这里会记录你的最佳用时。",
            openDaily = "进入每日挑战",
            openRanking = "查看当前设备用时排行榜",
            playNow = "开始游戏",
            preferences = "偏好设置",
            music = "背景音乐",
            musicDescription = "解题时播放轻松愉悦的背景音乐。",
            reducedMotion = "减少动态效果",
            reducedMotionDescription = "关闭装饰动画和过渡效果。",
            reset = "重置",
            resetBody = "当前棋盘和小鱼状态都会恢复初始值。",
            resetConfirm = "要重新开始吗？",
            resetGame = "确认重置",
            restart = "重新挑战",
            settings = "游戏设置",
            sound = "音效",
            soundDescription = "移动或出错时播放轻柔的反馈音效。",
            totalLevels = "80 个逻辑挑战",
            time = "用时",
            tutorialProgress = "教学步骤",
            undo = "撤销",
            Perfect = "完美通关！",
            Excellent = "出色通关！",
            GoodJob = "通关成功！",
            FishRemainingFormat = "还剩 {0} 条小鱼",
            HintRemainingFormat = "提示，剩余 {0} 次",
            PuzzleBoardFormat = "第 {0} 关棋盘",
            PuzzleCellFormat = "第 {0} 关，第 {1} 行，第 {2} 列，{3}",
        };
    }
}
