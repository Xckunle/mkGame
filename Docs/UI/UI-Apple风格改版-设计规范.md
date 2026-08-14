# UI 奶油/莫兰迪暖米风（Apple 灵感）· 设计规范（T0 交付）

> 版本：2026-08-14（v1.1，合并补丁清单 P1~P16）
> 状态：**定稿**（作为 T1~T6 的设计输入）
> 目标：`Assets/Resources/UI/`（SudokuRoot.uxml + 4 USS）
> 关联：`UI-Apple风格改版-任务拆分.md`（执行拆分）、`Unity-PC-Refactor-Plan.md`（PC 桌面定位）
> 命名说明：本项目非标准 Apple 系统色，为**项目定制暖米调**，采用"奶油/莫兰迪暖米风（Apple 灵感）"描述更诚实准确
> 本文档固化用户方案 + 已讨论修正项 + 补丁清单合并结果，任何组件/颜色以本文档为准。

---

## 1. 色彩系统

### 1.1 基础色板

| token | 值 | 用途 | 修正说明 |
|---|---|---|---|
| `--c-page` | `#F8F2F2` | 页面外层背景（最浅） | — |
| `--c-base` | `#ECD9D9` | 主内容区基底（暖米） | — |
| `--c-card` | `#FFFFFF` | 卡片/面板背景 | — |
| `--c-text` | `#2C2424` | 正文/标题（深暖灰，禁用纯黑） | — |
| `--c-text-2` | `#7A6666` | 次要文字/说明/提示 | **修正**：原 `#8A7777` 对比度 4.2:1 < 4.5，加深到 `#7A6666`（≈5.4:1） |
| `--c-accent` | `#D48A8A` | 强调色（按钮底/图标/选中/文字按钮） | — |
| `--c-accent-hover` | `#E09999` | 强调 hover（变浅） | — |
| `--c-accent-press` | `#C07878` | 强调按下（变深） | — |
| `--c-divider` | `#E9D4D4` | 分割线（极淡，弱分割） | — |
| `--c-disabled` | `#C9B4B4` | 禁用态 | — |

### 1.2 语义色（补充，方案未给）

| token | 值 | 用途 |
|---|---|---|
| `--c-success` | `#9CB89C`（低饱和绿） | 关卡完成 `done`、正确反馈 |
| `--c-error` | `#C98080`（低饱和红） | 错误放置 `mistake`、危险按钮 |
| `--c-hint` | `#E0C090`（柔和琥珀） | 提示高亮 `hint-target` |

> 语义色统一走低饱和路线，与米底相容；红/绿饱和度过高会破坏整体克制感。
> **交叉混淆约束（P8）**：区域色 region0/7（灰粉/豆沙紫粉）与强调 `#D48A8A`、错误 `#C98080` 色相相近，落地后 T6 必须做"区域色 × 语义色"交叉截图核验；若混淆，优先把 region0 往灰玫、region7 往灰紫偏蓝方向各偏移一档（见 §5.1）。

### 1.3 主按钮文字方案（关键修正）

原方案 `#D48A8A` 底 + 白字对比度 **≈2.7:1**（不达标）。

**定案：浅豆沙底 + 深字 `#2C2424`**（对比度 ≈5.6:1 ✓），符合 Apple 浅色按钮惯例。

| 组合 | 对比度 | 结论 |
|---|---|---|
| `#D48A8A` 底 + 白字 | 2.7:1 | ✗ 禁用（仅可用于大图标装饰） |
| `#D48A8A` 底 + `#2C2424` 字 | 5.6:1 | ✓ 主按钮实底 |
| `#FFFFFF` 上 `#7A6666` | 5.4:1 | ✓ 辅助文字 |
| `#FFFFFF` 上 `#2C2424` | ~14:1 | ✓ 正文 |
| `#ECD9D9` 上 `#2C2424` | ~10:1 | ✓ 标题 |
| `#FFFFFF` 上 `#D48A8A` | 3.6:1 | 仅限 ≥18px 大字号/图标文字按钮 |
| `#FFFFFF` 上 `#C9B4B4` | 2.4:1 | 禁用态可接受 |
| `#C9B4B4` 底 + `#8A7777` 字 | ~2.3:1 | 主/次按钮**禁用态统一**（P11） |

---

## 2. 字体系统

| 层级 | 字号 | 字重 | 色 | 场景 |
|---|---|---|---|---|
| 大标题 | 22px | 700 | `#2C2424` | 页面标题、菜单标题（菜单主标题可 36~42px 装饰） |
| 次级标题 | 17px | 400 | `#2C2424` | 区块标题 |
| 正文 | 14px | 400 | `#2C2424` | 正文、按钮、说明 |
| 辅助小字 | 12px | 400 | `#7A6666` | 描述、提示、摘要、时间 |

**注意（P6）**：

- 字体族沿用 `mengyati`（`Assets/Art/Fonts/mengyati.ttf`，已接入 USS `:root`），**不换字体**
- mengyati 为单字重字体，UIToolkit/TextCore **不合成真粗体**，`font-weight:700` 会被 clamp（不会更粗，只按原字面渲染；观感粗细来自萌雅体本身的圆胖字面）。因此 **Apple 式文字层次改用「字号阶梯 + 字色深浅 + 字间距」实现**：标题=最大字号+最深字色+适度 `letter-spacing`；正文/辅助靠字号与色阶（`#2C2424`→`#7A6666`）拉层次。落地后按观感整体上调一档
- 全界面统一 `-unity-font` 继承，不要逐元素重设字体
- **多语言字形回退（P13）**：mengyati 仅含中文字形，非中文字符串走 Unity glyph fallback（TextSettings 回退到默认字体，表现为**风格不一致**而非豆腐块）。语言切换后需抽查拉丁字形观感；若违和，为英文/数字引入匹配的 round sans 回退字体（不改变中文主字体）

---

## 3. 圆角 / 阴影 / 动效 tokens

### 3.1 圆角

| token | 值 | 用途 |
|---|---|---|
| `--r-card` | 12px | 卡片（ranking/settings/howto/dialog 内卡） |
| `--r-button` | 8px | 主/次按钮、control、rule、chip |
| `--r-cell` | 6px | 盘面 9×9 格子（格多，圆角大显碎） |
| `--r-pill` | 999px | 状态胶囊、导航圆钮 |

### 3.2 阴影

| token | 值 | 用途 |
|---|---|---|
| `--s-card` | `0 2px 8px rgba(44,36,36,0.06)` | 卡片默认（柔和浅） |
| `--s-card-hover` | `0 6px 16px rgba(44,36,36,0.12)` | 卡片 hover |
| `--s-dialog` | `0 16px 45px rgba(44,36,36,0.20)` | 对话框 |

**性能约束**：`level-tile`（80 个）**不用阴影**，靠白底+状态色区分；仅大卡片（guide-card、dialog-card）用 shadow。

### 3.3 动效时长（USS 逐属性 transition，禁 `all`）

| token | 时长 | 应用 |
|---|---|---|
| `--t-button` | 150ms | 按钮/control/rule/chip/tile 的 bg/color/translate/scale/box-shadow |
| `--t-card` | 250ms | 卡片 hover 上浮 4px + 阴影加深 |
| `--t-panel` | 250ms | 面板显隐 opacity 0→1（**见 P1 决策，不启用**） |
| `--t-cell` | 140ms | 盘面格 |
| `--t-feedback` | 500ms | mistake / hint 高亮消退 |
| reduce-motion | 0s | `#app-root.reduce-motion *` 全部归零 |

缓动统一 `ease-out`。

**P1 决策（面板显隐）**：屏幕切换由 C# `DisplayStyle.Flex/None` 控制（`SudokuApp.cs:119`），`display:none↔flex` 瞬间 opacity 过渡**不触发**。**决策：放弃面板淡入**，只保留交互动效（hover/active/反馈），符合 Apple 克制动效；`--t-panel` 保留 token 但**不在 USS 中为屏幕切换写 opacity 过渡**。`dialog-overlay` 同理（C# 直接 display 切换），现有 `.dialog-overlay.closing` 残留类随 T4 一并清理。

**P7 防御补丁（reduce-motion）**：现有项目**无 `@keyframes`**（全 USS 已核实，`.landing/.rewinding/.stamping/.celebrating` 均为 transition 实现），但为防未来引入关键帧动画，`reduce-motion` 规则追加 `animation-name: none;` 作为防御。

**P14 现有动画登记表（T4 重写依据，参数查自现有 `SudokuMotion.uss`）**：

| 动画类 | 触发 | 现时长 | 属性 | 说明 |
|---|---|---|---|---|
| `.landing` | 盘面生成 | 320ms | transform, background-color | 淡入上浮 |
| `.rewinding` | 撤销 | 200ms | opacity → 0 | 淡出 |
| `.stamping` | 落子 | 200ms | `.cell-mark` transform/opacity | 盖章 |
| `.celebrating` | 通关 | 500ms | `.is-cat` transform | 猫咪庆祝 |

> 以上均为 transition 实现（无 keyframes），T4 重写时保留语义、套用新 tokens。

---

## 4. 组件视觉规格

### 4.1 卡片 Card

```
背景 #FFFFFF / 圆角 12px / padding 16px / 无实体边框（靠阴影分层）
默认：box-shadow: var(--s-card)
hover：translate: 0 -4px + box-shadow: var(--s-card-hover)
active：scale: 0.97
transition-property: background-color, translate, scale, box-shadow;
transition-duration: var(--t-card);
transition-timing-function: ease-out;
```

> **P3（transform 写法）**：hover 位移与 active 缩放**必须用独立属性 `translate` / `scale`**（不要都写 `transform`），否则同属性互相覆盖、无法叠加；并避免与面板 transform 动画冲突。USS 写 longhand，禁 `transition: all`（P2）。

### 4.2 按钮 Button（4 级体系）

| 级别 | 类名 | 常态 | hover | active | 禁用 |
|---|---|---|---|---|---|
| 主按钮 | `.primary-button` | 底 `#D48A8A`、字 `#2C2424`、圆角 8、padding 10px 20px | 底 `#E09999` | `scale(0.97)` + 底 `#C07878` | 底 `#C9B4B4` + 字 `#8A7777` |
| 次按钮 | `.menu-button` | 透明底、1px `#D48A8A` 描边、字 `#D48A8A`、圆角 8 | 底 `rgba(212,138,138,0.08)` | `scale(0.97)` | 描边/字 `#C9B4B4` + 底透明 |
| 文字按钮 | `.ghost-button` | 无底无框、字 `#D48A8A` | 字色 `#C07878` + `scale(1.02)`（微放大） | `scale(0.97)` | 字 `#C9B4B4` |
| 危险 | `.danger-button` | 底 `rgba(201,128,128,0.12)`、字 `#C98080` | 底 `rgba(201,128,128,0.22)` | `scale(0.97)` | opacity 0.4 |

**禁用态口径统一（P11）**：所有按钮禁用一律"低对比灰"，禁用时不响应 hover/active（`:disabled` 覆盖 hover）。主按钮禁用 = 底 `#C9B4B4` + 字 `#8A7777`；次按钮 = 描边/字 `#C9B4B4`。

通用：`transition-property: background-color, color, scale; transition-duration: var(--t-button); transition-timing-function: ease-out`。圆角 8px，主按钮高度 ≥ 44px（热区）。

### 4.3 状态组件

| 组件 | 常态 | 选中/激活 | 完成 | 锁定/禁用 |
|---|---|---|---|---|
| `.level-tile` | 白底、圆角 12、无阴影 | `current`：底 `#D48A8A` 字 `#2C2424`（实底） | `done`：底 `rgba(156,184,156,0.25)` 字 `#6E8B6E` + ✓ 标 | `locked`：底 `#F0E4E4` 字 `#C9B4B4` |
| `.level-tile:hover`（P10） | 上浮 2px + 底微提亮 `#FDF8F8`（`translate: 0 -2px`） | 同左 | 同左 | 不响应 hover |
| `.rule` | 白底浅边、字 `#7A6666` | `active`：底 `#D48A8A` 字 `#2C2424` | — | — |
| `.control` | 白底、1px `#E9D4D4` 描边、字 `#2C2424` | `active`：底 `#D48A8A` 字 `#2C2424` | — | `.disabled`：opacity 0.4 |
| `.language-chip` | 底 `#F0E4E4`、字 `#7A6666` | `selected`：底 `#D48A8A` 字 `#2C2424` | — | — |
| `.settings-toggle` | 关：灰 `#C9B4B4` | 开：豆沙 `#D48A8A` | — | — |
| `.status-pill` | 白底、圆角 pill、1px `#E9D4D4` | — | — | — |
| `.fish` | 未获 opacity 0.3 | `.active` opacity 1 | — | — |
| `.guide-card` | 白底、圆角 12、`--s-card` 阴影 | hover 上浮 | — | — |
| `.ranking-row` | 白底、圆角 12、行距分隔 | hover 上浮（或底 `#F8F2F2`） | — | — |

### 4.4 对话框

- `.dialog-overlay`：遮罩 `rgba(44,36,36,0.40)`，居中
- `.dialog-card`：白底、圆角 20、`--s-dialog` 阴影、padding 22px
- 标题 17px/700 `#2C2424`；正文 14px `#7A6666`；按钮沿用 4 级体系

### 4.5 焦点态（PC 键盘可达性，P12）

| 组件 | 焦点态 |
|---|---|
| 所有可交互元素 | `:focus-visible`：`outline: 2px solid var(--c-accent); outline-offset: 2px;` |

> UIToolkit 运行时在 PC 支持 `:focus-visible`（Tab 键导航）。所有按钮/control/rule/chip/tile 统一补焦点态，不改变 hover 视觉（`.focus-visible` 与 `:hover` 独立叠加）。

---

## 5. 玩法视觉（核心约束）

### 5.1 区域 9 色（莫兰迪低饱和系）

盘面 `cell-region-0~8` 是**玩法核心**（Color 规则），改版后仍须两两可区分：

| region | 值 | 描述 |
|---|---|---|
| 0 | `#D9A6A6` | 灰粉 |
| 1 | `#D9C0A0` | 灰杏 |
| 2 | `#C2B7A0` | 灰橄榄 |
| 3 | `#A8B8A0` | 灰绿 |
| 4 | `#9FB6B8` | 灰青 |
| 5 | `#A3A8C9` | 灰蓝 |
| 6 | `#C0A3C9` | 灰紫 |
| 7 | `#C9A6B8` | 豆沙紫粉 |
| 8 | `#B8A8A8` | 灰棕 |

> 落地后必须做两组核验（T6）：(1) **9 色两两可辨**；(2) **区域色 × 语义色交叉不混淆**（region0/7 vs 强调 `#D48A8A` / 错误 `#C98080`，P8）。若任一失败：仅微调明度/色相，优先把 region0 往灰玫、region7 往灰紫偏蓝偏移一档；不破坏整体低饱和基调。

### 5.2 盘面与反馈

- `.puzzle-board`：白底、圆角 12、1px `#E9D4D4` 边框（格多需靠边框/间距分隔）、padding 8px
- `.puzzle-cell`：圆角 6；hover 提亮（bg 微变）；`:active` `scale(0.97)`
- **`.cell-mark` 定色（P5）**：`#7A6666`（深灰，易读）。**本玩法无数字填充**——C# 只生成 `puzzle-cell / cell-region-{0..8} / cell-mark / cell-cat / is-cat / is-marked / is-automarked`（已核实 `GameplayController.cs:442-545`），**不存在 given/user/fixed 类，无需"给定数 vs 填入数"区分**；`.cell-mark` 为标记 glyph（MarkGlyph），`.cell-cat` 为猫 glyph（CatGlyph）
- `.is-cat`：格底 `#FFFFFF` + 猫字符
- `.mistake`：底 `rgba(201,128,128,0.25)`，500ms 消退
- `.hint-target`：底 `rgba(224,192,144,0.45)`（柔和琥珀），500ms 消退
- `.is-automarked`：opacity 0.55

---

## 6. 布局（PC 桌面适配）

- **基准**：1920×1080，支持窗口缩放（1280×720 等）；不接移动端
- **结构**：`.game-app` 外层米底 `#F8F2F2`，内容区最大 1280px 横向居中；游戏壳 `.game-shell` 内容区 `#ECD9D9`、保持竖屏列宽（推荐 480~560px）居中——**不做 260px 左右分栏**（本游戏为单列流程：菜单→选关→对局→排行/设置，侧边栏不适用，属方案中不采纳项）
- **大留白**：壳内 padding 24~32px；区块间距 12~18px
- 7 个 screen 的显隐逻辑、`dialog-overlay` 默认隐藏均不变（由 C# `DisplayStyle` 控制，见 P1 决策）

---

## 7. USS 变量命名约定

`:root` 统一定义，`var()` 引用；禁止散落硬编码（玩法区域色除外）：

```
:root {
    --c-page: #F8F2F2;
    --c-base: #ECD9D9;
    --c-card: #FFFFFF;
    --c-text: #2C2424;
    --c-text-2: #7A6666;
    --c-accent: #D48A8A;
    --c-accent-hover: #E09999;
    --c-accent-press: #C07878;
    --c-divider: #E9D4D4;
    --c-disabled: #C9B4B4;
    --c-success: #9CB89C;
    --c-error: #C98080;
    --c-hint: #E0C090;

    --r-card: 12px;
    --r-button: 8px;
    --r-cell: 6px;
    --r-pill: 999px;

    --s-card: 0 2px 8px rgba(44,36,36,0.06);
    --s-card-hover: 0 6px 16px rgba(44,36,36,0.12);
    --s-dialog: 0 16px 45px rgba(44,36,36,0.20);

    --t-button: 150ms;
    --t-card: 250ms;
    --t-panel: 250ms;
    --t-cell: 140ms;
    --t-feedback: 500ms;
}
```

> P4：`--r-pill` 已在 §3.1 定义并被 §4.3 引用，**必须在 `:root` 中补上**（v1 曾遗漏）。

---

## 8. 对比度核验表（T6 抽查依据）

| 前景 | 背景 | 对比度 | 用途判定 |
|---|---|---|---|
| `#2C2424` | `#FFFFFF` | ~14:1 | ✓ 正文 |
| `#2C2424` | `#ECD9D9` | ~10:1 | ✓ 标题 |
| `#2C2424` | `#D48A8A` | ~5.6:1 | ✓ 主按钮字 / current/active 实底 |
| `#7A6666` | `#FFFFFF` | ~5.4:1 | ✓ 辅助小字（白卡上） |
| `#7A6666` | `#ECD9D9` | ~4:1 | ⚠ **仅限 ≥14px**；12px 辅助小字落基底须改用深一档 |
| `#D48A8A` | `#FFFFFF` | ~3.6:1 | ⚠ 仅限 ≥18px 大字号文字按钮/图标 |
| `#C9B4B4` | `#FFFFFF` | ~2.4:1 | 禁用态可接受 |
| `#8A7777` | `#C9B4B4` | ~2.3:1 | 禁用按钮字（禁用态可接受） |
| `#FFFFFF` | `#D48A8A` | ~2.7:1 | ✗ **禁用**（原方案主按钮，已弃） |

**P9 基底小字规则**：`.page-summary`、`.menu-subtitle` 等 12px 辅助字落在基底 `#ECD9D9` 上（≈4:1 不达标），落地时二选一：(a) 加深为 `#5E4E4E`（≈5.8:1）或 (b) 放大至 ≥14px；不得以 12px `#7A6666` 直接落基底。

---

## 9. 待定项（不阻塞，落地时取值）

| 项 | 说明 | 默认 |
|---|---|---|
| 游戏壳列宽 | 480 还是 560px（1920 基准） | 560px，按截图观感定 |
| `.ranking-row` hover | 上浮 vs 仅底色变化 | 上浮 2px + 底 `#F8F2F2` |
| 菜单主标题字号 | 42px（现状）保留否 | 保留 42px 装饰性，颜色改 `#2C2424` |
| 面板淡入 | 是否做转场 | **已决策：不做**（P1-a，见 §3.3） |

---

## 10. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-08-14 | v1 定稿：色彩/字体/圆角阴影动效/组件矩阵/玩法色/布局/变量/对比度核验全量补齐，修正方案硬伤（对比度、玩法色、transition、hover 定位） |
| 2026-08-14 | v1.1 合并补丁清单 P1~P16：P1 面板淡入放弃（a 方案）、P2 transition 全 longhand、P3 独立 translate/scale、P4 补 --r-pill、P5 无 given/user 玩法、P6 字号+字色+字距替代字重、P7 reduce-motion 防 keyframes、P8 区域×语义交叉核验、P9 基底小字规则、P10 level-tile hover、P11 禁用态口径统一、P12 :focus-visible 焦点态、P13 多语言 glyph 回退、P14 动画登记表、P15 动态类名总表（见任务拆分 §P15 附录）、P16 命名措辞 |
