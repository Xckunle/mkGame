# UI Image 组件引入清单

> 记录项目中所有引入 Unity UI Toolkit `Image` 组件（含样式 `background-image`）的位置。
> 最后更新：2026-08-17

## 一、UXML 静态声明的 Image

| # | 元素 name | class | 所在文件 | 行号 | 图片资源 | 尺寸 | 用途 |
|---|-----------|-------|----------|------|----------|------|------|
| 1 | `menu-cat` | `menu-cat` | `Assets/Resources/UI/UXML/SudokuRoot.uxml` | 9 | `Assets/Art/Cat.png` | 150×150 | 主菜单大猫装饰 |
| 2 | `cat-progress` | `cat-progress` | `Assets/Resources/UI/UXML/SudokuRoot.uxml` | 42 | `Assets/Art/Icons/Icon-Cat.png` | 24×24 | 状态栏猫图标 |
| 3 | `fish-0` | `Icon-Fish active` | `Assets/Resources/UI/UXML/SudokuRoot.uxml` | 46 | `Assets/Art/Icons/Icon-Fish.png` | 20×20 | 状态栏鱼图标（第 1 条） |
| 4 | `fish-1` | `Icon-Fish active` | `Assets/Resources/UI/UXML/SudokuRoot.uxml` | 47 | `Assets/Art/Icons/Icon-Fish.png` | 20×20 | 状态栏鱼图标（第 2 条） |
| 5 | `fish-2` | `Icon-Fish active` | `Assets/Resources/UI/UXML/SudokuRoot.uxml` | 48 | `Assets/Art/Icons/Icon-Fish.png` | 20×20 | 状态栏鱼图标（第 3 条） |

## 二、C# 动态创建的 Image

| # | 创建位置 | class | 所在文件 | 行号 | 图片资源 | 尺寸 | 用途 |
|---|----------|-------|----------|------|----------|------|------|
| 1 | `new Image()` | `cell-cat` | `Assets/Scripts/UI/GameplayController.cs` | 468 | `Assets/Art/Icons/Icon-Cat.png` | 26×26 | 盘面格子中的猫标记 |

## 三、C# Query 引用的 Image

| # | 字段 | 类型 | 所在文件 | 行号 | 查询目标 |
|---|------|------|----------|------|----------|
| 1 | `_fish0` | `Image` | `Assets/Scripts/UI/GameplayController.cs` | 25 / 81 | `fish-0` |
| 2 | `_fish1` | `Image` | `Assets/Scripts/UI/GameplayController.cs` | 26 / 82 | `fish-1` |
| 3 | `_fish2` | `Image` | `Assets/Scripts/UI/GameplayController.cs` | 27 / 83 | `fish-2` |

## 四、对应 USS 样式（background-image）

| # | class | 所在文件 | 行号 | 背景图 | 尺寸 |
|---|-------|----------|------|--------|------|
| 1 | `.menu-cat` | `Assets/Resources/UI/USS/SudokuPanels.uss` | 15-19 | `Assets/Art/Cat.png` | 150×150 |
| 2 | `.cat-progress` | `Assets/Resources/UI/USS/SudokuTheme.uss` | 246-249 | `Assets/Art/Icons/Icon-Cat.png` | 24×24 |
| 3 | `.Icon-Fish` | `Assets/Resources/UI/USS/SudokuTheme.uss` | 268-273 | `Assets/Art/Icons/Icon-Fish.png` | 20×20 |
| 4 | `.cell-cat` | `Assets/Resources/UI/USS/SudokuGameplay.uss` | 128-132 | `Assets/Art/Icons/Icon-Cat.png` | 26×26 |

## 五、图片资源来源

| 资源路径 | GUID | 用途 |
|----------|------|------|
| `Assets/Art/Cat.png` | `7679773058d883a48b055df993f9c7ed` | 主菜单猫 |
| `Assets/Art/Icons/Icon-Cat.png` | `0ea14c14c4164fa41b490f600b1fc995` | 状态栏猫 + 盘面格子猫（**尺寸不同，class 独立，不共用样式**） |
| `Assets/Art/Icons/Icon-Fish.png` | `68804f06f3121da4199f8b53b1da7137` | 状态栏三条鱼（共用一个 class `.Icon-Fish`） |

## 六、注意事项

- `Icon-Cat.png` 被 `.cat-progress`（24×24）与 `.cell-cat`（26×26）两个独立 class 引用，**不共用样式**，后续若改尺寸需分别修改。
- 鱼图标共用 `.Icon-Fish` class，通过 `.Icon-Fish.active` 切换透明度（选中/奖励态）。
- 状态栏 `cat-progress` 旁的进度数字为独立 `Label`（name=`cat-count`），非 Image。
- 盘面格子猫标记由代码动态创建（`new Image()`），受 `.puzzle-cell.is-cat .cell-cat` 规则控制显隐。
