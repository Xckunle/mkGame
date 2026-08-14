# UI Apple 风格改版 · 任务拆分

> 版本：2026-08-14（v1）
> 状态：**拆分定稿，待执行**（执行顺序见 §5，设计输入见 `UI-Apple风格改版-设计规范.md`）
> 目标对象：`Assets/Resources/UI/`（SudokuRoot.uxml × 1 + SudokuTheme/Panels/Gameplay/Motion.uss × 4）
> 关联文档：`解决方案.md`（工程结构）、`Unity-PC-Refactor-Plan.md`（PC 重构方案）、`UI-Apple风格改版-设计规范.md`（设计 tokens 定稿）

---

## 一、背景与目标

对现有紫粉色系 UI（`rgb(141,17,223)` 主调）做一次整体风格改版，换成 **Apple 简约风 · 暖米调**：

- 基底 `#ECD9D9` 暖米、页面 `#F8F2F2`、卡片 `#FFFFFF`、强调豆沙 `#D48A8A`、深暖灰文字 `#2C2424`
- 大圆角、弱阴影、大留白、低饱和；动效统一缓慢平滑（0.15s~0.25s ease-out），克制动效
- 适配 PC 桌面（1920×1080 基准，内容区居中，不做左右分栏）

**本次改版只动表现层（UXML 微调 + USS 全量重写），不改玩法、不改 C# 逻辑、不改动态盘面类名。**

---

## 二、约束与"不改"清单（硬性）

| # | 约束 | 说明 |
|---|---|---|
| 1 | **不改 C#** | `Scripts/UI/*Controller.cs` 逻辑零改动。`GameplayController` 动态生成的类名 `puzzle-cell` / `cell-region-{0..8}`、`LevelSelectController` 的 `level-tile`(+number/size/state) 全部保留，只改 USS 里的样式 |
| 2 | **4 个 USS 文件结构不变** | Theme（主题/骨架/按钮基类）、Panels（菜单/选关/排行/设置/玩法）、Gameplay（盘面/格子/控制/对话框）、Motion（动效）职责划分沿用 |
| 3 | **reduce-motion 兼容保留** | `#app-root.reduce-motion *` 全局关动画的机制不能丢 |
| 4 | **UXML 结构尽量不动** | 仅清理内联 `style`（迁入 USS）与必要的容器微调；节点名、层级、`display:none` 屏幕切换逻辑不动 |
| 5 | **玩法可读性优先** | 8~9 个区域色是玩法核心，改版后必须仍可区分；错误/提示/完成反馈色必须有明确语义 |
| 6 | **PC 桌面、纯鼠标** | hover 是主反馈（PC 生效），`:active` 按下态为补充；窗口缩放（1920 基准）布局稳定 |
| 7 | **字体** | 沿用 `mengyati.ttf`（已接入 `:root`），不换字体 |

---

## 三、任务总览

| 编号 | 子任务 | 阶段 | 依赖 | 产出 |
|---|---|---|---|---|
| T0 | 设计规范定稿 | 设计 | — | `Docs/UI/UI-Apple风格改版-设计规范.md` |
| T1 | 主题层重构（Theme） | 样式 | T0 | `SudokuTheme.uss` |
| T2 | 面板层重构（Panels） | 样式 | T0 | `SudokuPanels.uss` |
| T3 | 游戏核心层重构（Gameplay） | 样式 | T0 | `SudokuGameplay.uss` |
| T4 | 动效层重构（Motion） | 样式 | T1/T2/T3 | `SudokuMotion.uss` |
| T5 | UXML 微调 + PC 布局适配 | 布局 | T1 | `SudokuRoot.uxml`（微调） |
| T6 | 验证与回归 | 验证 | T1~T5 | 检查记录 |

> T1/T2/T3 均只依赖 T0，可并行；T4 需等 T1~T3 落地（引用最终类名清单）；T5 与 T1~T4 互不阻塞可穿插；T6 收尾。

---

## 四、子任务详情

### T0 · 设计规范定稿（输入：用户方案 + 修正）

**范围**：把 Apple 暖米方案固化为可执行的 tokens，并修正方案中的硬伤。

**修正点（上一轮讨论已识别，规范已落地）**：

1. **玩法色缺失** → 补充 9 色莫兰迪低饱和区域色 + 语义反馈色（错误/提示/完成），见规范 §5
2. **主按钮白字对比度不达标**（`#D48A8A` + 白 ≈ 2.7:1）→ 改为**浅豆沙底 + 深字**（`#2C2424` ≈ 5.6:1），保留原豆沙观感
3. **次要文字加深**：`#8A7777`（4.2:1）→ `#7A6666`（5.4:1），12px 小字达标
4. **`transition: all` 在 USS 非法** → 逐属性列 `transition-property`，分层时长
5. **hover/active 并存**：PC 纯鼠标 → hover 上浮+阴影加深为主反馈，`:active` 按下缩放 0.97 为补充
6. **字体字重预期**：mengyati 单字重，`font-weight:400/500` 不真实生效（假粗体），标题用 700 观感才够

**产出**：`Docs/UI/UI-Apple风格改版-设计规范.md`（色板/字体/圆角/阴影/动效/组件状态矩阵/玩法色/对比度核验/USS 变量命名）。

**验收**：所有组件有明确视觉规格，无"待定"项；对比度核验表全部给出数值结论。

---

### T1 · 主题层重构（`SudokuTheme.uss`）

**范围**：设计 tokens 落地 + 全局骨架 + 按钮基类。

**动作**：

- `:root` 定义 USS 变量：色板（页面/基底/文字/次要/强调/卡片/分割线/禁用）、圆角、阴影、时长
- `.game-app` / `.game-shell`：外层米底 `#F8F2F2`、内容区 `#ECD9D9`、横向居中、内容壳保持竖屏列宽（推荐 480~560px，1920 基准下居中留白）
- 页面骨架：`.page-header` / `.page-title`（22px/700）/ `.page-summary`（12px 次要色）
- 按钮体系按规范 §4.2：`.primary-button`（豆沙底深字）/ `.menu-button`（次按钮：透明底+1px 豆沙描边）/ `.ghost-button`（文字按钮）/ `.round-button`（圆形导航）/ `.danger-button`
- 状态胶囊 `.status-pill`、`.cat-progress`、`.fish`

**验收**：变量引用无硬编码色值残留（游戏区域色除外，属玩法）；lint 0 错误；按钮 4 级体系在 Play 中可见。

---

### T2 · 面板层重构（`SudokuPanels.uss`）

**范围**：菜单 / 选关 / 排行 / 设置 / 玩法说明。

**动作**：

- `.menu-panel`：垂直居中大留白；`.menu-cat` 尺寸；`.menu-title`（萌雅体 42→ 按规范）、`.menu-subtitle`
- `.level-grid` / `.level-tile`：白卡、圆角 12、无阴影（80 个瓦片避免 box-shadow 开销）；状态色——`done`（低饱和绿）、`current`（豆沙实底白字）、`locked`（禁用灰）
- `.ranking-row` / `.settings-row`：白卡片、分割线用极淡 `#E9D4D4` 或间距代替描边
- `.settings-toggle`：开启态豆沙、关闭态浅灰
- `.language-chip`：选中态豆沙实底白字、未选中描边/浅底
- `.howto-panel` / `.guide-card`：白卡 + 阴影（卡片少，可用 shadow）

**验收**：选关 80 瓦片 hover 上浮、三状态清晰；设置页开关与语言 chip 选中态正确；排行行 hover 反馈。

---

### T3 · 游戏核心层重构（`SudokuGameplay.uss`）

**范围**：盘面 / 格子 / 规则切换 / 控制栏 / 对话框。

**动作**：

- `.puzzle-board`：白底盘面 + 浅边框，去掉现有蓝色调
- `.puzzle-cell`：圆角 6（格多不宜大）、hover 提亮、`:active` 微缩放；**`.cell-region-0~8` 换莫兰迪 9 色**（规范 §5.1）
- 反馈态：`.mistake`（低饱和错误红 + 0.5s 过渡）、`.hint-target`（提示琥珀/柔和高亮）、`.is-cat`、`.is-automarked`
- `.rule` 切换按钮（Color/Line/Touch）：active 态豆沙实底
- `.control`（Mark/Cat/Undo/Hint/Reset）：白卡 + 描边，active/disabled 态
- `.dialog-overlay` / `.dialog-card`：遮罩 `rgba(44,36,36,0.4)`、卡片白底大圆角 + 强阴影

**验收**：9 区域色两两可区分（低饱和但不混淆）；错误/提示反馈一眼可辨；所有动态生成类名样式齐全，无遗漏（对照 `GameplayController.cs` 出现的类名清单）。

---

### T4 · 动效层重构（`SudokuMotion.uss`）

**范围**：全部 transition / 动画定义。

**动作**：

- 统一逐属性写法（`transition-property: background-color, color, transform, box-shadow, opacity;`），**禁 `all`**
- 分层时长（规范 §3.3）：按钮 0.15s、卡片/瓦片 0.25s、面板淡入 0.25s opacity、盘面格 0.14s、mistake/hint 0.5s
- hover 上浮 4px + 阴影加深（卡片/瓦片）；`:active` 按下 `scale(0.97)`
- `.reduce-motion` 全局 0s 保留；面板显隐 opacity 0→1 淡入淡出（无位移）
- 保留现有动画语义：`.landing` / `.rewinding` / `.stamping` / `.celebrating`

**验收**：所有交互无跳变；reduce-motion 开关下全部动画归零；hover/active 在编辑器与运行版均生效。

---

### T5 · UXML 微调 + PC 布局适配（`SudokuRoot.uxml`）

**范围**：UXML 层面最小改动。

**动作**：

- 清理内联 `style`（如 `background-color: rgb(201,191,217)`、`padding: 0`、盘面内联尺寸）→ 迁入 USS
- 外层布局：`.game-app` 内容区 1280px 上限、横向居中；游戏壳保持竖屏列宽（不做左右分栏——本游戏为单列流程，侧边栏不适用，规范 §6 已定）
- 核对 7 个 screen 的 `display:none` 切换逻辑不动；`dialog-overlay` 默认隐藏不动

**验收**：1920×1080 及 1280×720 窗口下布局稳定、游戏壳居中、无横向溢出；Play 冒烟各屏幕可切换。

---

### T6 · 验证与回归

**范围**：改版后整体核验。

**动作**：

1. `read_lints` 全模块 0 错误
2. 对照 `GameplayController.cs` 逐类名清单，确认动态元素样式全覆盖
3. Unity Play 冒烟：菜单 → 选关 → 对局 → 排行 → 设置 → 玩法；每日挑战；每日对局内放猫/标记/撤销/提示/错误反馈
4. 对比度抽查：正文/辅助/按钮文字 vs 各自背景（对照规范 §8 核验表）
5. 区域色区分度：在 Color 规则下 9 色两两可辨
6. hover / active / reduce-motion 逐一验证
7. 截图比对（可用 game-loop 自检），与规范比对确认 Apple 暖米观感

**验收**：全部检查项通过，无玩法回归，无样式遗漏。

---

## 五、执行顺序与依赖

```
T0 设计规范（入口）
 ├─┬─ T1 主题层 ──────────────┐
 │ ├─ T2 面板层 ──────────────┤
 │ └─ T3 游戏核心层 ──────────┤
 │                            ├─→ T4 动效层 ──→ T6 验证回归
 └─ T5 UXML/布局（可与 T1~T4 并行）─────────────┘
```

执行策略：T0 定稿后，T1/T2/T3 并行写 USS（同一批会话内可依次完成），随后 T4 补动效、T5 微调 UXML，最后 T6 统一验证。

---

## 六、风险与对策

| 风险 | 影响 | 对策 |
|---|---|---|
| 莫兰迪 9 色区分度不足 | Color 规则玩法受损 | T3 落地后立即截图比对；若两两可辨失败，仅加宽色差或提高局部饱和度（不破坏米底整体感） |
| 对比度回归（浅色 UI 通病） | 可读性下降 | 按规范 §8 核验表逐组合抽查，按钮深字方案已保证 4.5:1+ |
| 动态盘面类名遗漏 | 格子无样式 | T6 对照 `GameplayController.cs` 类名清单全量核对 |
| 80 瓦片 box-shadow 卡顿 | 选关页掉帧 | 规范已定瓦片**无阴影**（只有大卡片用 shadow） |
| mengyati 单字重、细字重观感差 | 标题显"细" | 标题用 700、正文 400 按假粗体效果验收，观感不佳则全文上调一档 |
| 内联 style 清理漏网 | 风格不统一 | T5 全 UXML 扫描一遍，逐一迁入 USS |

---

## 七、验收总检查表（T6 使用）

- [ ] lint 0 错误
- [ ] 动态类名全覆盖（puzzle-cell / cell-region-0~8 / level-tile*）
- [ ] 对比度：正文 ≥4.5:1、大字号 ≥3:1、辅助 ≥4.5:1（或豁免标注）
- [ ] 9 区域色两两可区分
- [ ] 主/次/文字/危险 4 级按钮 hover+active 齐全
- [ ] hover 上浮 4px + 阴影加深；按下 scale 0.97
- [ ] reduce-motion 全动画归零
- [ ] 1920×1080 / 1280×720 布局稳定、内容居中
- [ ] 7 屏幕切换 + 对话框正常
- [ ] 无紫系色残留（`rgb(141,17,223)` 等）

---

## 八、变更记录

| 日期 | 变更 |
|---|---|
| 2026-08-14 | v1 定稿：拆分 T0~T6；设计输入指向设计规范文档 |
