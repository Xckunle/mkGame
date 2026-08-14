# MEMORY.md — mkgame (猫咪数独 Unity PC 版)

## 项目定位
将 Web 版「猫放置数独」(mkgame-sudoku, TanStack Start + React) 重构成 PC 平台 Unity 工程。
- 只做 Unity 版，不双端并行维护 Web（Web 已冻结，仅作逻辑参考源）。
- 目标：Windows PC 桌面应用，离线优先，UI Toolkit，仅鼠标点击，无需联网/后端。
- 已去 Web 品牌名 MimoDoku：命名空间/目录/类名/资源名/菜单显示名全部去品牌化，菜单显示名 = 「猫咪数独」。

## 技术栈（已确认）
- Unity 2022.3.62f3c1 (LTS)；UI Toolkit；TextMeshPro 3.0.7（CJK 字体，萌雅体 mengyati.ttf）。
- 逻辑内核零 UnityEngine 依赖，可无头单测。

## 命名空间（已改为 MKG.Sudoku.*）
- `MKG.Sudoku.Core`（纯逻辑）、`MKG.Sudoku.Services`（UnityEngine 适配）、`MKG.Sudoku.UI`（UI Toolkit 层）。
- 注意：早期记忆写的 `MimoDoku.Core` 已作废（2026-08-14 v3 重组 R1-R4 完成）。

## 目录约定（现状，2026-08-14）
- `Assets/Scripts/Core/`：4 cs，零 UnityEngine 依赖。
  - `GameBoard.cs` → `BoardGame` 棋盘状态机（放猫/标记/提示/撤销/爱心/胜负/快照）。
  - `Levels.cs` → `GameLevel` + `LevelLibrary`（80 关确定性生成 + FNV-1a 每日索引 + RegionColors）。
  - `GameStorage.cs` → 存档模型（GameProgress/GameScore/ActiveGameSession/SessionSnapshot）+ SaveGuard 守卫 + GameTime + GameRepository。
  - `GameCopy.cs` → `GameCopyText` 中英双语文案。
- `Assets/Scripts/Services/`：3 cs，依赖 UnityEngine/PlayerPrefs。
  - `SaveService.cs`（PlayerPrefs 持久化，等价 localStorage/sessionStorage）。
  - `Preferences.cs`（偏好快照 + 变更事件；原名 MimoDokuSettings）。
  - `AudioManager.cs`（音频适配；原名 MimoDokuAudio）。
- `Assets/Scripts/UI/`：SudokuApp.cs（入口：UXML 装配、屏幕切换、语言/偏好/音频、每帧 Tick、PlayMusic）+ 6 控制器（Home/LevelSelect/Gameplay/Ranking/Settings/HowToPlay）。
  - 早期记忆的 `Assets/UI/`（UXML+USS 平铺）已不存在；运行时 UXML/USS 在 `Assets/Resources/UI/`（SudokuRoot.uxml + 4 uss）。
- `Assets/Tests/EditMode/`：Core 单测待补。
- `tools/VerifyCore/`：独立 dotnet 验证工程，链接 Core cs。**当前已损坏**（见下「已知问题」）。

## 已定决策
- UI 框架 = UI Toolkit（UXML/USS）。
- 输入 = 仅鼠标点击（单击标记 / 双击放猫 / 猫咪模式按钮；无键盘、无手柄）。
- 触觉 → 改为「视觉反馈」开关（haptics 偏好，保留语义）。
- 棋盘渲染 = C# 运行时按 size 动态生成格子（5~8 尺寸通吃，BuildBoard + LayoutCells 像素化布局）。
- 字体 = 萌雅体 mengyati.ttf（USS `:root -unity-font: url("project://database/...")`）。
- 分发(D4) = 本地 .exe 包（Windows x64 IL2CPP），不接 itch.io/Steam。
- 延后：资产授权(D3)、并行维护 Web(D5)。

## 玩法规则（源码即规范）
- 非标准数独的"猫放置"逻辑谜题：`regions[][]` 划区，`solution[j]` = 第 j 行猫所在列。
- 约束：每行/列各一只猫、每区域恰一猫、non-touching 含对角（Chebyshev≤1，8 邻域）。
- auto-mark：`ApplyCat` 放猫后标记同行/列/区/8 邻域为 AutoMarked。
- hint：`TryRevealHint` 揭示首个未解行正确列，每局 1 次。
- 胜利 = CatCount == Size；失败 = Hearts <= 0（3 条小鱼）。
- 每日关：`LevelLibrary.GetDailyLevelIndex(date)` = FNV-1a（offset 2166136261, prime 16777619，32 位无符号）后 `% 80`；本地日期键保证同机同日同关。
- 80 关：6 个 BaseLevels（id 1~6，尺寸 5~8）+ 4 种对称变换（Identity/Horizontal/Vertical/Rotate）+ 颜色重映射，由 `BuildGameLevels()` 程序化生成，无硬编码 80 关数据。

## 已知问题（2026-08-14 核查）
- **VerifyCore 验证工程已损坏**：`tools/VerifyCore/Program.cs` 仍 `using MimoDoku`，而 Core 已改名 `MKG.Sudoku.Core`，`dotnet run -c Release` 编译失败（CS0246）。性质测试"全绿"前提已失效。修复：Program.cs 改 namespace + 确认 .csproj 链接路径；需用户确认是否修复。
- **R5 编辑器装配未完成**：SudokuApp 尚未挂到场景 GameObject，未真正在 Unity 内跑过（仅源码 + 离线逻辑验证）。

## C# 语言版本
- 固定 C# 10.0：Unity 侧 `Assets/csc.rsp` = `-langversion:10.0`；验证侧 `VerifyCore.csproj` 加 `<LangVersion>10.0</LangVersion>`。
- Unity 无 implicit usings：Core 源码必须写全 `using`。

## 规划文档
- `Docs/Unity-PC-Refactor-Plan.md`、`Docs/Unity-PC-待决策清单.md`、`Docs/解决方案.md`（v3 重组方案）、`Docs/资源说明.md`、`Docs/UIToolkit新人学习文档.md`。（注意：规划文档在 `Docs/`，不在工程根。）
