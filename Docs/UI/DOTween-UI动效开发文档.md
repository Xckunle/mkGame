# MimoDoku · DOTween UI 动效开发文档

> 版本：2026-08-18（v2 已实现，已验收）
> 状态：**已交付**（全部 4 层已实现并通过 Unity 编译 + Play 验收；按钮按压 4.2 为可选项，未实现）
> 关联：`UI-Apple风格改版-设计规范.md`（§3.3 动效 tokens、§6 布局）、`UI-Apple风格改版-任务拆分.md`（T4 动效层）、`Unity-PC-待决策清单.md`（D2 视觉反馈开关）
> 目标：在已定稿的 UI Toolkit 表现层之上，用 DOTween（`DOTweenModuleUIToolkit`）补齐**USS transition 无法实现**的动效节点（屏幕转场、对话框、盘面生成/盖章/通关）。

---

## 0. 背景与定位

### 0.1 为什么需要 DOTween
`SudokuMotion.uss`（T4 动效层）已定义全部 **USS transition**（hover 上浮、`:active` 缩放、卡片淡入等），这些是 CSS 过渡，**与 DOTween 互不冲突、互不重叠**。

但以下动效 **USS transition 做不到**，必须由 C# 驱动，这正是 DOTween 的用武之地：
- **屏幕转场**：`SudokuApp.ShowScreen` 用 `display:none/flex` 硬切换，USS 对 `display` 变化不触发过渡。
- **对话框进出场**：`.dialog-overlay/.dialog-card` 显隐由 C# 控制，规范 §3.3 注明"面板显隐 opacity 0→1（仅淡入，无位移）"——但对话框需要更明确的弹出感。
- **盘面时序动效**：`.landing`（逐格 stagger 淡入上浮）、`.stamping`（盖章弹性放大）、`.celebrating`（通关波浪跳动）在 USS 注释中明确标注"**由 C# 接线**"。

DOTween 已随插件导入，且包含 `Modules/DOTweenModuleUIToolkit.cs`，提供 `VisualElement` 扩展：
`DOMove / DOMoveX / DOMoveY / DOScale / DORotate` 等，专门针对 UI Toolkit 的 `style.translate / style.scale`。

> **重要实现修正（实测）**：该模块**不含** `VisualElement` 版 `DOFade` 与 `DOKill` 扩展——`DOFade` 会被错误解析到 `DOTweenModuleAudio` 的 `AudioSource` 重载。因此淡入淡出实际用 `DOTween.To(() => style.opacity.value, x => style.opacity = x, end, dur)` 直写，Kill 用静态 `DOTween.Kill(target)`。本文档后续 `DOFade` 描述均指此实现。

### 0.2 与原"不改 C#"约束的关系（重要）
`UI-Apple风格改版-任务拆分.md` 约束 #1 规定"**不改 C# / 逻辑零改动**"。本文档方案**不修改任何现有 `*Controller.cs` 的业务逻辑**，而是：

- **新增** 一个独立动效模块 `Assets/Scripts/UI/UIAnim.cs`（工具类，纯静态方法）。
- 仅在必要处做**最小侵入式调用**（给 `SudokuApp.ShowScreen` 加转场、给对话框控制器加弹出），**不改动现有方法签名与业务分支**。
- 动效模块内部**统一读取 `SudokuApp.ReducedMotion`**，保证 reduce-motion 机制（约束 #3）完整保留。

> 即：这是对 T4 动效层的 **C# 侧补完**，不是对改版任务的推翻。

---

## 1. 技术前提与宏校验

### 1.1 编译宏（已实现，含踩坑记录）
`DOTweenModuleUIToolkit.cs` 顶部有：
```csharp
#if DOTWEEN_UITOOLKIT && UNITY_2021_3_OR_NEWER
```
- 该宏**未随导入自动添加**（实测 `ProjectSettings` 初始为空）。缺失时 UI Toolkit 模块被整文件剔除，编译报错"找不到 DOMove"。
- **最终启用方式**：在 `ProjectSettings.asset` 的 `scriptingDefineSymbols` 写入。单写 Standalone(`1:`) 对"非当前激活平台"不生效，故实测**跨平台全写**才稳定：
  ```
  scriptingDefineSymbols: { 1: DOTWEEN_UITOOLKIT, 2: ..., 7: ..., 9: ..., 14: ... }
  ```
  （覆盖 Standalone/iOS/Android/UWP/WebGL 等常见 BuildTargetGroup；当前项目已写入全平台值。）
- **备选/推荐**：在 Unity 打开 `Tools → DEMIgiant → DOTween Utility Panel → Setup`，由 DOTween 官方流程写所有平台并触发重编译，最可靠。
- 改完 `ProjectSettings.asset` 后需让编辑器重编译（`Ctrl+Shift+R` 或切回 Unity 窗口触发导入）。

### 1.2 动画目标属性约定
USS 用 `style.translate`（Translate）、`style.scale`（Scale）、`style.opacity` 驱动动画。DOTween 的 `DOMove/DOScale/DOFade` 正是改写这些属性，与 USS transition 写同一套属性——**因此二者不得对同一元素同时施加冲突动画**（见 §4 冲突规避）。

---

## 2. 动效分级方案

动效分 4 层。建议**先交付第 1+2 层（最显眼、接口已在 USS 留好），第 3+4 层留好接口后续补**。下方给出全量规格，执行可裁剪。

### 第 1 层：屏幕转场（核心，DOTween 接管）
**改造点**：`SudokuApp.ShowScreen(string screenName)`。

**行为**（推荐"右侧滑入"方向，待确认）：
1. 旧屏：`display` 保持 Flex，先 `DOTween.To` 直写 `opacity 1→0`（220ms）+ `DOMoveX(0→-24px)`（轻微左移），完成后 `display:None`。
2. 新屏：先 `display:Flex`，初始 `style.opacity=0` + `style.translate=Translate(24px,0)`，再 `DOTween.To` 直写 `opacity 0→1` + `DOMoveX(24→0)`（220ms ease-out）。
3. 两屏**并行**执行（旧屏淡出、新屏滑入），总时长 ≈ 220ms。

**默认值（克制风）**：
- 时长 `220ms`，缓动 `Ease.OutCubic`（贴合规范 §3.3 ease-out）。
- 位移幅度 `±24px`（小位移，符合 Apple 克制基调，不学 Material 大滑动）。

**reduce-motion**：直接 `display` 切换，跳过所有 tween（与现有 `ApplyReducedMotion` 一致）。

**待确认项**：方向（右侧滑入 / 底部上浮 / 纯淡入无位移）。

### 第 2 层：对话框弹出（Dialog）
**改造点**：对话框控制器（当前 `dialog-overlay` 由 C# 控制 `display`）。

**进场**：
- 遮罩 `.dialog-overlay`：`DOTween.To` 直写 `opacity 0→1`（180ms）。
- 卡片 `.dialog-card`：从 `scale(0.85)` + `translateY(12px)` → `scale(1)` + `translateY(0)`，`DOScale` + `DOMoveY`，缓动 `Ease.OutBack` 轻弹（幅度小，克制），时长 `240ms`。

**退场**：反向（卡片缩回 + 遮罩淡出），`180ms`，完成后 `display:None`。

**reduce-motion**：直接 `display` 切换，无缩放/位移。

> 注：规范 §3.3 原定"对话框仅淡入无位移"，此处给卡片加了小幅弹性弹出，属于在规范基础上的**增强**；若坚持纯淡入，可去掉 `DOMoveY/OutBack`，仅保留 `DOFade`。待确认。

### 第 3 层：盘面动效（GameplayController 接线）
**3.1 landing（关卡加载逐格入场）**
- 对每个 `.puzzle-cell`：`DOTween.To` 直写 `opacity 0→1` + `DOMoveY(8→0)`，`stagger 20ms`（每格错峰），单格 `260ms` ease-out。
- 配合 USS `.puzzle-cell.landing` 类（或纯 DOTween，二选一；实现采用纯 DOTween 控制更精确）。

**3.2 stamping（落子盖章）**
- 落子后，该格 `.cell-mark` 从 `scale(0.6)` → `scale(1)`，`DOScale` `200ms` `Ease.OutBack`（小幅）。
- 对应 USS `.puzzle-cell.stamping .cell-mark` 注释："display 切换后需补 opacity/scale 起点"——DOTween 负责补这段。

**3.3 celebrating（通关庆祝）**
- 给 `#app-root` 加 `celebrating` 类后，对 `.is-cat` 格子做波浪式 `DOMoveY` 跳动（基于行列索引算延迟，`±6px` yoyo 2 次），呼应 USS `#app-root.celebrating .puzzle-cell.is-cat`。

**reduce-motion**：landing 直接显示；stamping/celebrating 不做缩放/位移，仅保留既有 USS 颜色反馈。

### 第 4 层：首页装饰 + 通用反馈
**4.1 菜单猫漂浮 `.menu-cat`**
- DOTween 持续 `DOMoveY` yoyo 循环（±6px，周期 1200ms，无限循环），替代/增强 USS 现有 1200ms transition 语义。
- 注意：USS `.menu-cat` 已有 `transition-property: translate`，与 DOTween 同属性冲突——**第 4 层启用时，从 USS 移除 `.menu-cat` 的 transition**（改为全 DOTween 驱动），避免双重驱动抖动。

**4.2 按钮点击按压（可选，未实现）**
- 对 `.primary-button/.control` 点击时 `DOScale(1→0.97→1)` 短脉冲（120ms），强化 D2"视觉反馈"开关语义。
- 与 USS `:active scale(0.97)` 二选一或并存（DOTween 在点击回调里补回弹，USS 负责按住态）。
- **状态**：本节为增强项，**本次未实现**（现有 USS `:active` 已覆盖按住态，DOTween 回弹为非必需）。如需可后续在 `UIAnim` 加 `ButtonPress` 方法并注入点击事件。

**reduce-motion**：4.1 猫漂浮停止循环（静态）；4.2 按压跳过。

---

## 3. 工程落地

### 3.1 新增文件
| 文件 | 职责 |
|---|---|
| `Assets/Scripts/UI/UIAnim.cs` | 动效工具类：封装 `TransitionTo / PopDialogIn / PopDialogOut / CellLanding / CellStamp / Celebrate / CatFloat` 静态方法。淡入淡出用 `DOTween.To` 直写 `style.opacity`，Kill 用 `DOTween.Kill(target)`。**统一 `if (app.ReducedMotion) { 直接显隐; return; }` 短路逻辑**。 |

### 3.2 调用注入点（最小侵入）
| 注入位置 | 改动 |
|---|---|
| `SudokuApp.ShowScreen` | 原 `display` 硬切改为调用 `UIAnim.TransitionTo(app, oldScreen, newScreen)`（保留原逻辑作为 reduce-motion 分支）。 |
| 对话框控制（现有显示/隐藏处） | 改为调用 `UIAnim.PopDialogIn/Out`。 |
| `GameplayController` 关卡加载 / 落子 / 通关 | 改为调用 `UIAnim.CellLanding / CellStamp / Celebrate`。 |
| `HomeController` 初始化 | 调用 `UIAnim.CatFloat(menuCat)` 启动漂浮循环（reduce-motion 时跳过）。 |

### 3.3 不改动清单（守住约束）
- 所有 `*Controller.cs` 的**业务方法体、分支、类名、事件绑定**不改。
- `SudokuRoot.uxml` 结构/`display:none` 逻辑不改。
- `SudokuMotion.uss` 等 4 个 USS 基本不动（第 4.1 已移除 `.menu-cat` 的 transition 定义，改由 DOTween 全驱动，避免双驱动抖动，属既定微删）。
- `ReducedMotion` 读取走 `SudokuApp.ReducedMotion` 公共属性，不新增偏好字段。

---

## 4. 冲突规避与一致性

| 风险 | 规避 |
|---|---|
| USS transition 与 DOTween 同属性双重驱动（抖动） | 同一元素同一属性**只由一方驱动**。屏幕/对话框/盘面格的位移缩放由 DOTween 接管时，**不在 USS 给这些元素加 translate/scale transition**；hover/active 等纯交互态仍由 USS 负责，DOTween 不碰。 |
| reduce-motion 失效 | `UIAnim` 每个方法首行判断 `app.ReducedMotion`，true 时直接设置最终态并 return，不创建 tween。与 `#app-root.reduce-motion *` 的 USS 归零形成双保险。 |
| 转场中快速连点导致叠屏 | `ShowScreen` 转场期间加简单 bool 锁或 `DOTween.Kill(目标元素)` 再启新 tween，避免旧 tween 残留。 |
| 关卡重开时 landing 重复/卡死 | `CellLanding` 前 `DOTween.Kill(cell)`，确保每次加载干净。 |

---

## 5. 动效规格速查表（与规范 §3.3 对齐）

| 动效 | 时长 | 缓动 | 属性 | reduce-motion |
|---|---|---|---|---|
| 屏幕转场 | 220ms | OutCubic | opacity + translateX(±24) | 直接切换 |
| 对话框进场 | 240ms | OutBack(轻) | opacity + scale(0.85→1) + translateY(12→0) | 直接切换 |
| 对话框退场 | 180ms | OutCubic | opacity + scale | 直接切换 |
| 盘面 landing | 260ms/格, stagger 20ms | OutCubic | opacity + translateY(8→0) | 直接显示 |
| 盖章 stamping | 200ms | OutBack(轻) | scale(0.6→1) | 仅颜色反馈 |
| 通关 celebrating | yoyo 2× | Sine | translateY(±6) 波浪 | 仅颜色反馈 |
| 菜单猫漂浮 | 1200ms 循环 | Sine yoyo | translateY(±6) | 静态 |

> 所有时长落在规范 §3.3 的 140~500ms 区间，缓动以 ease-out 为主（仅对话框/盖章用轻量 Back 增强"弹出感"，幅度收敛，不破坏克制基调）。

---

## 6. 执行步骤（建议）

```
[前置] 校验 DOTWEEN_UITOOLKIT 宏（§1.1）
  └─ 缺失则补宏并重编译
1. 新建 UIAnim.cs（含 ReducedMotion 短路骨架 + 第 1 层转场）
2. 注入 SudokuApp.ShowScreen 转场（含 reduce-motion 分支 + 连点锁）
3. 注入对话框 PopIn/PopOut
4. [可选] GameplayController 接线 landing / stamping / celebrating
5. [可选] HomeController 菜单猫漂浮 + 按钮按压
6. Unity Play 冒烟：7 屏转场 + 对话框 + 盘面动效 + reduce-motion 开关
7. 截图比对（game-loop 自检），与规范 §3.3 观感对齐
```

---

## 7. 待用户确认项

| # | 决策点 | 结论（已确认） |
|---|---|---|
| Q1 | 交付范围 | **全 4 层已实现**（转场+对话框+盘面+菜单猫）。按钮按压 4.2 为可选，未做。 |
| Q2 | 屏幕转场方向 | **右侧滑入（±24px）** |
| Q3 | 对话框弹性 | **轻量 OutBack（小幅）**，保留弹出感 |
| Q4 | 动效基调 | **克制 ease-out**，与规范 §3.3 一致 |

---

## 8. 变更记录

| 日期 | 变更 |
|---|---|
| 2026-08-18 | v1 草稿：基于 DOTweenModuleUIToolkit 给出 UI Toolkit 动效 4 层方案，明确与 T4/USS 的边界、约束 #1/#3 的兼容方式、宏前提与冲突规避 |
| 2026-08-18 | v2 已实现并验收：新增 `UIAnim.cs`；注入 `ShowScreen`(转场)、`ShowDialog/CloseDialog`(弹出)、`BuildBoard`(landing)、`PlaceCat`(stamp)、`HandleComplete`(celebrate)、`HomeController`(菜单猫漂浮)；`SudokuMotion.uss` 移除 `.menu-cat` transition；`ProjectSettings.asset` 补 `DOTWEEN_UITOOLKIT` 全平台宏。补充实测坑：① UIToolkit 模块无 `DOFade/DOKill` 扩展 → 改用 `DOTween.To` 直写 opacity + `DOTween.Kill`；② `Translate.None/Scale.None` 在 2022.3 解析为 method group → 改用 `new Translate(0,0,0)` / `new Scale(Vector2.one)` |
