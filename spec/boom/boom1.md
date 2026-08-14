# MimoDoku Web → PC Unity 重构

> 将基于 TanStack Start + React 19 + Cloudflare Workers 的网页版「猫放置数独」迁往 PC 平台 Unity，进行平台形态与架构的全面重构方案讨论。

## 想法

### [2026-08-13] Web→PC Unity 重构的多维度方案推导

**背景**：

MimoDoku 当前是一个浏览器游戏：用 TanStack Start（SSR）+ React 19 + TypeScript 编写，通过 Cloudflare Workers 静态/无状态部署（`AGENTS.md`、`README.md`）。核心玩法是一套「猫放置」逻辑谜题——每行、每列、每个同色区域恰好放一只猫，且任意两只猫不能横向/纵向/斜向相邻；玩家用「标记叉号」和「放置猫」两种工具推理，错放一次扣一条鱼（共 3 条命），并支持撤销、提示、自动标记与当前局面恢复。

现有形态面向「网页、响应式、移动优先」：单页、路由切换（`/`、`/levels`、`/play`、`/ranking`、`/settings`、`/how-to-play`）、触摸+鼠标+键盘混合输入、本地 localStorage/sessionStorage 持久化、Web Audio 程序化音效与浏览器本身触觉反馈。

动机是把同一游戏搬到 **PC 桌面（Windows，可扩展 Steam）** 上，目标用户从「碎片时间手机/网页轻量玩家」转为「愿意下载安装、追求更精致桌面体验的 PC 玩家」。这不只是换一层渲染，而是一次平台迁移：运行环境从「浏览器 + 边缘 Worker」变为「本地 Standalone 可执行程序」，UI 形态、输入模型、持久化、构建发布、测试体系都要重新设计。本次记录聚焦「方案讨论」，不急于定稿。

**讨论过程**（按维度完整推导）：

#### 1. 架构映射：TanStack 路由 → Unity 场景/Prefab/ScriptableObject

- 现状：`src/router.tsx` 用 `@tanstack/react-router`，`src/routes/` 是文件式路由（`__root.tsx` 提供 `GamePreferencesProvider` + `GameMusic` 外壳，`play.tsx` 校验 `level/mode` search 参数）。页面是 React 组件（`game-home-page.tsx`、`level-select-page.tsx`、`gameplay-page.tsx`、`ranking-page.tsx`、`game-settings-page.tsx`、`how-to-play-page.tsx`）。
- 候选映射：
  - 路由 → Unity **Scene / UI Document（UI Toolkit）面板**。`/` 主页、`/levels` 选关、`/play` 对局、`/ranking` 排行、`/settings` 设置、`/how-to-play` 玩法，可对应 6 个 Scene 或同一 Scene 内的 UI 状态机（推荐后者更省切换开销）。
  - 页面组件 → **Prefab + 自定义 MonoBehaviour/UI Toolkit 脚本**。例如 `gameplay-page` 的棋盘、状态药丸、控制栏、教程弹层、结算弹层都应拆成可复用 Prefab。
  - `GameLevel` 数据（`levels.ts` 的 `BASE_LEVELS` + `transformLevel` + `GAME_LEVELS`）、`REGION_COLORS`、`GAME_COPY` 文案 → **ScriptableObject 资产**：`LevelDataSO`（含 regions、solution、id）、`CopySO`（EN/CN 两套）。这比运行时从 JSON 读更贴合 Unity 工作流，也便于策划在 Inspector 调参。
  - 根布局 Provider（`GamePreferencesProvider`）→ Unity 侧的 **单例 `GamePreferences` Service / ScriptableObject 单例**，跨场景存活（用 `DontDestroyOnLoad` 或 Addressables 加载的全局 SO）。
- 推导取舍：Web 的「路由 + 组件树 + Context」是声明式、无状态的；Unity 是命令式、有生命周期的 GameObject 图。最大的迁移成本是「把 React 的声明式渲染心智换成本地的对象生命周期/事件驱动」。建议用一个轻量 **MVVM/状态机** 层隔离：纯 C# 游戏逻辑（Solver/Board/GameState）不依赖 Unity，UI 仅订阅状态变更——这与现有 `gameplay-page.tsx` 里 `cells/hearts/history/elapsedSeconds` 等状态高度对应，迁移时可直接平移。

#### 2. 游戏核心逻辑移植：生成/求解/校验算法

- 现状核心都在 `gameplay-page.tsx` 与 `levels.ts`，且**已经是纯函数、与渲染解耦**：
  - `createEmptyBoard` / `cloneBoard`：棋盘初始化与拷贝。
  - `applyCat`：放置猫后，把「同行列、同区域、相邻（含斜向，Chebyshev 距离 ≤1）」的格子自动标记（自动叉号）。这是「约束传播」的近似实现。
  - `placeCat` 的判定：`level.solution[row] !== column` 即判错——说明**每关解已预计算**（`solution[row]` = 该行驶猫的列），校验不依赖实时求解，而是查表。
  - `levels.ts`：5 个 `BASE_LEVELS`（5×5 / 6×6 / 7×7 / 8×8 混合，solution 长度即边长）经 `transformLevel`（identity / horizontal / vertical / rotate + 颜色偏移）展开成 80 关；`getDailyLevelIndex` 用 **FNV-1a** 对 `mimodoku:${date}` 哈希取模，保证每日谜题确定且相邻日期不跳关。
- 移植策略：上述纯函数**几乎可一字不改地搬成 C#**（注意 C# 没有 JS 的 `??`、`??=` 但都有等价写法；`Array.from` 改成 `for`/LINQ）。重点保证：
  - **确定性每日谜题跨平台一致**：FNV-1a 是纯整数运算，C# 里用 `uint` 实现 `hash = (hash ^ c) * 16777619u` 并 `>>> 0` 取模即可百分百复刻 Web 结果。这是 `AGENTS.md` 明确约束（"Preserve deterministic daily puzzles"），必须写单测锁定：同一日期在 Web 与 Unity 算出相同关序号。
  - **校验用预计算解表**，不引入实时求解器，省去 CSP 求解器移植；但为「关卡校验/未来随机生成」可补一个独立 Solver（回溯 + 约束检查），用于开发期验证 `BASE_LEVELS` 确实唯一解（现有代码注释声称单解，Unity 侧应补自动化断言）。
  - 棋盘尺寸从 5 到 8 可变，`size` 必须作为数据驱动，避免硬编码网格。

#### 3. UI/UX：响应式 → PC 桌面布局 + 鼠标/键盘/触摸

- 现状：纯 CSS 响应式（`game.css` 54KB、`game-motion.css`），移动优先，`viewport-fit=cover`、禁用缩放。`gameplay-page` 的棋盘是 CSS Grid（`--board-size` 变量），单元格是 `<button>`，交互靠 `onClick` 单击（220ms 防抖判标记）、`onDoubleClick` 双击（放猫）、`onKeyDown` 键 `c` 放猫。
- PC 重构方向：
  - **布局**：放弃响应式窄屏适配，改固定桌面尺寸（如 1280×720 / 16:9，支持窗口缩放与全屏）；棋盘更大、留白更多、字体放大；主菜单/选关用更「PC 游戏感」的布局（左侧导航或卡片网格）。
  - **输入模型**：鼠标为主——左键单击标记、右键或双击放猫；键盘补充（方向键移动光标、`1/2` 切工具、`Z` 撤销、`H` 提示、`R` 重置、`Esc` 退出）；保留触摸屏支持（Unity 的 Pointer 事件统一处理鼠标/触摸）。双击在桌面更自然，但需权衡误触——可考虑「工具切换」模式（当前 Web 已是 mark/cat 工具切换），PC 上用工具切换比依赖双击更稳健。
  - **光标/焦点**：PC 需要清晰的 hover 态、键盘焦点环、可访问性焦点管理（React 用 `aria-*` + `<button>`，Unity 用 `EventSystem` + `Selectable`）。
  - **动画**：现有大量 CSS 动画（落猫、鱼消失、标记涟漪、结算粒子）。Unity 用 DOTween / Animation / UI Toolkit 过渡重做，保留「治愈感」基调。

#### 4. 数据持久化：localStorage/sessionStorage → PlayerPrefs / JSON / SQLite

- 现状（`game-storage.ts`）双轨：
  - **localStorage（持久）**：`game-progress-v1`（activeLevelIndex / unlockedLevelIndex）、`game-scores-v1`（排行前 20，`GameScore{date,level,mode,seconds}`）、`game-preferences-v1`、`game-tutorial-seen-v1`。所有读写都包 try/catch 且带**版本前缀 `-v1` 与解析校验**，损坏数据自动清除回默认。
  - **sessionStorage（对局恢复）**：`game-active-session-v1` 存 `ActiveGameSession`（cells / hearts / hints / history≤256 / elapsedSeconds / levelId / mode / version:1），刷新或重进能恢复当前局。
- Unity 映射：
  - 小量偏好/进度 → **PlayerPrefs**（键名沿用 `*-v1` 便于迁移识别），但 PlayerPrefs 无结构、难校验，建议**统一改 JSON 文件存档到 `Application.persistentDataPath`**，自己实现带 version 字段 + 解析校验 + 损坏回退的读写层（直接复刻现有 try/parse/validate 逻辑）。
  - 排行（前 20、按秒排序）→ JSON 文件即可；若未来要跨设备/云存档或更大规模，可上 **SQLite**（Unity 用 `sqlite-net` 或原生插件）——但当前 20 条本地排行，JSON 足够，避免过度设计。
  - 对局恢复（session）→ Unity 的「暂停/退出时序列化当前 GameState 到文件，重进时反序列化」，等价于 sessionStorage；注意 Unity 有 `OnApplicationPause/Quit` 时机，要在合理节点落盘。
  - **关键约束**：保留现有「版本化 schema + 校验 + 损坏回退」哲学（`AGENTS.md`："Keep local-storage and session-storage schemas versioned"），Unity 存档层必须同样健壮。

#### 5. 国际化：EN/CN 文案与字体

- 现状（`game-copy.ts`）：`GAME_COPY = { en, zh }`，大量函数式字符串（`completionTitle(fishRemaining, hintUsed)`、`puzzleCell(...)` 等需运行时插值）。`game-preferences.tsx` 默认按 `navigator.language` 判断 zh/en。
- Unity 映射：
  - 文案 → **ScriptableObject / 资源表（Localization 包 `StringTable`）**，EN/CN 两套 `StringTable`，支持 `%0`、`%1` 占位符替代 JS 模板函数（如 `fishRemaining` 用 `{0} fish remaining` / `还剩 {0} 条小鱼`）。
  - 字体：EN 用默认无衬线；CN 需**显式指定中文字体**（Unity 不自带完整 CJK 字体，需打包 TTF/OTF，注意 `THIRD_PARTY_NOTICES.md` 的字体授权）。猫 mascot 的治愈风 UI 字体也要一并确认授权。
  - 运行时语言切换：Web 用 React Context + `document.documentElement.lang`；Unity 用 Localization 包的 `LocalizationSettings.SelectedLocale` 切换，UI 文本绑定自动刷新。
  - 注意 `completionTitle` 的「assists 计数」逻辑（3-鱼数+提示）要原样保留。

#### 6. 音频 / 动效 / 无障碍：reduced-motion、haptics 在 PC 的替代

- 音频现状：
  - 背景乐 `game-music.tsx`：单一 OGG 循环（`mimodoku-gameplay-loop.ogg`，音量 0.14），首次 `pointerdown`/`keydown` 后 `play()`（绕过自动播放限制），受 `preferences.music` 控制。
  - 音效 `playFeedback`：用 **Web Audio API 程序化合成**（oscillator + gain 包络），无音频文件——move/hint/mistake/complete 各一组频率。这在 Unity 里要么换成真实音效资产（更可控、更好听），要么用 Unity 的 `AudioSource` + 程序化方式（OnAudioFilterRead 合成，复杂）。**建议**：把程序化音效替换为正式 SFX 资产（喵叫、落子、错误、通关），背景乐保留 OGG/MP3 循环。
- 动效 / reduced-motion：`AGENTS.md` 与 `game-preferences.tsx` 有 `reducedMotion` 开关，`game-motion.css` 控制装饰动画，结算延迟也受其影响（`reducedMotion ? 0 : ...`）。Unity 侧用统一「动效管理器」在启动时读取偏好，关闭 Tween/粒子/过渡。
- Haptics 替代：Web 用 `navigator.vibrate` + Safari switch hack（`haptics.ts`）。**PC 无振动马达**，替代方案：
  - 视觉替代：错误时屏幕轻微抖动（camera shake）/ 红闪；
  - 音频替代：错误音效本身已提供反馈；
  - 可选：支持 **Xbox/PS 手柄的震动**（Unity 的 `Gamepad` API）作为高级特性，但非必须；
  - 设置里 `haptics` 开关在 PC 可重命名为「触觉/震动反馈」并在无手柄时禁用或映射到视觉反馈。

#### 7. 构建与部署：Cloudflare Workers → Windows EXE / Steam

- 现状：`wrangler.jsonc` + Cloudflare Workers 无状态部署（`pnpm run deploy`）；`package.json` 锁 Node 22 / pnpm 10；`AGENTS.md` 强调 "Keep the Worker stateless"、"Avoid Node.js-only runtime APIs"。
- Unity 构建：用 **Unity Build Settings → PC, Mac & Linux Standalone → Windows x86_64** 产出 `MimoDoku.exe` + 数据目录。构建管线从 `pnpm build`（Web 打包）换成 Unity 的 Build Pipeline（可脚本化 `BuildPipeline.BuildPlayer` 做 CI）。
- 分发：
  - 直接：官网/itch.io 下载 EXE 安装包（InnoSetup/NSIS 或 Unity 自有 installer）；
  - Steam：需 Steamworks SDK 接入（appid、成就、云存档可选），这是 PC 化的最大新增工作量之一；
  - 自动更新：Web 天然即时更新，PC 需更新器或 Steam 托管。
- 注意：Web 的无状态/边缘部署优势在 PC 消失——但这恰好让**本地持久化、离线游玩、无需服务器**成为 PC 版卖点。

#### 8. 测试：Playwright e2e → Unity Test Framework

- 现状：`tests/e2e/`（Playwright 用户旅程）、`playwright.config.ts`、`biome` lint、`pnpm check/test/e2e/build`（`AGENTS.md`："Update Playwright tests for user-visible behavior changes"）。
- Unity 映射：
  - **纯逻辑层（Solver/Board/GameState/每日哈希/关卡变换）** → **Unity Test Framework（EditMode 测试）**，这部分最关键且最容易移植——直接把现有纯函数逻辑搬过来后，用 UTF 断言：80 关棋盘尺寸正确、每日哈希与 Web 一致、放猫/自动标记/扣命/撤销行为正确、单解性。
  - **UI/集成** → UTF PlayMode 测试（模拟点击棋盘、验证状态），但比 Playwright 贵；可辅以 **UI Toolkit 的 Q&A 测试**或截图对比。
  - 建议保留「行为级」测试覆盖：完成一关→解锁下一关、记录排行、偏好持久化、每日谜题确定性。
  - 存档损坏回退逻辑也需单测（复刻 `isBoard/isGameScore` 等校验）。

#### 9. 资产：猫 mascot、图标、音频、字体

- 现状 `public/`：`og.png`、apple-touch-icon、favicon、manifest、字体文件、`/audio/mimodoku-gameplay-loop.ogg`。猫 mascot 在代码里是 **`CatFace` SVG 组件**（`cat-face.tsx`），非位图。
- 重构资产清单：
  - 猫 mascot：`CatFace` 是矢量 SVG，可转 Sprite/UI Toolkit 矢量或重绘为更精细的位图/帧动画（落猫、庆祝吃鱼）。这是「治愈感」核心资产，建议升级为带表情的精灵图。
  - 区域配色：`REGION_COLORS`（9 色）直接复用为 Unity 调色板。
  - 图标/窗口图标：EXE 图标、Steam 胶囊图需按平台规范重制。
  - 音频：背景乐 OGG 可复用；SFX 需新做（见第 6 点）。
  - 字体：CJK 字体授权（见第 5 点）。
  - **所有新二进制资产须登记 `THIRD_PARTY_NOTICES.md`**（`AGENTS.md` 约束），遵守 MIT 不授予第三方素材再分发权的提醒。

#### 10. 技术风险与待决策点

- **风险 A — 重写成本 vs 复用**：游戏逻辑纯函数可复用，但 UI/动画/输入几乎要重写。决策：是否值得为 PC 版单独维护一套代码，还是做「Web+PC 共享 C# 核心 + 双前端」？→ **倾向：抽取纯 C# 核心库，UI 各自实现**。
- **风险 B — 确定性每日谜题**：必须保证 C# FNV-1a 与 Web 完全等价，否则老玩家每日进度对不上。→ 需跨平台一致性单测（高优先级）。
- **风险 C — 存档迁移**：若想让 Web 玩家进度带到 PC（或无此需求？），需定义导入/导出格式。→ 待决策：是否支持进度迁移。
- **风险 D — Steam 集成工作量**：成就、云存档、DRM、审核。→ 是否首发上 Steam，还是先独立 EXE？
- **风险 E — 动效/音频体验降级**：程序化音效换资产、haptics 无替代。→ 需音频/美术资源投入。
- **待决策点（未定稿）**：
  1. PC 版是「独立买断/免费/含广告」何种商业模式？
  2. 是否保留每日谜题（PC 离线也能算，依赖本地日期）？
  3. 排行榜是否仍纯本地，还是接入 Steam 好友榜？
  4. 输入主模型：工具切换 vs 双击（桌面体验更稳的方案）？
  5. 网格上限是否仍 8×8，是否借 PC 性能做更大/动画更丰富关卡？
  6. 是否需要云存档/跨端进度同步？

**结论**：

尚未定稿。当前阶段把「Web MimoDoku」拆解为可迁移的子系统的认知已经清晰：**纯 C# 游戏内核（关卡数据、变换、每日哈希、棋盘约束、状态机）可高保真复用并配 UTF 单测；UI/输入/持久化/音频/构建需按 PC 形态重做**。建议下一步先落地一个「纯逻辑 Port + UTF 确定性测试」的最小验证（不碰 Unity 编辑器也能用 `dotnet test` 跑），再决定是否全面立项。本 boom 记录作为方案讨论底稿，待产品/商业决策（上 Steam？商业模式？进度迁移？）后转入正式 PRD。

## 参考

- `src/game/levels.ts` — 关卡数据结构、5 基础关 + 对称变换生成 80 关、FNV-1a 每日谜题确定性哈希
- `src/game/game-storage.ts` — localStorage/sessionStorage 版本化 schema 与解析校验
- `src/game/game-preferences.tsx` — 偏好（EN/CN、音乐、音效、reduced-motion、haptics）
- `src/game/game-copy.ts` — EN/CN i18n 文案（含函数式插值）
- `src/game/gameplay-page.tsx` — 核心玩法：applyCat 自动标记、placeCat 校验、撤销/提示/命数/计时
- `src/game/game-music.tsx`、`src/lib/haptics.ts` — 背景乐与触觉反馈实现
- `src/router.tsx`、`src/routes/*` — TanStack 文件式路由与 6 个页面
- `README.md`、`AGENTS.md` — 项目整体约束（无状态 Worker、确定性每日谜题、版本化存档、资产授权登记）
- `C:\Users\陈绪良\.workbuddy\skills\boom\templates\` — boom / index 模板

---
状态：讨论中
