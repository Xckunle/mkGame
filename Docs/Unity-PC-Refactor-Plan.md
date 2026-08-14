# MimoDoku：Web → PC (Unity) 重构方案

> 状态：方案讨论阶段（尚未立项定稿）  
> 源项目：TanStack Start + React 19 + Cloudflare Workers，移动优先、纯前端、localStorage 持久化  
> 目标形态：Windows PC 桌面应用（可上 Steam / itch.io），离线优先，仅鼠标点击操作

---

## 0. 背景与目标

### 0.1 现状（已读源码确认）

- **玩法内核**：`src/game/levels.ts` 定义 `GameLevel = { id, regions: number[][], solution: number[] }`。这&#x662F;**"猫放置"逻辑谜题**（cat-placement），不是标准 9×9 数独：
  - `regions[i][j]` = 第 i 行第 j 列所属区域编号（连续、每区域恰好一只猫）。
  - `solution[j]` = 第 j 行猫所在的列索引。
  - 规则（见源码注释）：区域连续、每区域恰好一只猫、在 row/column/non-touching 规则下唯一解。
  - 棋盘尺寸 5×5 ~ 8×8（随关卡递增），共 **80 关**（`GAME_LEVELS`，由 6 个基础盘经对称变换 + 颜色偏移生成）。
- **模式**：`daily`（每日确定性谜题）+ `levels`（手工/生成关卡）。
- **持久化**：`game-storage.ts` 用 `localStorage`（progress / scores / preferences / tutorial）+ `sessionStorage`（活动会话、撤销栈）。强运行时类型守卫 + `version: 1` 版本化。
- **偏好**：`autoMark / haptics / language(en|zh) / music / reducedMotion / sound`（`game-preferences.tsx`）。
- **i18n 文案**：`src/game/game-copy.ts`（EN / CN）。
- **资产**：猫 mascot、9 色 `REGION_COLORS`、图标（PWA）、`mimodoku-gameplay-loop.ogg` 循环背景乐、woff2 字体（见 `THIRD_PARTY_NOTICES.md`，需保留授权）。
- **构建**：Cloudflare Workers 无服务器部署（`src/server.ts`），`wrangler.jsonc`。

### 0.2 重构目标

| 维度   | Web（现状）                | PC Unity（目标）    |
| ---- | ---------------------- | --------------- |
| 运行环境 | 浏览器 / 移动端              | Windows 桌面，离线优先 |
| 后端   | Cloudflare Worker（SSR） | 无后端，全部本地        |
| 输入   | 触摸 + 鼠标                | 鼠标点击（已定）            |
| 分发   | 网址 / PWA               | EXE             |
| 玩法内核 | 复用、原样移植                | 复用、原样移植（纯逻辑层）   |

### 0.3 范围界定

**重做"平台层"（UI、输入、持久化、构建），最大化复用"逻辑内核"（谜题解析/校验/求解/每日确定性）。** 这是本次重构成败的关键：内核必须零偏差、跨平台确定性。

---

## 1. 逻辑内核移植（最高优先级，独立于 Unity）

把网页里的纯逻辑抽成**不依赖 UnityEngine 的 C# 类库 `PuzzleCore`**，确保可在任何平台 + 单元测试中运行。

### 1.1 需移植的纯逻辑（来自源码）

- `levels.ts`：`GameLevel` 结构、`BASE_LEVELS`、`transformLevel`（horizontal/vertical/rotate/identity + 颜色偏移）、`GAME_LEVELS`（80 关生成）、`REGION_COLORS`。
- `getDailyLevelIndex(date)`：**FNV-1a 哈希**（`hash = 2166136261; hash ^= char; hash = Math.imul(hash, 16777619)`）→ 日期映射关卡索引（字符串 `mimodoku:${date}`，末 `>>> 0 % 80`）。Unity 端忠实复刻该算法即可，保证每日谜题确定且打散（无需与 Web 对齐）。
- `game-storage.ts` 中的**校验逻辑**：`isCellState / isBoard / isSnapshot / isGameScore` 等运行时类型守卫，应在 Unity 侧作为存档反序列化校验复用，防止坏档。
- 游戏动作（需在 Unity 侧新增，但逻辑应纯函数化）：放置/移除猫、自动标记（auto-mark）、提示（hint）、撤销（history 快照栈，≤256）、生命（hearts 0~3）、胜负判定。

### 1.2 确定性保障

- Web 用本地时区 `YYYY-MM-DD` 作日期键；Unity 端**自行选定一个约定**即可（推荐沿用本地 `YYYY-MM-DD` 以贴合原版手感），不再受 Web 约束（Web 不并行维护）。
- **算法复刻 + 性质测试**：C# 复刻 `getDailyLevelIndex`（FNV-1a，`hash = 2166136261`，逐字符 `hash ^= charCode; hash = Math.imul(hash, 16777619)`，末 `(hash >>> 0) % 80`）。验证方式与 Web 现有单测对齐思路——**性质测试**：同输入同输出、连续 60 天打散（相邻差 ≤1 的占比低、不同关卡数充足）、结果落在 `[0, 80)`。**无需锁定 `(date → index)` 黄金值**（无跨端对齐需求）。
- 关卡生成（变换 + 颜色偏移）必须是**确定性函数**（`Math.imul` 在 C# 用 `unchecked(a * b)` 模拟 32 位溢出），用性质/结构测试验证即可。

### 1.3 数据结构映射

| Web (TS)                              | Unity (C#)                                                                                       |
| ------------------------------------- | ------------------------------------------------------------------------------------------------ |
| `GameLevel { id, regions, solution }` | `[Serializable] class GameLevel { int id; int[][] regions; int[] solution; }` 或 ScriptableObject |
| `CellState` 联合类型                      | `enum CellState { Empty, Cat, Marked, AutoMarked }`                                              |
| `GameSnapshot`                        | `struct CellSnapshot { CellState[,] cells; int hearts; }`                                        |
| `GAME_LEVELS`                         | JSON 资源（构建期由生成器产出）或 `ScriptableObject` 资产                                                        |

---

## 2. 架构映射（Web 概念 → Unity 对应）

| Web / TanStack Start                                      | Unity 对应                                      | 说明                        |
| --------------------------------------------------------- | --------------------------------------------- | ------------------------- |
| `src/routes/__root.tsx`（Root + Provider + Music）          | `Bootstrap / GameRoot` 场景 + `GameManager`（单例） | 全局初始化、偏好服务、音频管理器挂载        |
| 路由 `index/levels/play/daily/ranking/settings/how-to-play` | 场景（Scene）或 UI Panel（同一场景内切换）                  | 见 §4，建议 Panel 切换而非多 Scene |
| `GamePreferencesProvider`（React Context）                  | `PreferencesService`（ScriptableObject / 单例）   | 偏好状态 + 持久化                |
| `GameMusic`（全局音频）                                         | `AudioManager`（AudioMixer + AudioSource）      | 背景乐循环 + 音效                |
| `Outlet` / 页面组件                                           | `UIManager` + Prefab / UI Toolkit 文档          | 界面渲染                      |
| Cloudflare Worker（SSR）                                    | （删除）本地逻辑                                      | 无需服务器                     |
| `game.css` / `game-motion.css`                            | UI 样式 / 动画 / Tween                            | 还原视觉与动效                   |
| 构建 `wrangler deploy`                                      | Unity Build（Windows x64, IL2CPP）              | 离线包                       |

---

## 3. UI / UX 维度

### 3.1 形态变化

- 移动**响应式** → 桌面**固定参考分辨率 + 自适应**（建议 1920×1080 设计基准，支持窗口化/全屏切换、16:9 与超宽屏）。
- 现有 `viewport` 是移动优先（`width=device-width`），Unity 侧不复用，改为桌面布局。

### 3.2 输入重构（已定：仅鼠标点击）

Web 端是「触摸 + 鼠标」，PC 端**只用鼠标点击**，不做键盘快捷键、不做手柄。

| 交互         | 实现方式                                        |
| ---------- | ------------------------------------------- |
| 选中单元格     | 鼠标左键点击                                    |
| 放/收猫      | 点击单元格切换（已放→取消）；或点猫图标再点格子         |
| 自动标记       | 点击「自动标记」按钮触发                              |
| 提示         | 点击「提示」按钮                                  |
| 撤销         | 点击「撤销」按钮（history 栈）                        |
| 菜单/导航     | 鼠标点击各 Panel 按钮                             |

> 无障碍取舍：去掉键盘导航后，纯鼠标操作需保证所有可点元素都有清晰 hover/选中态与足够点击热区；如未来要过无障碍评审，再补键盘可达性。

### 3.3 UI 技术选型（已定：UI Toolkit）

- **UI Toolkit（UIElements）**：现代、数据驱动、样式类 CSS（USS）、利于响应式与主题切换、与现有 `game.css` 的 CSS 心智一致，迁移成本低。
- 棋盘渲染方式（已定，D1）：**C# 运行时按 `size` 动态生成格子**（5~8 尺寸通吃，响应式更灵活），不用每尺寸一套 UXML+USS 静态布局。
- 品牌色 `#8d11df`、深色主题用 USS 变量统一管理；reduced-motion 通过开关切换 USS 动画类。

### 3.4 界面清单（对应路由）

菜单 → 选关（80 关进度/解锁）→ 游戏（棋盘 + 猫放置 + 自动标记 + 提示 + 撤销 + 生命 + 计时）→ 每日挑战 → 本地排行（top 20 按秒）→ 设置（语言/音乐/音效/自动标记/动效/触觉）→ 玩法说明（教程，首次启动）。

---

## 4. 数据持久化维度

| Web 存储                | 键                        | Unity 方案                                               |
| --------------------- | ------------------------ | ------------------------------------------------------ |
| `localStorage` 进度     | `game-progress-v1`       | `GameProgress` → JSON（PersistentDataPath）或 PlayerPrefs |
| `localStorage` 排行     | `game-scores-v1`         | `List<GameScore>` JSON，排序取 top20                       |
| `localStorage` 偏好     | `game-preferences-v1`    | `GamePreferences` ScriptableObject / JSON              |
| `localStorage` 教程     | `game-tutorial-seen-v1`  | bool 标记                                                |
| `sessionStorage` 活动会话 | `game-active-session-v1` | 运行时内存 `ActiveGameSession`；可选二进制断点续玩存档                  |

**要点**：

- 用 **JSON 文件 + 版本化** 而非 PlayerPrefs（容量/结构/可迁移更好），保留 `version` 字段与启动时校验（复用 §1.1 守卫）。
- 坏档策略：校验失败回退默认（与 Web `catch → removeItem → default` 一致）。
- 撤销栈 `history` ≤ 256 快照：Unity 侧用 `Stack<CellSnapshot>`，注意内存（每快照为 size×size 的 `CellState`）。

---

## 5. 国际化（i18n）维度

- `game-copy.ts`（EN/CN 键值对）→ **本地化资源**：推荐 `ScriptableObject` 字典或 CSV，或 Unity 官方 **Localization 包**（支持多语言切换、缺失回退）。
- 默认语言：`navigator.language` → `Application.systemLanguage`（`SystemLanguage.Chinese` / `English`）。
- **CJK 字体**：现有 woff2 字体受第三方授权约束（`THIRD_PARTY_NOTICES.md`），Unity 端需转为 TextMeshPro 字体资产并**保留授权声明**，不可用未授权字体替代。

---

## 6. 音频 / 动效 / 无障碍维度

| 项目  | Web                             | Unity                                                  |
| --- | ------------------------------- | ------------------------------------------------------ |
| 背景乐 | `mimodoku-gameplay-loop.ogg` 循环 | `AudioSource.loop` + AudioMixer（music 总线）              |
| 音效  | `sound` 开关                      | SFX 总线 + 开关                                            |
| 动效  | `reducedMotion`                 | 统一 `Animation/Transition` 开关（映射到偏好）                    |
| 触觉  | `haptics`（移动震动）                 | PC 无原生触觉、且已定纯鼠标 → **仅视觉脉冲反馈**（点击/放猫时的 UI 高亮或粒子）；`haptics` 偏好已定改为「视觉反馈」开关，保留设置项语义（D2） |

- 品牌色 `#8d11df`、OG 图：保留为应用主题/商店素材。
- `reduced-motion`：所有 UI 补间、粒子、猫入场动画受此开关约束（参考 Web `game-motion.css` 的作用范围）。

---

## 7. 资产迁移维度

| 资产                              | 处理                                                                    |
| ------------------------------- | --------------------------------------------------------------------- |
| 猫 mascot（SVG/PNG）               | 导出精灵图集 + 简单 2D 动画（Sprite/Animator）                                    |
| `REGION_COLORS`（9 色）            | 调色板 ScriptableObject，棋盘区域着色                                           |
| 图标（favicon / apple-touch / PWA） | 桌面应用图标（.ico）、商店封面/缩略图                                                 |
| `mimodoku-gameplay-loop.ogg`    | Unity 音频（注意：部分平台 ogg 需转码为 wav/mp3 或保持 ogg 由后端解码；**先验证 Windows 原生支持**） |
| 字体 woff2                        | TMP 字体资产 + 授权登记                                                       |
| 第三方资产                           | 严格保留 `THIRD_PARTY_NOTICES.md` 声明；新增资产须登记来源/授权                         |

---

## 8. 构建与部署维度

- **Cloudflare Workers（无服务器/全球 CDN）→ Windows Standalone（离线优先）**：删除 SSR/Worker 依赖，全部本地。
- **构建管线**：Unity `Build Settings` → Windows x64；推荐 **IL2CPP**（性能/反破解）；`Application.persistentDataPath` 存档。
- **分发**：
  - itch.io（快，零门槛）；
  - Steam（需 Steamworks SDK、商店页、成就/排行榜；可把本地排行接入 `ISteamUserStats`）。
- **离线优先**：无后端、无网络依赖；每日谜题用本地日期 + FNV-1a 计算，无需联网。

---

## 9. 测试维度

| Web                         | Unity                                                            |
| --------------------------- | ---------------------------------------------------------------- |
| `pnpm check`（Biome + tsc）   | EditorConfig + Roslyn 分析器 / Rider 检查                             |
| Playwright e2e（`tests/e2e`） | **Unity Test Framework**（EditMode 测 `PuzzleCore`；PlayMode 测关键流程） |
| —                           | **确定性单测**（FNV-1a、关卡生成、求解器）对齐 Web 黄金值                             |

- `PuzzleCore` 必须**不依赖 UnityEngine**，才能脱离引擎做纯逻辑单测，且保证 Web/Unity 一致。
- 建议保留旧 Web e2e 作为"行为对照"，直到 Unity 侧覆盖同等场景。

---

## 10. 工程化与质量

- 代码规范：以 `EditorConfig` + 命名约定替代 Biome；C# 用 `dotnet format` / Rider。
- CI：现有仓库（cxl 的 `university_fam` 风格 Git）可加 GitHub Actions 做 Unity 构建校验（需 `game-ci/unity-builder`）。
- 分支策略：重构在独立分支（如 `refactor/unity-pc`），避免破坏 Web 版并行维护。

---

## 11. 技术风险与待决策

> 决策项的实时状态与分层（含已延后的商业化/治理类）统一维护在 **`Unity-PC-待决策清单.md`**，以该清单为准。

1. **谜题规则**（源码即规范，非纯决策）：规则已在 `gameplay-page.tsx`（`applyCat` / `showHint`）与 `game-copy.ts` 指南文案中写明——non-touching **含对角**（Chebyshev≤1）、auto-mark 同行/列/区/8 邻、hint 揭示首个未解行正确猫。直接忠实移植即可，无需另做规则调研。
2. **每日算法复刻**（必做验证，非纯决策）：FNV-1a 与关卡生成的 `Math.imul` 溢出语义在 C# 精确复刻；用性质测试验证确定性 + 分布。**无需黄金值 / 跨端对齐**（Web 不并行维护，只要求 Unity 自身玩法正确）。
3. ~~**UI 框架选型**：~~ **已定 UI Toolkit**（§3.3）。
4. **资产授权**：woff2 字体、猫 mascot、音频的第三方授权在 Unity 分发（尤其 Steam 商业）下是否合规——**待决策**。
5. ~~**手柄/触觉**：~~ **已定纯鼠标、无手柄**；触觉改为仅视觉脉冲反馈，`haptics` 偏好可改为「视觉反馈」开关或移除——**待你确认如何处理该偏好项**。
6. **是否并行维护 Web 版**：重构期 Web 版是否继续运营（影响分支与资源投入）——**待决策**。
7. **棋盘渲染子决策（UI Toolkit 内部）**：UXML+USS 静态布局（每尺寸一套） vs C# 运行时按 `size` 动态生成格子——**待决策**（影响代码量与响应式灵活度）。
8. **分发渠道**：itch.io（快、零门槛）vs Steam（需 Steamworks SDK、商店页、成就/排行榜接入）——**待决策**。

---

## 12. 分阶段实施路线

- **Phase 0 — 逻辑核 Port（关键路径）**
  - 抽 `PuzzleCore`（C# 纯逻辑）：解析 `GameLevel`、放置/校验/求解、自动标记、提示、撤销、胜负。
  - 移植 `FNV-1a` 每日索引 + 80 关生成器。
  - **单测锁定确定性**（黄金值来自现有 JS 输出）。
- **Phase 1 — 最小可玩（垂直切片）**
  - UI Toolkit 原型：菜单 → 单关游戏（放猫/自动标记/撤销/胜利）→ 退出。
  - 验证内核在 Unity 内运行正确。
- **Phase 2 — 完整功能**
  - 选关（进度/解锁）、每日挑战、本地排行 top20、设置（6 项偏好）、玩法教程、存档版本化迁移。
- **Phase 3 — PC 体验打磨**
  - 纯鼠标交互打磨、窗口化/全屏、动效 + reduced-motion、音频总线、品牌主题、鼠标 hover/选中态与点击热区（无障碍）。
- **Phase 4 — 资产与分发**
  - 猫动画/精灵、调色板、字体/TMP、图标/商店素材、授权登记；构建 Windows x64 (IL2CPP)；itch.io / Steam 上架。

---

## 13. 附：关键源码锚点（移植参照）

- 关卡与谜题：`src/game/levels.ts`（GameLevel / 变换 / GAME_LEVELS / getDailyLevelIndex / REGION_COLORS）
- 存储与校验：`src/game/game-storage.ts`（类型、键、守卫、版本化）
- 偏好：`src/game/game-preferences.tsx`（GamePreferences / 默认语言）
- 文案：`src/game/game-copy.ts`
- 路由/布局：`src/router.tsx`、`src/routes/__root.tsx`
- 音频/触觉：`src/game/game-music.tsx`、`src/lib/haptics.ts`
- 约束：`AGENTS.md`（Worker 无状态、确定性每日谜题、存储版本化、资产授权登记）

> 关联记录：`spec/boom/boom1.md`（头脑风暴素材库，本方案的讨论起源）
