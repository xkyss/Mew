# 工具标题栏菜单收敛：隐藏自动隐藏按钮 + 剪掉 Options 冗余项

> **一句话定调：在 `MewDockShell` adapter 内按 tooltip 字符串表值隐藏 `DockCaption` 的自动隐藏按钮，并反射包装其私有 `_buildMenu` 委托用统一纯函数剪掉 Options 的自动隐藏项；不改 MewUI 包与版本，不误伤文档 tab 与自动隐藏展开条。**

**Status:** Accepted

## Context

v0.3.5 用户要求调整 Workbench 侧栏（SideBar）与底部面板（Panel）右上角工具标题栏菜单：隐藏/移除「自动隐藏」按钮图标，并把 Options 菜单里的「自动隐藏」项一并删掉。

现状核实（MewDock `0.22.1`，NuGet 包 `Aprillz.MewUI.MewDock.dll` 经 `ilspycmd -p` 还原；Mew 侧 `MewDockShell`/`WorkbenchView`）：

- 侧栏/面板顶部是 `Aprillz.MewUI.MewDock.Extended.DockCaption`（internal）：右侧三个按钮 = Options（`_menuButton`，GlyphKind.ChevronDown，tooltip `ToolTipOptions`）、自动隐藏（pin 字形，tooltip `ToolTipAutoHide`）、关闭（GlyphKind.Cross，tooltip `ToolTipClose`）。`DockCaption` 没有公开开关。
- `DockCaption.ForTool` 的 Options 菜单私有构建：**浮动 / 自动隐藏 / 关闭**。`DockCaption.ForBorder`（自动隐藏展开条）的 pin 按钮是「停靠」（tooltip `ToolTipDock`），菜单是 **停靠 / 浮动 / 关闭**，本来就没有自动隐藏项。
- **关键事实纠正**：Options 菜单由 `DockCaption.ShowMenu()` 直接调用构造期传入的私有 `_buildMenu` 委托生成，**不经过** `DockingManager.TabMenuOpening` / `GroupMenuOpening`（这两个事件只覆盖 tab 右键与组头右键菜单）。因此 Options 剪项不能走事件，必须在 adapter 接 `DockCaption` 私有委托。
- Mew 已有先例（ADR-000205）：MewDock internal/私有成员的触碰全部收在 `MewDockShell`；`Tune()` 幂等、每次 `docking.Changed` 全量重跑；`Localize()` 管 `MewUIDockString` 字符串表；`HideMaximizeButtons()` 用反射遍历视觉树置 `IsVisible=false`；`PruneGroupMenu` 用字符串表当前值 + 纯函数 `PruneGroupMenuTexts` 去重；`WorkbenchView` 的 `GroupMenuOpening` 只在 `DockEdge.Bottom` 时剪分组菜单。
- 约束（owner）：不改 MewUI 包与版本（ADR-000101-01 锁版）、不新增包；范围只到侧栏/面板工具标题栏；不误伤文档 tab 按钮（`FlexTabButton`）与自动隐藏展开条钉回按钮（`ExtendedBorderBar` 内的 `ForBorder` caption）；不动 `Panel` 内「插件日志」视图内容。

## Considered Options

- **维持现状**：Options 仍带「自动隐藏」、标题栏仍有 pin 按钮。→ 未选（不符合 v0.3.5 需求）。
- **`WithHeaderFactory` 整条替换 tab header**：`DockingManager.HeaderFactory` 只替换 tab 按钮/边缘按钮内部的标题 header（`ResolveHeader` 被 `FlexTabButton`/`FlexBorderButton` 调用），既替换不到 `DockCaption` 的按钮与 Options 菜单，也会自造一整套标题/拖拽/关闭语义，扩大改动面。→ 未选。
- **StyleSheet 样式覆盖**：`DockCaption` 三个按钮同为 `Button`，样式规则按类型匹配，没有按名字/父级选择器只隐藏其中一个按钮的能力；也覆盖不到每次点击动态创建的 `ContextMenu` 菜单项。→ 未选。
- **改 MewUI 包/fork/升级版本**：违反锁版与「不改包/不改版本」硬约束，且引入外部依赖变更评审。→ 未选。
- **把 `MewUIDockString.MenuAutoHide` 置空**：菜单项仍存在，只是变成空白可点击项，且影响其它仍使用该文案的菜单。→ 未选。
- **在 `MewDockShell` adapter 内适配（选定）**：按钮按 tooltip 当前文案识别并 `IsVisible=false`；Options 菜单包装私有构建委托后用统一纯函数剪枝。→ 见下。

## 决策

1. **按钮怎么藏**：`MewDockShell.Tune()` 增加遍历，仅处理运行时类型为 `Aprillz.MewUI.MewDock.Extended.DockCaption` 的元素；在其 `Content` 的 `DockPanel` 子按钮中，取 `ToolTip` 绑定文本等于 `MewUIDockString.ToolTipAutoHide.Value`（字符串表当前值）的按钮，`IsVisible = false`。Options 与关闭按钮、`ForBorder` 的「停靠」按钮、文档 tab 的 `FlexTabButton`、边缘条 `FlexBorderButton`/`ExtendedBorderButton` 均不匹配。判定逻辑收敛为纯函数（tooltip 文本 == 当前自动隐藏 tooltip 文案）。
2. **菜单怎么剪**：`Tune()` 对每个 `DockCaption` 用反射把私有 `_buildMenu` 委托包一层：原委托照调，然后调用与分组菜单共用的纯函数 `PruneMenu(menu, redundant)`。Options 的冗余集合 = `{ MewUIDockString.MenuAutoHide.Value }`（**保留浮动、关闭**）；底边分组菜单沿用 `{ MenuAutoHide.Value, MenuClose.Value }`（保留浮动/关闭全部）。底边分组剪枝入口 `WorkbenchView.GroupMenuOpening` 不改。
3. **一处纯函数**：`PruneMenuTexts(texts, redundant)` + `PruneMenu(menu, redundant)` 作为唯一修剪实现；`RedundantToolOptionsMenuTexts()` 与 `RedundantGroupMenuTexts()` 只提供集合，均取字符串表当前值（单一事实来源）。有效显示文案取 `MenuItem.ToString()`（走 `GetParsedText()`；0.20+ 命令菜单项 `Text` 属性为空，命令默认展示文本在 `Command.Presentation`），显式文本与命令项都能命中。按钮 tooltip 判定也以纯函数暴露给窄测。
4. **幂等契约**：继承 ADR-000205 的 `Tune()` 幂等——已接线的 `DockCaption` 实例用 `HashSet<object>` 去重，重复 `Tune()` 不重复包装菜单委托；按钮隐藏可反复重申；提供内部计数测试缝（`ConfiguredCaptionMenuCount`、`HiddenAutoHideButtonCount`）断言计数稳定。
5. **改动边界**：全部 MewDock internal/私有/字符串表触碰留在 `MewDockShell`（ADR-000205 边界）；不改 `WorkbenchView` 订阅结构（仅既有底部组菜单剪枝复用新纯函数）；不改 `Localize()` 文案表（`MenuAutoHide` 仍服务 tab/组右键菜单与 ForTool 原菜单文本，删除它反而破坏共享文案）；不删任何模型动作/能力入口（`UnpinTool`、`DockPane.Unpin()`/`DockGroup.Unpin()` 仍可用，非文档 tab 右键与侧栏组头右键仍可触发自动隐藏）。
6. **影响面明确**：`ForTool` 同时用于侧栏、底部面板与浮动工具窗口，故浮动工具窗口的 tool caption 一并隐藏按钮并剪 Options（同一控件同一语义，★1）；`ForBorder` 展开条与文档 tab 零变化。
7. **为什么不改 MewUI 包**：遵守 ADR-000101-01 锁版 `0.22.1`；Options 菜单无公开自定义接口，反射包装 `_buildMenu` 是唯一不改包且不阻塞的接法（★2）；下次升级 MewUI 时该反射点与既有反射点同列升级核对清单，测试会拦截字段/签名漂移。

## Consequences

- 侧栏/面板标题栏：自动隐藏按钮消失，Options 菜单从 **浮动 / 自动隐藏 / 关闭** 变为 **浮动 / 关闭**；关闭按钮与 Options 按钮保留。
- 自动隐藏展开条（`ExtendedBorderBar` + `ForBorder`）保持 **停靠 / 浮动 / 关闭** 与钉回按钮；文档 tab 与边缘条按钮不变；tab 右键「在侧边栏定位」、非文档 tab 右键与侧栏组头右键的自动隐藏入口保持。
- 新增窄测：tooltip 判定纯函数；Options/分组冗余集合；`PruneMenuTexts`/`PruneMenu` 通用纯函数；真实无头 `DockingManager` 下 `DockCaption` 按钮隐藏、`ForBorder` 不误伤、Options 菜单构建结果、`Tune()` 连调幂等计数。
- 视觉呈现与真实点击仍须 Windows 真机走查（WSL 只能编译/无头单测），清单记入 `.scratch/v0.3.5-pane-caption-menu/spec.md`。
- 版本迭代 v0.3.5（`AppVersion` 单行提升，`Directory.Build.props` 0.2.1 历史漂移不动）；本 ADR 索引落在新建的 `docs/adr/README.md`。
- 本 ADR 延续 ADR-000205 的单 adapter 边界，不修改 ADR-000101-01 锁版号。

## Alternatives Rejected

见 Considered Options：`WithHeaderFactory`（够不到 `DockCaption` 按钮/菜单且自造语义）、样式覆盖（无法按按钮区分与覆盖动态菜单）、改包/升版（违反锁版约束）、文案置空（留空白项）、维持现状（不满足需求）。

## 补充口径（2026-12-15，fix 不占版本号；仍属 v0.3.5 / ADR 000305）

v0.3.5 落地时判定只匹配 `ToolTipAutoHide`（`DockCaption.ForTool` 的 pin），因此 `DockCaption.ForBorder`（自动隐藏展开条，pin tooltip = `ToolTipDock`「停靠」）的 pin 按钮仍可见——owner 在底部 Panel 上看到的就是「停靠」。按 owner 原话「Panel/侧边栏只需保留 `Options` 和 `Close`」收敛为：

1. **pin 判定扩为两种 tooltip**：`IsCaptionPinButtonToolTip` = `ToolTipAutoHide.Value ∪ ToolTipDock.Value`（取字符串表当前值，不硬编码中文）→ 侧栏/面板（`ForTool`）与自动隐藏展开条（`ForBorder`）的标题栏都只剩 **Options（⋯）+ Close（×）**；文档 tab（`FlexTabButton`）、边缘条按钮（`FlexBorderButton`/`ExtendedBorderButton`）零变化。
2. **Options 冗余集合加「停靠」**：`RedundantToolOptionsMenuTexts()` = `{ MenuAutoHide.Value, MemuDock.Value }`（上游字符串表成员名拼写为 `MemuDock`）→ `ForBorder` 菜单从 **停靠 / 浮动 / 关闭** 变为 **浮动 / 关闭**；`ForTool` 菜单仍为 **浮动 / 关闭**。仍走既有唯一实现 `PruneMenu`/`PruneMenuTexts`，不新增第二套剪枝。
3. **能力未删**：停靠/自动隐藏仍是模型动作（`DockAction.PinTool`/`UnpinTool`、`DockPane.Pin()`），入口保留在自动隐藏边缘条按钮（`FlexBorderButton`）右键菜单、非文档 tab 右键与侧栏组头右键菜单；底部组头菜单剪枝（`PruneGroupMenu`，`{ MenuAutoHide, MenuClose }`）不变。
4. 测试缝改名为「pin」语义：`HiddenCaptionPinButtonCount`、`IsCaptionPinButtonToolTip`、`HideCaptionPinButtons`；幂等契约不变（`HashSet<object>` 去重、重复 `Tune()` 计数稳定）。

## 补充口径：侧边栏标题栏关闭按钮移除（fix 不占版本号，仍属 ADR 000305）

侧边栏显隐归活动栏与「视图」菜单统一管，标题栏的 × 是误触入口（点一下即拆掉侧边栏，连活动栏上下文一起打散）。按 owner 要求移除：

1. **只藏侧边栏的 ×**：`MewDockShell.HideSideBarCaptionCloseButton()` 在 `Tune()` 链上遍历 `DockCaption`，按停靠边判定——停靠工具组读 `DockGroupView._tabSet` 经 `DockingManager.EdgeOfGroup`，自动隐藏展开条读 `DockEdgeBar.Edge`（0.23 起为公开属性）；边为 `DockEdge.Left` 的标题栏把 tooltip 等于 `MewUIDockString.ToolTipClose.Value` 的按钮 `IsVisible = false`。
2. **保留的边界**：底部面板、浮动工具窗、文档 tab 的关闭按钮不变；侧边栏的 Options 菜单与分组右键菜单里仍保留「关闭」，开关侧边栏的其它入口（活动栏、视图菜单、`DockPane.Close()`）不动。
3. **契约**：沿用 `Tune()` 幂等，按钮隐藏可反复重申，不新增反射字段以外的耦合；窄测覆盖「侧边栏隐藏 + 底部面板保留」「左侧自动隐藏展开条同样隐藏」「按边区分的现有 pin 隐藏用例」。

## 补充口径：侧边栏 Options 弹出菜单无边框（fix 不占版本号，仍属 ADR 000305）

侧边栏标题栏 `⋯`（Options）弹出的 `ContextMenu` 默认画 1px 主题边框（`DefaultStyles.CreateContextMenuStyle` 的 `BorderThickness = Metrics.ControlBorderThickness`）。按 owner 要求侧边栏的这份菜单不显示边框：

1. **落点**：`MewDockShell.WireCaptionMenu` 已包装 `_buildMenu` 委托（剪「自动隐藏/停靠」的位置），在同一处追加：`IsSideBarCaption(caption)` 为真时把 `menu.BorderThickness = 0.0`（MewUI 0.23 的 `Control.BorderThickness` 是 `double`，`DrawBackgroundAndBorder` 厚度为 0 即不画边）。
2. **判定复用**：把「caption 归属侧边栏（停靠边在左）」抽成 `IsSideBarCaption(UIElement)`，由「隐藏关闭按钮」与「菜单无边框」两处共用（停靠工具组走 `DockingManager.EdgeOfGroup(TabSetNode)`，自动隐藏展开条走 `DockEdgeBar.Edge`）。
3. **边界**：只影响侧边栏 Options 菜单；底部面板/浮动工具窗的 Options 菜单、分组右键菜单、Launcher 自己的右键菜单仍带边框。背景色与圆角不变（只去边框）。
