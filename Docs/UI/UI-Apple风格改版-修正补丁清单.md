# UI Apple 风格改版 · 修正补丁清单

> 配套：`UI-Apple风格改版-设计规范.md`（v1）、`UI-Apple风格改版-任务拆分.md`（v1）
> 审查基准：Unity UIToolkit 实际能力边界（非浏览器 CSS）
> 用途：逐条打勾，把 🔴/🟠 项落到两文档；🟡 作补充规格
> 生成日期：2026-08-14

---

## 如何使用
- 每条补丁标了 **严重度 / 位置（文档+章节）/ 问题 / 补丁（具体改动）/ 验收**。
- 🔴 阻断：不修会导致 lint 报错、动效失效或功能实现不了，优先改。
- 🟠 严重：不改会玩法回归或达不到预期观感，T0/T3/T6 落地。
- 🟡 严谨：内部不一致 / 可访问性兜底，作为补充规格并入。
- 🟢 取向：非错误，按需采纳。

---

## 🔴 P1 · 面板/对话框淡入 与 display:none 切换逻辑冲突（决策项）

- **位置**：`设计规范` §6、§3.3；`任务拆分` T4、T5
- **问题**：§6/T5 承诺 7 个 screen 与 `dialog-overlay` 用 `display:none` 切换且 C# 不动；T4 却要求"面板显隐 opacity 0→1 淡入淡出"。UIToolkit **不能对 `display` 做过渡**，且节点由 `display:none` 增删，opacity 过渡大概率不触发 → 实际是瞬时出现，没有淡入。
- **补丁**：在 `任务拆分` T4 §动作 顶部新增一条约束：
  > **约束（新增）**：因 `#app-root` 下 7 screen 与 `dialog-overlay` 由 C# 以 `display:none` 切换且本次不改逻辑，USS `opacity` 过渡无法在显隐时触发。二选一，需产品决策：
  > - **(a) 默认**：T4 放弃面板/对话框淡入，仅保留 hover/active/反馈类动效（mistake/hint/landing 等）；
  > - **(b) 坚持淡入**：须将 screen/dialog 显隐改为 `visibility+opacity` 方案，并要求微调 UXML 或 C#（破"不改逻辑"前提，需单独评估）。
  >
  > 建议默认 (a)，把"面板淡入"从 T4 验收中移除或标注为"取决于 P1 决策"。
- **验收**：T4 验收表"面板显隐 opacity 淡入"改为"按 P1 决策执行"，不再默认要求淡入。

---

## 🔴 P2 · USS transition 语法错误（会触发 lint / 规则失效）

- **位置**：`设计规范` §4.1、§4.2
- **问题**：
  - §4.1 `transition: background-color, transform, box-shadow 250ms ease-out;`（多属性 + 单个时长混写）非法；
  - §4.2 `transition-duration: 150ms; ease-out;`（裸 `ease-out` 不是合法属性名）非法，且漏写 `transition-timing-function` → 缓动回退成默认 `ease`，与你要求的 `ease-out` 不符。
- **补丁**：统一改为逐属性 longhand。示例（替换 §4.1 卡片块）：
  ```css
  .card {
    background-color: #FFFFFF;
    border-radius: var(--r-card);
    padding: 16px;
    box-shadow: var(--s-card);
    transition-property: background-color, transform, box-shadow;
    transition-duration: var(--t-card);
    transition-timing-function: ease-out;
  }
  ```
  按钮（§4.2 通用行）改为：
  ```css
  transition-property: background-color, color, transform;
  transition-duration: var(--t-button);
  transition-timing-function: ease-out;
  ```
- **验收**：T6 `read_lints` 0 错误；全局无 `transition: <多属性>, <时长>` 混写、无裸 `ease-out`。

---

## 🔴 P3 · `transform: translateY(-4px)` 可能无效，且与 `:active` 互相覆盖

- **位置**：`设计规范` §4.1、§4.2、§3.3；`任务拆分` T4
- **问题**：UIToolkit 的 `transform` 支持 `translate(x,y)`/`scale()`/`rotate()`，不保证支持 `translateY()` 单独函数；且 hover 写 `transform: translateY(-4px)`、active 写 `transform: scale(0.97)` 同属 `transform` 属性，active 会**整体覆盖** hover，按下时上浮 4px 丢失。
- **补丁**：改用独立属性 `translate:` / `scale:`（二者可叠加，hover 上浮 + active 按下同时成立）。示例：
  ```css
  .card:hover  { translate: 0 -4px;  box-shadow: var(--s-card-hover); }
  .card:active { scale: 0.97; }
  .primary-button:active { background-color: var(--c-accent-press); scale: 0.97; }
  ```
  并把 `任务拆分` T4 "hover 上浮 4px" 的说明从 `transform: translateY(-4px)` 改为 `translate: 0 -4px`。
- **验收**：hover+按下同时生效（上浮且不丢失）；无 `translateY()` 写法。

---

## 🔴 P4 · `--r-pill: 999px` 漏写进 `:root`

- **位置**：`设计规范` §3.1（定义）、§4.3（使用）、§7（变量块缺失）
- **问题**：§7 `:root` 只定义了 `--r-card/--r-button/--r-cell`，**缺 `--r-pill`**。所有胶囊（`status-pill`、导航圆钮）用 `var(--r-pill)` 解析失败 → `border-radius` 回退初始值 0 → **胶囊变方角**。
- **补丁**：在 §7 `:root` 变量块（圆角分组）补一行：
  ```css
  --r-pill: 999px;
  ```
- **验收**：`status-pill` / 圆钮在 Play 中为全圆角；T6 抽查无方角胶囊。

---

## 🟠 P5 · 单元格主数字色 与 "给定数/填入数"区分 未定义（玩法回归风险）

- **位置**：`设计规范` §5.2；`任务拆分` T3
- **问题**：`.puzzle-cell` 只写了圆角/hover/active，**没给主数字色**；更关键的是 Sudoku 必须有"题面给定数字 vs 玩家填入数字"的视觉区分（通常靠类名如 `.given`/`.fixed`/`.user` 或不同字色），规范完全没提 → T3 极易丢掉该区分，玩法可读性回归。
- **补丁**：在 §5.2 增加：
  ```css
  .puzzle-cell { color: var(--c-text); }            /* 主数字 #2C2424，落在区域色上对比 ≥6:1 */
  .puzzle-cell.given { color: var(--c-text); }       /* 给定数：深字、可选略加字重观感 */
  .puzzle-cell.user  { color: var(--c-accent); }      /* 玩家填入：用强调色区分（需确认对比度）*/
  ```
  > 注：`.given`/`.user` 为示例类名，执行前须对照 `GameplayController.cs` / UXML 确认实际类名（见 P15 清单），避免凭空造类。
- **验收**：T6 核对给定数与填入数在 Color 规则下视觉可区分；主数字在 9 区域色上均清晰可读。

---

## 🟠 P6 · `font-weight:700` 不生效，但 Apple 观感依赖字重对比

- **位置**：`设计规范` §2 字体表、各处组件规格；`任务拆分` T0 修正点 6
- **问题**：mengyati 单字重，UIToolkit 下 `font-weight:700` / `-unity-font-style:bold` **不产生真粗体**（Font 无粗体字面，UIToolkit 不做合成）。规范已标风险，却仍把"标题 700"当硬规格写进所有组件表，验收靠"假粗体观感"——结果标题与正文无真实字重差，Apple 的 Semibold/Rregular 层次出不来。
- **补丁**：在 §2 字体表"注意"项增加硬性说明，并弱化对 700 的依赖：
  > **修正**：mengyati 单字重，`font-weight:700` 在 UIToolkit 下**不真实生效**。Apple 式层次改用「字号阶梯 + 字色深浅 + 字间距」实现：标题用最大字号 + 最深字色（`#2C2424`）+ 适度 `letter-spacing`；正文/辅助靠字号与色阶拉层次。**若必须真粗体，须换多字重字体——与"不改字体"约束冲突，需 T0 决策**（建议默认不改字体、用字号/色阶替代）。
  并把各处"700"从"必出粗体"改为"最大字号+深字色"（如菜单主标题 42px + `#2C2424`）。
- **验收**：T6 验收去掉"假粗体观感"模糊项，改为"标题靠字号/字色拉开层次，观感达标"。

---

## 🟠 P7 · reduce-motion 只归零 transition，漏了 keyframe 动画

- **位置**：`设计规范` §3.3、§7；`任务拆分` T4
- **问题**：`.landing/.rewinding/.stamping/.celebrating` 是 `animation` 而非 `transition`。`#app-root.reduce-motion * { transition-duration: 0s }` **拦不住它们**，无障碍开关下动画仍在播。
- **补丁**：在 `设计规范` §3.3 与 §7 的 reduce-motion 规则内追加：
  ```css
  #app-root.reduce-motion * {
    transition-duration: 0s;
    animation-name: none;   /* 覆盖 .landing/.rewinding/.stamping/.celebrating */
  }
  ```
- **验收**：开启 reduce-motion 后，所有过渡与关键帧动画（含 landing/rewinding/stamping/celebrating）全部静止。

---

## 🟠 P8 · region 区域色 与 语义色 未做交叉校验

- **位置**：`设计规范` §5.1、§8；`任务拆分` T6
- **问题**：§8 只要求"9 区域色两两可辨"，但 region 0 `#D9A6A6`（灰粉）、region 7 `#C9A6B8`（豆沙紫粉）与强调色 `#D48A8A`、错误色 `#C98080` 色相接近，存在"区域粉 vs 错误红/强调粉"混淆；`mistake` 半透明红叠在粉色 region 上更不明显。
- **补丁**：在 `任务拆分` T6 验收表"9 区域色两两可区分"后加一行：
  > - [ ] 区域色 vs 语义色交叉可辨：region 0/7（粉系）不与 `#D48A8A`(强调)/`#C98080`(错误) 混淆；`mistake` 红在粉色 region 上仍肉眼可辨
  >
  > 若失败：优先把 region 0/7 往冷/中性方向挪一档（如 region 0→灰玫、region 7→灰紫偏蓝），不破坏整体低饱和基调。
- **验收**：T6 截图比对同时覆盖"区域×区域"与"区域×语义"两组。

---

## 🟠 P9 · 12px 次要文字在基底 `#ECD9D9` 上对比度仅 ~4:1

- **位置**：`设计规范` §2、§8；`任务拆分` T6
- **问题**：§8 自己标 `#7A6666`/`#ECD9D9` ≈ 4:1 ⚠ 仅≥14px，但 `.page-summary`/`.menu-subtitle` 等 12px 小字很可能落在基底上 → 实际不达标。
- **补丁**：在 §2 字体表"辅助小字"行加约束：
  > 12px 辅助文字**仅允许在白卡 `#FFFFFF` 上**（`#7A6666` 5.4:1 ✓）。落在基底 `#ECD9D9` 的 `.page-summary`/`.menu-subtitle` 须二选一：① 改用更深的次要色（如 `#5E4E4E`，≈5.8:1）；② 放大到 ≥14px。
- **验收**：T6 抽查基底上的 12px 小字对比度 ≥4.5:1。

---

## 🟡 P10 · `.level-tile` hover 在组件表缺失（与 T2 要求脱节）

- **位置**：`设计规范` §4.3；`任务拆分` T2、§3.3
- **问题**：T2 要求"选关 80 瓦片 hover 上浮"，§3.3 `--t-button` 应用含 tile，但 §4.3 的 level-tile 行无 hover 定义 → T2 执行无据。
- **补丁**：在 §4.3 level-tile 行补充 hover：
  > | hover | 上浮 2px（`translate: 0 -2px`）+ 底边/描边微提亮，duration `var(--t-button)` |
- **验收**：选关 80 瓦片 hover 有轻微上浮反馈。

---

## 🟡 P11 · 主按钮禁用态 两处口径不一

- **位置**：`设计规范` §4.2（"#C9B4B4 底 + 深字"）vs §8（"C9B4B4/#FFFFFF 2.4:1"）
- **问题**：§4.2 描述为"高对比深字"，§8 描述为"弱对比禁用可接受"，对"禁用该长什么样"不一致。
- **补丁**：二选一并同步两处。建议统一为弱对比禁用感：
  > 主按钮禁用：底 `#C9B4B4` + 字 `#8A7777`（明确"不可点"）；或统一为高对比（深字）。两文档同一表述。
- **验收**：§4.2 与 §8 禁用态描述一致。

---

## 🟡 P12 · 完全缺失 `:focus` / `:focus-visible` 焦点态

- **位置**：`设计规范` §4（建议新增 §4.5）；`任务拆分` T6
- **问题**：PC 桌面 + 纯鼠标虽以 hover 为主，但键盘 Tab 走按钮/开关/chip/瓦片是 Apple HIG 与可访问性硬要求，规范无任何焦点态。
- **补丁**：新增 §4.5 焦点态：
  ```css
  .primary-button:focus-visible,
  .menu-button:focus-visible,
  .control:focus-visible,
  .language-chip:focus-visible,
  .level-tile:focus-visible {
    outline: 2px solid var(--c-accent);
    outline-offset: 2px;
  }
  ```
  并在 T6 验收表加"键盘 Tab 焦点态可见"。
- **验收**：Tab 键遍历主要可交互元素时有可见焦点提示。

---

## 🟡 P13 · 多语言字形覆盖风险（mengyati 仅中文）

- **位置**：`设计规范` §2
- **问题**：mengyati 是中文装饰体，语言 chip 支持多语言时拉丁/其他文字可能缺字形（豆腐块）；旧版 UIToolkit 无自动字体回退。
- **补丁**：在 §2 字体表"注意"项追加：
  > 多语言字形：mengyati 仅含中文字形，非中文字串需字体回退。确认当前 Unity 版本是否支持 `-unity-font-definition` 回退列表；若不支持且需多语言，须引入回退字体或限制语言 chip 可选范围。
- **验收**：开启非中文语言时 UI 无缺字形（豆腐块）。

---

## 🟡 P14 · 现有 keyframe 动画未登记（T4 重写易静默破坏）

- **位置**：`设计规范` §3.3、§4.4；`任务拆分` T4
- **问题**：`.landing/.rewinding/.stamping/.celebrating` 在规范里只有"保留现有"，未登记 duration/easing/触发条件；T4 若改时长 token 或类名可能破坏。
- **补丁**：在 T4 §动作 增加"现有动画登记表"：
  | 动画 | 触发条件 | 时长 | easing | 是否依赖将被改写的 token/类名 |
  |---|---|---|---|---|
  | `.landing` | 进入菜单 | （查现有） | （查现有） | 否/是 |
  | `.rewinding` | 撤销/回放 | … | … | … |
  | `.stamping` | 落子/盖章 | … | … | … |
  | `.celebrating` | 完成 | … | … | … |
  > 执行前从现有 USS/C# 补全上表，T4 改写时同步更新。
- **验收**：T4 完成后 4 个动画语义与现有一致，无静默失效。

---

## 🟡 P15 · 缺统一"动态类名 inventory 总表"（T6 核对易漏）

- **位置**：`设计规范` §5；`任务拆分` T3、T6
- **问题**：动态类名散落 T3 与各节，T6 验收易漏。
- **补丁**：在 `设计规范` §5 或 `任务拆分` T6 增加总表：
  | 类名 | 来源 | 用途 | 样式状态 |
  |---|---|---|---|
  | `puzzle-cell` | GameplayController | 盘面格 | ✅ 已规划 |
  | `cell-region-0~8` | GameplayController | 区域色 | ✅ 已规划 |
  | `level-tile`(+number/size/state) | LevelSelectController | 选关瓦片 | ✅ 已规划 |
  | `cell-mark` | — | 标记数字 | ✅ |
  | `is-cat` / `is-automarked` | — | 猫/自动标记 | ✅ |
  | `mistake` / `hint-target` | — | 错误/提示反馈 | ✅ |
  | `given` / `user`（**待确认实际类名**） | — | 给定数/填入数 | ⚠ P5 补 |
  > 执行前对照 `GameplayController.cs` 补全"待确认"项，作为 T6 核对基准。
- **验收**：T6 逐类名核对无遗漏。

---

## 🟢 P16 · 风格命名与 Apple 实际观感错位（取向建议）

- **位置**：`设计规范` §1、背景；`任务拆分` §一
- **问题**：色板（粉米 + 豆沙）实际更接近奶油/莫兰迪系，与 Apple 常见中性冷灰 + 克制系统色有距离；评审可能预期"标准 Apple"而失望。
- **补丁**（非错误，按需）：文档标题/背景把措辞从"Apple 简约风"调整为"奶油/莫兰迪暖米风（Apple 灵感）"，或保留但加一句"非标准 Apple 系统色，为项目定制暖米调"，避免预期错位。
- **验收**：内部对风格定位达成共识。

---

## 执行建议（顺序）
1. **先决策 P1**（面板淡入去留）——影响 T4 验收口径。
2. **🔴 直接改文档**：P2（transition 写法）、P3（translate/scale）、P4（补 `--r-pill`）——纯文本修正，可立即并入规范。
3. **🟠 落地**：P5（cell 数字 + given/user，需先确认类名）、P6（字体层次策略）、P7（reduce-motion 加 animation-name）、P8（交叉可辨）、P9（基底小字对比度）。
4. **🟡 补规格**：P10–P15 并入规范对应章节与 T6 验收表。
5. **🟢 可选**：P16 命名对齐。
