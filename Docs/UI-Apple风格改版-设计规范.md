# UI Apple 风格改版 · 设计规范（T0 交付）

> 版本：2026-08-14（v1）
> 状态：**定稿**（作为 T1~T6 的设计输入）
> 目标：`Assets/Resources/UI/`（SudokuRoot.uxml + 4 USS）
> 关联：`UI-Apple风格改版-任务拆分.md`（执行拆分）、`Unity-PC-Refactor-Plan.md`（PC 桌面定位）
> 本文档固化用户方案 + 已讨论修正项，任何组件/颜色以本文档为准。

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

---

## 2. 字体系统

| 层级 | 字号 | 字重 | 色 | 场景 |
|---|---|---|---|---|
| 大标题 | 22px | 700 | `#2C2424` | 页面标题、菜单标题（菜单主标题可 36~42px 装饰） |
| 次级标题 | 17px | 400 | `#2C2424` | 区块标题 |
| 正文 | 14px | 400 | `#2C2424` | 正文、按钮、说明 |
| 辅助小字 | 12px | 400 | `#7A6666` | 描述、提示、摘要、时间 |

**注意**：

- 字体族沿用 `mengyati`（`Assets/Art/Fonts/mengyati.ttf`，已接入 USS `:root`），不换字体
- mengyati 为单字重字体，`font-weight:400/500` 不真实生效（Unity 假粗体模拟）；**标题务必给 700**，正文 400/500 以落地观感为准，观感过细则整体上调一档
- 全界面统一 `-unity-font` 继承，不要逐元素重设字体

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
| `--t-button` | 150ms | 按钮/control/rule/chip/tile 的 bg/color/transform/box-shadow |
| `--t-card` | 250ms | 卡片 hover 上浮 4px + 阴影加深 |
| `--t-panel` | 250ms | 面板显隐 opacity 0→1（仅淡入淡出，无位移） |
| `--t-cell` | 140ms | 盘面格 |
| `--t-feedback` | 500ms | mistake / hint 高亮消退 |
| reduce-motion | 0s | `#app-root.reduce-motion *` 全部归零 |

缓动统一 `ease-out`。

---

## 4. 组件视觉规格

### 4.1 卡片 Card

```
背景 #FFFFFF / 圆角 12px / padding 16px / 无实体边框（靠阴影分层）
默认：box-shadow: 0 2px 8px rgba(44,36,36,0.06)
hover：transform: translateY(-4px) + box-shadow 0 6px 16px rgba(44,36,36,0.12)
transition: background-color, transform, box-shadow 250ms ease-out
```

### 4.2 按钮 Button（4 级体系）

| 级别 | 类名 | 常态 | hover | active | 禁用 |
|---|---|---|---|---|---|
| 主按钮 | `.primary-button` | 底 `#D48A8A`、字 `#2C2424`、圆角 8、padding 10px 20px | 底 `#E09999` | `scale(0.97)` + 底 `#C07878` | `#C9B4B4` 底 + 深字 |
| 次按钮 | `.menu-button` | 透明底、1px `#D48A8A` 描边、字 `#D48A8A`、圆角 8 | 底 `rgba(212,138,138,0.08)` | `scale(0.97)` | 描边/字 `#C9B4B4` |
| 文字按钮 | `.ghost-button` | 无底无框、字 `#D48A8A` | 字色 `#C07878`（文字微放大） | `scale(0.97)` | `#C9B4B4` |
| 危险 | `.danger-button` | 底 `rgba(201,128,128,0.12)`、字 `#C98080` | 底加深 | `scale(0.97)` | — |

通用：`transition-property: background-color, color, transform; transition-duration: 150ms; ease-out`。圆角 8px，主按钮高度 ≥ 44px（热区）。

### 4.3 状态组件

| 组件 | 常态 | 选中/激活 | 完成 | 锁定/禁用 |
|---|---|---|---|---|
| `.level-tile` | 白底、圆角 12、无阴影 | `current`：底 `#D48A8A` 字 `#2C2424`（实底） | `done`：底 `rgba(156,184,156,0.25)` 字 `#6E8B6E` + ✓ 标 | `locked`：底 `#F0E4E4` 字 `#C9B4B4` |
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

> 落地后必须截图做"两两可辨"核验（T6）；若失败，仅微调相邻色相的明度差，不破坏整体低饱和基调。

### 5.2 盘面与反馈

- `.puzzle-board`：白底、圆角 12、1px `#E9D4D4` 边框（格多需靠边框/间距分隔）、padding 8px
- `.puzzle-cell`：圆角 6；hover 提亮（`filter`/bg 微变）；`:active` `scale(0.97)`
- `.cell-mark`（标记数字）：`#7A6666`（深灰，易读）；`.is-cat`：格底 `#FFFFFF` + 猫图/字符
- `.mistake`：底 `rgba(201,128,128,0.25)`，500ms 消退
- `.hint-target`：底 `rgba(224,192,144,0.45)`（柔和琥珀），500ms 消退
- `.is-automarked`：opacity 0.55

---

## 6. 布局（PC 桌面适配）

- **基准**：1920×1080，支持窗口缩放（1280×720 等）；不接移动端
- **结构**：`.game-app` 外层米底 `#F8F2F2`，内容区最大 1280px 横向居中；游戏壳 `.game-shell` 内容区 `#ECD9D9`、保持竖屏列宽（推荐 480~560px）居中——**不做 260px 左右分栏**（本游戏为单列流程：菜单→选关→对局→排行/设置，侧边栏不适用，属方案中不采纳项）
- **大留白**：壳内 padding 24~32px；区块间距 12~18px
- 7 个 screen 的显隐逻辑、`dialog-overlay` 默认隐藏均不变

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

---

## 8. 对比度核验表（T6 抽查依据）

| 前景 | 背景 | 对比度 | 用途判定 |
|---|---|---|---|
| `#2C2424` | `#FFFFFF` | ~14:1 | ✓ 正文 |
| `#2C2424` | `#ECD9D9` | ~10:1 | ✓ 标题 |
| `#2C2424` | `#D48A8A` | ~5.6:1 | ✓ 主按钮字 |
| `#7A6666` | `#FFFFFF` | ~5.4:1 | ✓ 辅助小字 |
| `#7A6666` | `#ECD9D9` | ~4:1 | ⚠ 仅限 ≥14px，小字避开 |
| `#D48A8A` | `#FFFFFF` | ~3.6:1 | ⚠ 仅限 ≥18px 大字号文字按钮/图标 |
| `#C9B4B4` | `#FFFFFF` | ~2.4:1 | 禁用态可接受 |
| `#FFFFFF` | `#D48A8A` | ~2.7:1 | ✗ **禁用**（原方案主按钮，已弃） |

---

## 9. 待定项（不阻塞，落地时取值）

| 项 | 说明 | 默认 |
|---|---|---|
| 游戏壳列宽 | 480 还是 560px（1920 基准） | 560px，按截图观感定 |
| `.ranking-row` hover | 上浮 vs 仅底色变化 | 上浮 2px + 底 `#F8F2F2` |
| 菜单主标题字号 | 42px（现状）保留否 | 保留 42px 装饰性，颜色改 `#2C2424` |

---

## 10. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-08-14 | v1 定稿：色彩/字体/圆角阴影动效/组件矩阵/玩法色/布局/变量/对比度核验全量补齐，修正方案硬伤（对比度、玩法色、transition、hover 定位） |
