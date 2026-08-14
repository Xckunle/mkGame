# Unity UIToolkit 新人学习文档（Unity 6 版）

> 适用对象：刚接触 Unity UI 的新人  
> 目标：用最短时间理解 UIToolkit 是什么、为什么用、怎么上手做出第一个运行时界面  
> 版本基线：Unity 6 LTS（UIToolkit 已成熟，运行时 UI 与编辑器 UI 共用一套体系）

---

## 0. 为什么要学 UIToolkit？

Unity 里做 UI 主要有三套方案，你先建立一张「地图」：

| 方案            | 全称                           | 模式                        | 现在怎么用                              |
| ------------- | ---------------------------- | ------------------------- | ---------------------------------- |
| **UGUI**      | Unity UI（老方案）                | 保留模式（GameObject + Canvas） | 老项目、需要复杂动画/特效的界面仍在用                |
| **IMGUI**     | Immediate Mode GUI           | 即时模式（`OnGUI()` 每帧重画）      | 几乎只用于**编辑器工具**                     |
| **UIToolkit** | UI Toolkit（新方案，原 UIElements） | 保留模式（Visual Tree）         | **官方主推**，新项目首选，Editor + Runtime 通吃 |

UIToolkit 的核心卖点（对 dedao 你有用的）：

- **关注点分离**：结构（UXML）、样式（USS）、逻辑（C#）三件套分开，美术和程序能并行协作，少吵架。
- **Web 技术启发**：如果你会一点点 HTML/CSS，几乎零成本上手；不会也没关系，本文会讲清楚。
- **性能更好**：保留模式 + 自动合批，大列表、动态仪表盘更稳。
- **可复用**：同一套 UI 部件能在编辑器和游戏运行时之间复用。

> 一句话：新项目优先选 UIToolkit；老 UGUI 项目不用急着迁移，官方也没说要淘汰它。

---

## 1. 核心三件套：UXML / USS / C#

UIToolkit 把「一个界面」拆成三部分，对应 Web 的 HTML / CSS / JavaScript：

| UIToolkit | 类比 Web     | 职责                     | 文件后缀    |
| --------- | ---------- | ---------------------- | ------- |
| **UXML**  | HTML       | 描述「有哪些元素、谁嵌套谁」——界面骨架   | `.uxml` |
| **USS**   | CSS        | 描述「长什么样、放哪、什么颜色」——外观样式 | `.uss`  |
| **C#**    | JavaScript | 描述「点按后做什么、数据怎么变」——行为逻辑 | `.cs`   |

**最重要的心智模型**：UXML 是「建筑蓝图」，USS 是「装修指南」，C# 是「电工和物业」。三者解耦后，改颜色不用动代码，改逻辑不用碰布局。

### 1.1 UXML 长什么样

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements">
    <ui:VisualElement name="root" class="container">
        <ui:Label text="分数" name="score-label" />
        <ui:Button text="开始游戏" name="start-btn" />
    </ui:VisualElement>
</ui:UXML>
```

- 每个标签是一个 **VisualElement**（可视化元素，UIToolkit 里一切 UI 都是它的子类）。
- `name` 用于在 C# 里「按名字找元素」（`root.Q("start-btn")`）。
- `class` 用于套用 USS 样式（类似 CSS 的 class）。

### 1.2 USS 长什么样

```css
.container {
    flex-direction: column;
    align-items: center;
    padding: 20px;
    background-color: rgb(30, 30, 40);
}

.start-btn {
    width: 200px;
    height: 48px;
    font-size: 20px;
    color: rgb(255, 255, 255);
}
```

> 注意：USS 语法是 CSS 的子集 + Unity 扩展，颜色用 `rgb()` 或 `#RRGGBB`，**不支持** CSS 里所有的花活（如 `calc()` 部分支持、动画另有一套）。

---

## 2. 两个必须懂的概念

### 2.1 可视化树（Visual Tree）

加载 UXML 后，Unity 会把它解析成一棵「元素树」：根节点是 `rootVisualElement`，下面是层层嵌套的子元素。你写的 C# 逻辑，本质就是在这棵树上「找节点 → 改属性 / 挂事件」。

```
rootVisualElement
└── VisualElement (container)
    ├── Label   (score-label)
    └── Button  (start-btn)
```

### 2.2 保留模式（Retained Mode）

和 IMGUI「每帧重画」不同，UIToolkit 是「建好一次，之后只改变化的部分」。所以你**不需要**在 `Update()` 里每帧刷新界面，只在数据变了时去更新对应元素即可——这既是性能来源，也是新手最容易踩的坑（见第 8 节）。

---

## 3. 第一个运行时 UI（手把手）

目标：场景里一个按钮，点一下分数 +1，标签实时更新。

### 步骤 1：准备 UXML

在 `Assets/UI/` 下新建 `MainView.uxml`（用 UI Builder 或手写）：

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements">
    <ui:VisualElement class="screen">
        <ui:Label text="分数：0" name="score-label" class="score" />
        <ui:Button text="加一分" name="add-btn" />
    </ui:VisualElement>
</ui:UXML>
```

### 步骤 2：准备 USS（可选，但建议）

`Assets/UI/MainView.uss`：

```css
.screen {
    flex-direction: column;
    align-items: center;
    justify-content: center;
    flex-grow: 1;
}
.score { font-size: 28px; color: rgb(255, 220, 120); }
```

### 步骤 3：挂 UIDocument + 写 C# 控制器

场景里建一个空 GameObject，挂 **UIDocument** 组件，把 `MainView.uxml` 拖进它的 `Source Asset` 字段。UIDocument 会自动把 UXML 实例化成一棵 Visual Tree。

然后挂这个脚本（`MainController.cs`）：

```csharp
using UnityEngine;
using UnityEngine.UIElements;

public class MainController : MonoBehaviour
{
    private UIDocument _doc;
    private Label _scoreLabel;
    private int _score;

    private void OnEnable()
    {
        // 关键：用 OnEnable 而不是 Awake 去拿元素！
        // UIDocument 在 OnEnable 里重建可视化树，Awake 时树可能还没好。
        _doc = GetComponent<UIDocument>();
        var root = _doc.rootVisualElement;

        _scoreLabel = root.Q<Label>("score-label");
        var addBtn = root.Q<Button>("add-btn");

        addBtn.clicked += OnAddClicked;   // 注册点击事件
    }

    private void OnAddClicked()
    {
        _score++;
        _scoreLabel.text = $"分数：{_score}";
    }
}
```

> 💡 **生命周期坑**：在 `OnEnable` 里拿 `rootVisualElement` 和子元素，别在 `Awake` 里拿。UIDocument 在 `OnEnable` 才生成树，Awake 时还是空的，会找不到元素。

---

## 4. 事件系统（点按、拖拽、输入）

UIToolkit 用**事件 + 冒泡机制**（和 Web DOM 事件类似）：

```csharp
// 点击事件（按钮最常用）
button.clicked += () => Debug.Log("点了");

// 通用事件（PointerDown / Up / Move / Enter / Leave ...）
element.RegisterCallback<ClickEvent>(evt => { /* ... */ });

// 输入框变化
var field = root.Q<TextField>("name-field");
field.RegisterValueChangedCallback(evt => Debug.Log(evt.newValue));

// 滑条
var slider = root.Q<Slider>("vol");
slider.RegisterValueChangedCallback(evt => SetVolume(evt.newValue));
```

常用事件类型：`ClickEvent`、`PointerDownEvent`、`PointerUpEvent`、`PointerMoveEvent`、`PointerEnterEvent`、`PointerLeaveEvent`、`KeyDownEvent`、`ChangeEvent<T>`（值变化，泛型）。

> **冒泡**：子元素触发的事件会一路向上传到父元素。想拦截（不让父元素收到），可调用 `evt.StopPropagation()`。

---

## 5. 数据绑定（Unity 6 新特性，强烈推荐）

以前要手动 `label.text = x` 同步，Unity 6 起有了**运行时数据绑定**：数据变 → UI 自动变，无需手写同步代码。

### 5.1 准备数据源

任意一个 C# 对象都行（MonoBehaviour / ScriptableObject / 普通类）。用 `[CreateProperty]` 标记「可被绑定的属性」：

```csharp
using UnityEngine;
using Unity.Properties;

public class PlayerData : MonoBehaviour
{
    [SerializeField] private int _health = 100;

    [CreateProperty]                      // 关键：让绑定系统能访问它
    public int Health
    {
        get => _health;
        set => _health = value;
    }
}
```

> 记不住就记这条规则：**要绑定的 C# 属性必须加 `[CreateProperty]`**；而 `[SerializeField]` 字段默认就能绑（编辑器场景常见）。

### 5.2 在 C# 里绑定

```csharp
using UnityEngine.UIElements;
using Unity.Properties;

private void OnEnable()
{
    var root = GetComponent<UIDocument>().rootVisualElement;
    var hpLabel = root.Q<Label>("hp-label");

    var binding = new DataBinding
    {
        dataSource = this,                                  // 数据源（PlayerData 实例）
        dataSourcePath = PropertyPath.FromName(nameof(Health)),
        bindingMode = BindingMode.ToTarget                 // 单向：数据→UI
    };
    hpLabel.SetBinding("text", binding);                   // "text" 是要绑的元素属性
}
```

### 5.3 在 UI Builder 里绑定（更省事）

选中元素 → Inspector 右上角 `⋮` → **Add Binding** → 选 Data Source（如 ScriptableObject）→ 填 Data Source Path（如 `Health`）。生成的 UXML 长这样：

```xml
<ui:Label name="hp-label" text="100">
    <ui:DataBinding property="text" data-source-path="Health" />
</ui:Label>
```

绑定模式（`BindingMode`）：

- `ToTarget`：数据 → UI（只读展示，最常用）
- `ToSource`：UI → 数据
- `TwoWay`：双向（输入框改了也写回数据）

> 给新人的建议：简单界面用「事件 + 手动赋值」最直观；当 UI 元素多、数据频繁变时，上数据绑定更省心。

---

## 6. 布局：Flexbox（和 CSS 一模一样）

UIToolkit 用 **Flexbox** 做布局，和 Web 完全相同。记住这几条就够用：

```css
.row {
    flex-direction: row;          /* 横排（默认） */
    justify-content: center;      /* 主轴对齐：start/center/end/space-between */
    align-items: center;          /* 交叉轴对齐 */
}
.col {
    flex-direction: column;       /* 竖排 */
}
.grow {
    flex-grow: 1;                 /* 占满剩余空间 */
}
```

- 默认每个元素 `position: relative`，靠 Flex 自动排。
- 绝对定位用 `position: absolute` + `left/top/right/bottom`。
- 尺寸可用固定值（`width: 200px`）、百分比（`width: 50%`）、或 `flex-grow` 自适应。

---

## 7. 自定义控件（进阶）

当内置控件（Button/Label/TextField/Slider/ListView/TabView…）不够用时，自己写一个 `VisualElement` 子类：

```csharp
using UnityEngine.UIElements;

public class HealthBar : VisualElement
{
    public new class UxmlFactory : UxmlFactory<HealthBar> { }

    private readonly VisualElement _fill;

    public HealthBar()
    {
        // 用 C# 搭结构，或 load 一个 uxml 片段
        _fill = new VisualElement { style = { width = 100, height = 12,
                                              backgroundColor = new StyleColor(Color.green) } };
        Add(_fill);
    }

    public void SetPercent(float pct) => _fill.style.width = Length.Percent(pct * 100);
}
```

Unity 6 还新增了 `[UXMLElement]` / `[UXMLAttribute]` 特性，让自定义控件能直接拖进 UI Builder，比老的 `UXMLFactory` 写法简单很多。

---

## 8. 新人最常见的 8 个坑

1. **在 Awake 里拿元素，结果为 null** → 改用 `OnEnable`（UIDocument 在 OnEnable 建树）。
2. **改了 UXML 但游戏里没变** → 检查 UIDocument 的 Source Asset 是否指向最新文件；UI Builder 里记得保存。
3. **`root.Q("xxx")` 找不到** → 确认 UXML 里 `name="xxx"` 拼写一致，且元素确实在树里。
4. **界面不显示** → 检查 UIDocument 是否挂在场景里、Panel Settings 是否配置、Canvas 排序。
5. **事件不触发** → 确认元素是 `Button`（有 `clicked`），还是普通 `VisualElement`（要用 `RegisterCallback<ClickEvent>`）；元素是否被上层元素挡住（`pickingMode`）。
6. **数据绑定无效** → 属性是否加了 `[CreateProperty]`？`dataSource`/`dataSourcePath` 是否设置？绑定模式对不对？
7. **每帧在 Update 里刷 UI** → 违反保留模式原则，应该在数据变化时更新，而不是每帧。
8. **USS 不起作用** → 确认 USS 已在 UI Builder 或 UIDocument 的 StyleSheets 里被引用；选择器（name/class）要匹配。

---

## 9. 最佳实践速记

- **结构用 UXML、样式用 USS、逻辑用 C#**，千万别全塞进 C# `new VisualElement()` 手写（除非动态生成）。
- 给元素起清晰的 `name`（小驼峰）和 `class`（语义化），方便 C# 查找和样式复用。
- 控制器脚本统一在 `OnEnable` 里 `Q` 找元素 + `RegisterCallback` 挂事件，在 `OnDisable` 里 `-=` 反注册（防内存泄漏）。
- 复杂界面用 **UI Builder**（Window → UI Toolkit → UI Builder）可视化搭建，效率远高于手写。
- 列表/网格大量数据用 `ListView` / `TreeView`（Unity 6 已同时支持 Editor 和 Runtime），别自己 `for` 循环 `Add`。
- 字体：中文项目记得在 Panel Settings 里设置支持 CJK 的字体，否则中文会显示成方块。

---

## 10. 推荐学习资源

- **官方文档**：`docs.unity3d.com` → 搜 "UI Toolkit"（Unity 6 版），重点看 *Introduction to UI Toolkit*、*UI Builder*、*Data Binding*、*Layouts*。
- **官方示例（必看）**：
  - **QuizU** —— 交互式答题游戏，展示事件驱动架构与可复用模式（最适合新人入门）。
  - **Dragon Crashers** —— 完整运行时 UI（菜单/商店/HUD），已用上数据绑定与本地化。
- **官方 e-book**：《UI Toolkit for advanced Unity developers (Unity 6 edition)》，145+ 页，美术与程序双视角，免费下载。
- **社区**：Unity Discussions 的 UI Toolkit 板块，很多 binding 实战问答。

---

## 11. 30 分钟上手路线图

1. 新建工程，Window → UI Toolkit → UI Builder 打开编辑器。
2. 拖一个 Label + Button，起名 `score-label` / `add-btn`，保存到 `Assets/UI/MainView.uxml`。
3. 场景建空物体 → 挂 UIDocument → 拖入 UXML。
4. 写 `MainController.cs`（照第 3 节），`OnEnable` 里找元素、加 `clicked` 事件。
5. 运行，点按钮看分数变。
6. 想省同步代码时，再回头看第 5 节「数据绑定」把 `text` 绑到属性上。

> 走到这里，你已经掌握了 UIToolkit 90% 的日常用法。剩下的是样式打磨、复杂控件和性能优化，遇到再查文档即可。

---

*文档基于 Unity 6 LTS 编写，部分 API（如 `[CreateProperty]`、`DataBinding`）为 Unity 6 运行时绑定特性。若你使用的是更早版本（2021/2022 LTS），数据绑定仅限编辑器场景，运行时需手动同步。*
