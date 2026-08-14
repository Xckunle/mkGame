# MEMORY.md — mkgame (MimoDoku Unity PC 版)

## 项目定位
将 `F:\UnityProjects\mkgame-sudoku`（网页版「猫放置数独」TanStack Start + React）**重构成 PC 平台 Unity 工程**。
- 只做 Unity 版，**不双端并行维护 Web**（Web 版已冻结，仅作逻辑参考源）。
- 目标形态：Windows PC 桌面应用，离线优先，UI Toolkit，仅鼠标点击，无需联网/后端。

## 技术栈（已确认）
- Unity 2022.3.62f3c1 (LTS)；UI Toolkit（com.unity.modules.uielements）；TextMeshPro 3.0.7（CJK 字体）。
- 逻辑内核 `PuzzleCore` 规划为**零 UnityEngine 依赖**，可独立单测。

## 已定决策
- UI 框架 = **UI Toolkit**（UXML/USS）。
- 输入 = **仅鼠标点击**（无键盘快捷键、无手柄）。
- 触觉 → 改为**「视觉反馈」开关**（放猫/胜利时 UI 高亮脉冲），保留设置项语义。
- 棋盘渲染 = **C# 运行时按 size 动态生成格子**（5~8 尺寸通吃，不用每尺寸一套静态 UXML）。
- 字体 = **使用 Unity 自带资源**，不移植 Web 的 woff2（免 TTF 转换与授权处理）。
- 延后（非开发阻塞）：资产授权(D3，仅余猫 mascot/音频)、并行维护 Web(D5)。
- 分发(D4) 已定 = **本地 .exe 包**（Unity Windows x64 IL2CPP 构建），不接 itch.io / Steam。

## 玩法规则（源码即规范，移植自 sudoku 版）
- 非标准数独，是"猫放置"逻辑谜题：`regions[][]` 划区，`solution[j]`=第 j 行猫所在列。
- 约束：每行/列各一只猫、每区域恰一猫、**non-touching 含对角**（Chebyshev 距离 ≤1，8 邻域）。
- auto-mark：放猫后，同行/同列/同区域/8 邻域格子标 auto-marked（Web `applyCat`）。
- hint：揭示第一个未放对猫的行的正确列，每局 1 次（Web `showHint`）。
- 胜利 = 全部 size 只猫放对（对比 `solution`）。
- 每日关：`getDailyLevelIndex(date: 'YYYY-MM-DD')` = FNV-1a 哈希(fnv offset 2166136261, prime 16777619) 后 `% 80`；用本地日期键即可保证"同一天同一索引"。
- 80 关由 6 个 BASE_LEVELS + 4 种对称变换 `transformLevel` + `getBaseLevelIndex` 映射**程序化生成**（无需硬编码 80 关数据）。

## 目录约定
- `Assets/Scripts/Core/` = **PuzzleCore（已实现）**：零 UnityEngine 依赖。GameLevel/CellState、LevelGenerator(80关生成+BASE_LEVELS+FNV-1a每日索引)、PuzzleGame(放猫/auto-mark/hint/撤销/生命/胜负)、PuzzleValidator(规则校验+唯一解回溯)。
- `Assets/Scripts/Services/` = 持久化/偏好/每日服务（待开发）
- `Assets/UI/` = **UI Toolkit 平铺（已实现 Phase 1 切片）**：GameplayController.cs + Gameplay.uxml + Gameplay.uss 同目录；手动在 UIDocument 拖 UXML（非 RuntimeInitializeOnLoad 自动 bootstrap）。
- `Assets/Tests/EditMode/` = PuzzleCore 单测（待在 Unity 内补；当前由 `tools/VerifyCore` 替代验证）
- `tools/VerifyCore/` = **独立 dotnet 9 验证工程（已实现）**：`.csproj` 用 `<Compile Include>` 链接 `Assets/Scripts/Core/*.cs`（单一真源），`Program.cs` 性质测试全绿（24 项）。

## 规划文档（已复制到工程根）
- `Unity-PC-Refactor-Plan.md`：13 维重构方案。
- `Unity-PC-待决策清单.md`：决策记录（D1/D2 已定，D3/D4/D5 延后）。
- `spec/boom/boom1.md`：boom 头脑风暴素材（话题固化，状态"讨论中"）。

## 注意
- 本 agent 会话根工作空间是 mkgame-sudoku，无法直接切换；对 mkgame 一律用绝对路径读写。
- Unity CLI 不在默认路径，当前环境无法直接跑 Unity 测试；纯 C# 逻辑可用 dotnet 9 离线验证。
- 代码规范遵循团队 gf-spec（已加载技能）。其中 gf-spec 规定 `Assets/Scripts/Core/` 为框架核心层（禁止修改），但本工程为独立 UI Toolkit 项目、未引入 GameFramework 运行时，故将 `Core/` 专用于 PuzzleCore 逻辑——**此为对 gf-spec 的有意偏离**（已与用户确认）。命名空间沿用 `MimoDoku.Core`。

## C# 语言版本固定（重要）
- **项目固定使用 C# 10.0**，两处均已锁定，写代码时不得用 C# 11/12 特性（required 成员、集合表达式、raw string 字面量等）：
  - Unity 侧：`Assets/csc.rsp` 内容为 `-langversion:10.0`（Unity 2022.3 的 Roslyn 支持 C# 10；file-scoped namespace 即 C# 10 特性，故此前"所有脚本报 file-scoped namespaces 不可用"即语言版本未固定所致）。
  - 验证侧：`tools/VerifyCore/VerifyCore.csproj` 已加 `<LangVersion>10.0</LangVersion>` 与 Unity 对齐。
- **Unity 没有 implicit usings**：Core 源码必须写全 `using`（如 `LevelGenerator.cs` 顶部 `using System.Linq;`）；不要依赖 VerifyCore 的 `ImplicitUsings` 来"省" using——否则 Unity 会报 `Select` 等不存在。Core 文件即"单一真源"，须自洽可编译。
- 改完 Core 后重跑 `dotnet run -c Release` 验证（24 项性质测试）。
