# v0.4.0 MewUI 0.23.0 升级——采访记录（grill.md）

> 模式：全完成（规划四阶段后直接实现）
> 版本：v0.4.0　ADR：`docs/adr/000400-01-mewui-023-upgrade.md`
> 输入（owner 原话，逐字）:
>
> > 项目: Mew
> > 版本:  0.4.0
> > 任务: 更新依赖MewUI版本到`0.23.0`
> > 模式: 全完成
> > 需求:
> > 1. 更新依赖MewUI版本到`0.23.0`
> > 2. 参考: https://github.com/aprillz/MewUI

## 已定事实（owner 给出，直接当输入）

1. 版本号 **v0.4.0**，ADR 用 **`000400-01-mewui-023-upgrade.md`**，目录 `.scratch/v0.4.0-mewui-upgrade/`（本仓 PRD 名为 `spec.md`）。
2. 四个 csproj 各引 `Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock`，均为 `0.22.1`。
3. WSL 全量测试基线：`Mew.Host.Tests` **5 失败 / 176 通过**、`Mew.Launcher.Tests` **2 失败 / 102 通过**；失败均为缺 Windows 原生依赖（`SHELL32.dll` 等）：HostComposition ×2、PluginDllLoader ×1、PluginHostComposition ×2、LauncherModule ×2。**不许新增失败**；`dotnet build Mew.slnx` 0 error（允许既有 2 条 NU1903 警告）。
4. 版本唯一来源 `src/Mew.Host/MewHost.cs:19` 的 `AppVersion`（当前 `v0.3.5`）；`Directory.Build.props` 的 `<Version>0.2.1</Version>` 是历史漂移**不要动**。
5. 反射/绕过硬约束：`MewDockShell` 内所有 MewDock internal/私有触碰逐条核对；现有窄测 20 项要绿；MewUI #253 ToolTip 摘除按上轮约定核对去留。
6. `Ruova`（`/home/xkyii/code/Ruova`）本单**不动**，只在报告 ★ 项评估「Mew.PluginHost 升 0.23.0 后加载按 0.22.1 编译的 Ruova 插件」的风险。

## 当场核实的现有事实（代码位置 / 命令可证）

- 四工程引用均为 `0.22.1`（改前）：`src/Mew.Host/Mew.Host.csproj:25-26`、`src/Mew.Workbench/Mew.Workbench.csproj:15-16`、`src/Mew.Launcher/Mew.Launcher.csproj:26-27`、`src/Mew.PluginHost/Mew.PluginHost.csproj:24-25`。已改为 `0.23.0` 并 `dotnet restore Mew.slnx` 成功（仅既有 1 条 NU1903 警告）；NuGet 缓存 `~/.nuget/packages/aprillz.mewui.core/0.23.0` 与 `aprillz.mewui.mewdock/0.23.0` 已下载。两包程序集版本：`0.22.1.0` → `0.23.0.0`。
- `Aprillz.MewUI.MewDock 0.23.0` 的 nuspec 依赖 `Aprillz.MewUI.Core` 精确 `0.23.0`；两包必须同步（`cat ~/.nuget/packages/aprillz.mewui.mewdock/0.23.0/aprillz.mewui.mewdock.nuspec`）。
- 上游 0.23.0 发布说明（2026-12-13，`https://api.github.com/repos/aprillz/MewUI/releases`，已存 `/tmp/rel-v0.23.0.md`，参考中间版 `v0.22.0`/`v0.22.1` 发布说明）：
  - **Breaking — Custom-Drawn Controls**：`RenderSubtree` 移除（子元素改由框架在 `OnRender` 后绘制；覆盖子元素的绘制移到 `OnRenderOverlay`，clip/transform 移到 `GetChildClip`/`TryGetChildTransform`）；`GlobalAlpha` 变相对；`MewObject.ResolveInheritedValue` 移除。
  - **Breaking — Controls**：`ProgressRing` 换成新控件（旧的控制点转动改叫 `ProgressIndicator`）；`NumericUpDown` 默认范围 0..100；`NavigationList.ItemInvoked` 参数变 `ItemInvokedEventArgs`；`ScrollBar.Thumb` 跟随 `CornerRadius`；`ContextMenu`/`ListBox`/`TreeView`/`Calendar` 默认内边距 4 DIP；`Slider.Height` 未设时为 `NaN`；`RotationDecorator` 鼠标坐标变换；`SegmentButton`→`SegmentedItem`；`Separator` 改继承 `Control`；`Image.ViewBoxUnitsProperty` 值类型改 `ImageViewboxUnits`。
  - **Breaking — Text / Input**：同族字体注册不再互相替换；`InputMap.Map` 取 `KeySequence`；标点键/macOS 字母键 `Key` 值变化；macOS 键事件顺序变化；**`MouseEnter`/`MouseLeave` 事件类型从 `Action` 变为 `Action<MouseEventArgs>`**（`OnMouseEnter`/`OnMouseLeave` 重写也带参）。
  - **Breaking — Popups**：`Popup.ShowAt`/`MoveTo` 与 `ContextMenu.ShowAt` 移除（已有 `Show(target)` 路径不受影响）；`IPopupOwner` 移除。
  - **Breaking — Items Controls**：`ItemHeight` 与 presenter 选择（`ItemsPresenterMode`/`FixedHeightPresenter`/`VariableHeightPresenter`/`StackPresenter`/`WrapPresenter`）移除，改 `ItemsLayout` 的 `RowsLayout`/`WrapLayout`；`GridView` 列用法变化。
  - **Breaking — Application**：操作系统注销/关机/退出请求现在会走窗口 `Closing`（可被拒绝，拒绝会取消注销）；新增 `Application.ShutdownRequested` 单独处理关机请求。
  - **Breaking — Commands / Styles / Templates / C# Markup / Browser / MewCharts**：`CommandContext.Window` 可空；**样式层叠规则变化——应用样式只设置某个属性的 setter 时，默认样式该属性的 hover/pressed/disabled 等状态值仍会生效**（需要显式写 trigger，或把固定值放进无条件 `StateTrigger`；替换模板与全部颜色的样式用 `OverridesDefaultStyle = true`）；主题/DPI 变化不再重建模板（需 `RebuildOnThemeChange`/`RebuildOnDpiChange`）；`TemplateContext` 重名/缺名抛 `InvalidOperationException`；链式方法移入生成类（已编译扩展需重编）；浏览器触摸/渲染 API 变化；MewCharts 渐变/默认 tooltip 基类变化。
  - **Breaking — MewDock**：dock 按钮不再跟随 `flat-button` 样式，改用 `DockGlyphButton` 类型样式。
  - **Deprecated**：`NumericUpDown.Step`→`SmallChange`；**`MenuItem.Menu(menu)`→`SubMenu(menu)`**；MewDock `WithCenterContent`→`CenterContent`；`ViewBox` 拼写→`Viewbox`；`BuiltInStyles` 内部样式名→控件常量（字符串不变）。
  - **MewDock 0.23.0 扩展变更**：`DockTabButton`、`DockTabStrip`、`DockCaption`、`DockSplitter`、`DockGuideButton` 变为 public，可用样式/模板定制；浮动窗口也拿 dock 样式表；所有扩展包获得链式方法。
  - **上游 issue #253**：`https://api.github.com/repos/aprillz/MewUI/issues/253` 状态 `closed/completed`（2026-09-28），维护者 `al6uiz` 评论「This has been included in the v0.22.0 release. Please check it out.」。
- 当前仓库 #253 处理（`git show 5b6c03f`，2026-10-15 升 0.22.1 时）：三处 ToolTip 已恢复并删除 TEMP-DIAG/摘除注释——`src/Mew.Workbench/WorkbenchView.cs:396`（`.ToolTip(item.Title)`）、`src/Mew.Workbench/TitleBarBuilder.cs:54`（`.ToolTip("切换主题")`）、`src/Mew.PluginHost/PluginHostApp.cs:247`（`b.ToolTip(entry.ToolTip)`）；当前源码无「MewUI #253」注释，只有 `.scratch/v0.3.4-...` 与旧 ADR 历史记录。
- 以编译器为准的原始报错（升 0.23.0 + restore 后第一次 `dotnet build Mew.slnx --no-restore`）：
  - `src/Mew.Workbench/NativeChromeWindow.cs(367,33): error CS0115: 'NativeChromeWindow.AlphaTextPanel.RenderSubtree(IGraphicsContext)': no suitable method found to override`（上方 `RenderSubtree` 已移除）。
  - 临时改完 `RenderSubtree` 与 `LauncherModule` 的 `MouseEnter/MouseLeave` 后，第二次编译报：
    - `src/Mew.Workbench/TitleBarBuilder.cs(64,67): warning CS0618: 'MenuExtensions.Menu(MenuItem, Menu?)' is obsolete: 'Use SubMenu(menu), named after the MenuItem.SubMenu property it sets.'`
    - `src/Mew.Workbench/MewDockShell.cs(525,9): error CS1593: Delegate 'Action<MouseEventArgs>' does not take 0 arguments`
    - `src/Mew.Workbench/MewDockShell.cs(533,9): error CS1593: Delegate 'Action<MouseEventArgs>' does not take 0 arguments`
  - `src/Mew.Launcher/LauncherModule.cs:677-680` 的四处 `MouseEnter/MouseLeave += () =>` 同属 CS1593 源（第一次编译被前面项目失败遮住，按同模式修为 `_ =>`）。
- MewDock 0.23.0 经 `ilspycmd -p` 还原后逐项核对（旧 0.22.1 还原在 `/tmp/mewdock-0221`，新 0.23.0 在 `/tmp/mewdock-023`）：
  - `DockingManager` 仍 `: Panel`，私有字段 `_model` 存模型（`Model` 属性 internal）；`TabSetEnableMaximize`、`SplitterSize` 仍在 `MewDock.Model.Model`（0.23.0 默认同旧）。`DockingManager` 无构造器，首个 `Add*Pane`/`LoadLayout` 才创建 `_view`（`ExtendedLayoutView : FlexLayoutView : Panel`）。
  - **类型改名**：`FlexTabSetView` → `MewDock.Controls.DockGroupView`（public sealed）；`FlexTabButton` → `DockTabButton`（public sealed）；`FlexSplitter` → `DockSplitter`（public sealed）；`ExtendedBorderBar` 保留原名（internal sealed : `DockEdgeBar`）；`DockCaption` 从 `MewDock.Extended` 移到 `MewDock.Controls` 且 public sealed；`FlexBorderButton` → `DockEdgeTabButton`（public，`ExtendedBorderButton` 仍继承它）。
  - **DockCaption**（0.23.0 Controls）：构造仍把 3 个 `DockGlyphButton`（Options/Close/Pin）放进 `Content` 的 `DockPanel`（`LastChildFill` + 标题 TextBlock）；新增 `[TemplatePart]`（`PART_MenuButton`/`PART_PinButton`/`PART_CloseButton`）走模板，默认无模板仍用构造的三个按钮；`ToolTipLabel` 仍是 `BindText<TextBlock>` 绑定 `MewUIDockString.ToolTipOptions/ToolTipClose/pinToolTip`；`_buildMenu` 私有字段仍在、签名仍是 `Action<ContextMenu, CommandScope>`，`ShowMenu()` 仍直接调 `_buildMenu(menu, commands)`。`ForTool` 菜单仍是 `浮动/自动隐藏/关闭`，`ForBorder` 仍是 `停靠/浮动/关闭`。`MewUIDockString` 19 个成员原有成员全在（新增 `DragChipOneMore`/`DragChipManyMore`/`ToolTipOptions`）。
  - **DockGroupView**（原 FlexTabSetView）：私有字段 `_maximizeButton` 仍在（类型 `DockGlyphButton?`，非文档组不创建；`EnsureChrome` 按 `tabSet.IsEnableMaximize && IsDocument` 创建/摘除）；`_toolCaption` 直接 `AttachChild` 到 `DockGroupView`（故 caption 的 `Parent` 运行时类型名是 `DockGroupView`，测试需从 `FlexTabSetView` 改为 `DockGroupView`）。0.23 把 tab 条拆成 `DockTabStrip` 子控件，`DockGroupView` 用 `DefaultStyles`（`DockStyles.CreateGroupViewStyle`：Background ContainerBackground、BorderBrush ControlBorder + Active trigger BorderBrush ActiveBorder）重画自身；`OnRender` 使用 `GetValue(BackgroundProperty)`/`BorderBrushProperty`/`CornerRadius`/`BorderThickness`。
  - **DockTabButton**（原 FlexTabButton）：无 `_closeButton` 字段了；文档 tab 关闭按钮 `new DockGlyphButton { Kind = DockGlyphKind.TabClose }` 加到私有字段 `_ownLayout`（`DockPanel?`，仅 `ShowsCloseButton` 时创建）；模板路径用 `_closePart`（`PART_CloseButton`），默认无模板走 `_ownLayout` 的第一个 Button。默认样式 `CreateTabButtonStyle` 已设 Padding(8,2,8,2)、MinHeight 20、Background/ BorderBrush 与 Hot/Pressed/Selected/Active 触发器（旧版这些多在构造器/样式里）。纯工具 tab 不创建 close 按钮。
  - **DockSplitter**（原 FlexSplitter）：`IsColumnAxis` 从 public 变 internal（get/init），构造器设初始 Cursor、init 里按 axis 设 `CursorType`（9=SizeNS / 8=SizeWE）；`Orientation` 属性替代；模型 `SplitterSize` 仍生效。0.23 默认样式 `CreateSplitterStyle` 用 BorderBrush 画常驻 grip 线；旧 Mew 调参样式把 BorderBrush 置透明去掉 grip。
  - **样式承载方式变了**：0.22.1 MewDock 在 `FlexLayoutView` 构造器里 `StyleSheet = DockStyles.CreateStyleSheet()`，Mew `MewDockShell.DisableDockZoneBorders()` 往这个 `StyleSheet` 追加类型规则覆盖（GetByType 从后往前匹配）；0.23.0 MewDock 不再挂这个 `StyleSheet`，改为把 `DockStyles` 注册进 `DefaultStyles`（每个 Dock 控件静态构造 `DefaultStyles.Register<T>`），`FlexLayoutView.ScopedStyleSheet()` 只向上找最近祖先的 `StyleSheet`（主窗口是 `NativeChromeWindow` 的 window sheet；popout 复制该表）。因此 Mew 的样式覆盖需要在新类型上重建规则，并处理 0.23 样式层叠新语义（默认样式 trigger 在应用 setter 之后生效）。
  - 旧 `MewDockShell` 其余触点：`StyleSheet.Define<T>(Style)` 反射签名仍在（0.23 泛型约束从 `Control` 变 `FrameworkElement`，我们的类型仍是 Control）；`TryGetModel` 的 `_model`；`DisableTabSetMaximize`/`ThinDockSplitters` 的模型属性；`DockCaption` 隐藏 pin 的 tooltip 比对；`PruneToolCaptionMenus`/`WireCaptionMenu` 的 `_buildMenu` 包装；`WireSplitterCursors`；`ConfigureTabCloseHover`。`MewUIDockString` 中文词表全部保持。
- 现有 `MewDockShell` 窄测：`tests/Mew.Host.Tests/MewDockShellTests.cs` 共 **20** 项（2 个类：`MewDockShellTests` 9 项、`MewDockShellCaptionTrimTests` 11 项）；0.23.0 适配前跑一次：11 通过 / 9 失败（失败原因：测试硬编码 `Aprillz.MewUI.MewDock.Extended.DockCaption` 类型加载失败、`FlexTabSetView` 父类型名不匹配、`ConfiguredTabCloseCount == 0` 因 `_closeButton` 反射找不到、`ZoneStylesApplied == false` 因新建 `StyleSheet` 条件未满足）。
- 当前 `Mew.PluginHost/PluginHostApp.cs:146-151` 的 `window.Closing` 无条件 `e.Cancel = true; window.HideToTray();`；0.23.0 起系统注销/关机也触发 `Closing`，按新语义无条件取消会拒绝系统关机（失去 0.22.1 时「系统直接结束进程」的行为）。`Application.ShutdownRequested` 是 0.23.0 新增的关机请求事件（`Application.cs:347`，`ShutdownRequestedEventArgs.Cancel` 默认 false）。
- `Mew.Host/MewHost.cs:19` 版本常量当前 `v0.3.5`；`Directory.Build.props` `<Version>0.2.1</Version>`；README 无 MewUI 版本号说明（`grep -n "MewUI\|0.22\|0.23" README.md docs/run.md` 只命中项目概览与文档契约，无版本锁说明）；`docs/adr/000101-01-lock-mewui-version.md` 顶部有前两轮修订注记（0.20.2 / 0.21.1），本轮应加 0.23.0 注记。
- `Mew.Launcher` 用 `ContextMenu.Show(target)`（`LauncherModule.cs:353`；0.21 迁移过），无 `ShowAt`；`MenuItem.Menu(` 全仓只有 `TitleBarBuilder.cs:64` 一处；`RenderSubtree` 全仓只有 `NativeChromeWindow.cs:367` 一处；`MouseEnter/MouseLeave` 全仓 5 文件 8 处（Launcher ×4、MewDockShell ×2、另有 `NativeChromeWindow`/`Overlay` 用 `MouseDown/MouseDoubleClick` 不受影响）。`GlobalAlpha`/`ResolveInheritedValue`/`ProgressRing`/`NumericUpDown`/`NavigationList`/`SegmentButton`/`ViewBox`/`Popup.ShowAt`/`IPopupOwner`/`ItemsPresenterMode`/`FixedHeightPresenter`/`ItemHeight`（ItemsControl）在 Mew 源码中**无使用**（`grep` 确认）；`WrapPanel.ItemHeight` 是 WrapPanel 自有属性不受 Breaking 影响（0.23 仍有 `WrapPanel.ItemHeightProperty`）。
- Ruova 侧（只读核实，不动）：`/home/xkyii/code/Ruova/src/Ruova.UI/Ruova.UI.csproj:29-30` 与两个探针（`tools/PinShadowProbe/PinShadowProbe.csproj:16`、`tools/UsageProbe/UsageProbe.csproj:15`）仍引 `Aprillz.MewUI 0.22.1`；`Ruova.UI` 还 `ProjectReference` 本 repo `Mew.Workbench.csproj`；现有输出 `Ruova.dll` 按 0.22.1/旧 Workbench 编译（deps 里 `Aprillz.MewUI/0.22.1`、`Mew.Workbench/0.2.1`）。`PluginDllLoader` 的 `IsSharedContractAssembly` 对 `Mew.Workbench` 和 `Aprillz.MewUI*` 一律返回 `null` → 强制走宿主 Default 单例（0.23.0）。`Ruova.UI/UsageTimelineView.cs:108-116` 用了 0.23.0 已移除的 `ListBox.ItemHeight` 与 `list.FixedHeightPresenter(...)`（0.22.1 `ControlExtensions.cs` 存在，0.23.0 无该符号）。

## 自问自答（每问：选它 / 走另一条路会怎样）

### Q1 升级范围与包版本：两包一起升 0.23.0，还是只升主包 / 分批？

**选它：四个 csproj 的 `Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock` 同步精确升到 `0.23.0`，不引入其他包、不做中间版本（0.22.x 已在本仓基线里）。**
理由：两包同属 MewUI 仓库同 tag 发布；MewDock 0.23.0 nuspec 精确依赖 `Aprillz.MewUI.Core 0.23.0`；ADR-000101-01 的锁版机制就是两包同步精确锁；0.22.0/0.22.1 的变更已在 0.22.1 基线吸收。
**走另一条路（只升 `Aprillz.MewUI` 不升 MewDock）会怎样**：NuGet 会把 MewDock 0.22.1 绑到 Core 0.23.0 上（或降级 Core），MewDock 0.22.1 的旧类型/旧样式表与新核心并存，0.23.0 的 MewDock 结构重写与 public 类型拿不到，后续还得再升一次；**走另一条路（留在 0.22.1）**：拿不到 0.23.0 的 MewDock 重写、`Dock*` 公开定制面与核心修复（滚动按新可见区域重绘、文本缓存、焦点/弹层修复等），且废弃 API 与旧源码形态继续累积债务（最近两轮 0.21/0.22 都按「显式升级」节奏走）。

### Q2 破坏性 API 迁移：按什么口径修？

**选它：以 0.23.0 编译器实测为准，逐条清零并作为票 01；目前实际命中三项：① `NativeChromeWindow.AlphaTextPanel.RenderSubtree` → 用 `OnRender` 后开启 `context.EnableAlphaTextHint`、`OnRenderOverlay` 关闭（子元素在两者之间绘制，保持旧「子树绘制期间开启 alpha 文本 hint」的语义）；② `MouseEnter`/`MouseLeave` 的 `Action`→`Action<MouseEventArgs>` → Launcher 4 处与 MewDockShell 2 处改 `_ =>`；③ 弃用 `MenuItem.Menu(...)` → `.SubMenu(...)`（TitleBarBuilder 一处），使代码编译 0 CS0618 警告。**
**走另一条路（保留旧签名/忽略 CS0618）**：0.23.0 已删除 `RenderSubtree`，旧覆盖无法编译；`MouseEnter += () =>` 直接 CS1593；留 `MenuItem.Menu` 会产生仓库第一处 CS0618 警告并违背「废弃 API 清零、下次排查面不累积」的上一轮惯例。**走另一条路（用 `Render` 覆盖包住子树）**：0.23.0 `UIElement.Render` 是 `sealed override`，不可覆盖；只能用 `OnRender`/`OnRenderOverlay` 两钩子。

### Q3 行为变化要不要在本次适配内处理？

**选它：两处行为变化直接在本单适配——① `MewDockShell` 的样式覆盖适配 0.23 样式层叠（默认样式状态 trigger 不再被应用 setter 压掉）与 MewDock 样式表承载方式变化；② `PluginHostApp` 用 `Application.ShutdownRequested` 打标记区分系统关机与用户关窗，系统关机时允许 `window.Closing` 正常关闭，用户点 ×/Alt+F4 仍隐藏到托盘。其余仅视觉差异（菜单/列表/日历内边距 4 DIP、ScrollBar Thumb 跟随 CornerRadius、菜单外观、键盘导航焦点框、无边框自动隐藏面板等）列入 Windows 走查清单，不改行为。**
**走另一条路（不处理样式层叠）**：0.23 下 MewDock 默认 Active/Hot 状态 BorderBrush 会重新画出来，工作台「五区无边框」的设计被破坏；**走另一条路（不处理 OS 关机 Closing）**：用户注销/关机时会因扩展主机 `window.Closing` 无条件 `Cancel = true` 被拒绝/卡住，属于 0.23 引入的真实回归；**走另一条路（为了避开视觉变更去覆盖默认主题样式/切回旧观感）**：扩大范围且逆上游，没必要。

### Q4 MewDock 0.23.0 结构重写后反射点怎么改？

**选它：保留「全部 MewDock internal/私有触碰收在 `MewDockShell`」边界（ADR-000205），但按 0.23.0 新结构更新：**
- 类型名：`Extended.DockCaption` → `Controls.DockCaption`（public 仍用反射名解析，避免静态散落）；`FlexTabSetView`→`DockGroupView`；`FlexTabButton`→`DockTabButton`；`FlexSplitter`→`DockSplitter`；`ExtendedBorderBar` 不变。
- `DisableDockZoneBorders`：0.23 `FlexLayoutView` 不再自带 `StyleSheet`；在根 `FlexLayoutView`（`TryGetRoot()`）上确保一个 `StyleSheet`（为 null 时新建并赋值），向它注册 4 条新类型规则：`DockGroupView`（无边框 tabset）、`ExtendedBorderBar`（无边框边缘条）、`DockTabButton`（无边框 tab）、`DockSplitter`（细分隔条）。其中 `DockGroupView`/`DockTabButton`/`DockSplitter` 用 `OverridesDefaultStyle = true` 完整复刻旧覆盖样式（并把旧 `DockTabButton` 构造器里的 `MinHeight=20` 补进样式）；`ExtendedBorderBar` 保留默认样式（背景 ContainerBackground 由默认提供）并加一条无条件 `StateTrigger` 把 `BorderBrush` 固定透明以压掉默认 Active 边框。
- `HideCaptionPinButtons`/`PruneToolCaptionMenus`：`DockCaption` 新类型名，其余按钮仍在 Content `DockPanel` 直接子按钮、`_buildMenu` 字段同名同签名，逻辑不变；`Localize` 成员全在，不变。
- `HideMaximizeButtons`：`DockGroupView` + 私有 `_maximizeButton` 字段仍在，类型改 `DockGlyphButton`（仍是 `Button`/`UIElement`，`IsVisible=false` 语义不变）；继续配合 `DisableTabSetMaximize` 关模型 flag。
- `WireSplitterCursors`：类型改 `DockSplitter`；`IsColumnAxis` 变 internal → 反射加 `BindingFlags.NonPublic`（0.23 `DockSplitter` init 自身也会设同值光标，双重保险不改变观感）。
- `ConfigureTabCloseHover`：新 `DockTabButton` 无 `_closeButton`；改为先看模板 `_closePart`，默认路径取私有 `_ownLayout`（`DockPanel`）里的第一个 `Button`（即 `DockGlyphButton{Kind=TabClose}`），隐藏其 `Content` glyph 并切 `IsHitTestVisible`，鼠标进出 tab 时恢复；事件 lambda 改 `_ =>`。
**走另一条路（保留旧类型名/字段名不改）**：0.23.0 运行时找不到类型，`Tune()` 全部反射静默失效，窄测 9 项红、真机丢全部适配；**走另一条路（直接用 public 类型静态编写样式，不再反射）**：可行但改动面变大且 `ExtendedBorderBar` 仍是 internal（必须保留按名反射），为保持适配层单一形态，本轮继续用按名解析 + 测试兜底。

### Q5 MewUI #253 ToolTip 摘除怎么处置？

**选它：核实为上游已在 0.22.0 修复（issue #253 closed 2026-09-28，维护者确认 included in v0.22.0），且本仓在 2026-10-15 升 0.22.1 的提交 `5b6c03f` 已恢复三处 `.ToolTip(...)` 并删掉摘除注释。0.23.0 无新的 ToolTip 摘除项；本单只做核对并在 ADR 记录「#253 绕过已退役、不再保留待办」，保留三处 ToolTip 原样。**
**走另一条路（再次摘除 ToolTip）**：会回退已验证可用的悬停提示，且无上游依据；**走另一条路（不动但不在 ADR 留痕）**：下轮升级仍会被旧票据/旧 ADR 误导去「恢复」已经恢复的 ToolTip。

### Q6 版本号、ADR、spec、README 怎么落？

**选它：`src/Mew.Host/MewHost.cs` 单行 `AppVersion = "v0.4.0"`；`Directory.Build.props` 0.2.1 不动；新建 `docs/adr/000400-01-mewui-023-upgrade.md`（Status Proposed，含升级范围、迁移清单、反射核对表、#253 处置、Considered Options：只升主包/留 0.22.1/只修编译等）；更新 `docs/adr/README.md` 索引；在 `docs/adr/000101-01-lock-mewui-version.md` 顶部加一句经 ADR-000400-01 修订锁版 0.23.0；`.scratch/v0.4.0-mewui-upgrade/spec.md` 按 v0.3.4 形态含测试基线与 Windows 走查清单；README 无 MewUI 版本号说明故不改（若有则改）。**
**走另一条路（不更新锁版 ADR/索引）**：ADR-000101-01 仍写 0.21.1，后续读者会把锁定版本误认错；**走另一条路（把 `Directory.Build.props` 0.2.1 顺手改 0.4.0）**：违反 AGENTS 约定且牵动全仓程序集版本，无收益。

### Q7 测试与验收接缝怎么定？

**选它：实现期只跑窄测 `dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell`；更新既有 20 项测试到 0.23.0 的新类型名/新结构（只改定位与反射字段，不改断言语义），并新增窄测验证「新样式规则确实作用于 DockGroupView/DockTabButton/DockSplitter/ExtendedBorderBar（BorderBrush 透明 / Tab 背景等）」与「DockTabButton 关闭按钮悬浮接线」；不写死控件总数、不用固定 sleep；全量两个测试工程各跑 1 次（票 04）并与基线 5+2 对照只看有无新增失败；`dotnet build Mew.slnx` 0 error 且无新增警告；Windows 真机 AOT 发布 + 走查为硬门槛（WSL 测试绿不免除）。**
**走另一条路（只改测试类型名不补样式/反射检查）**：样式层叠失效、`_maximizeButton`/`_buildMenu` 漂移不会在 WSL 变红，只能等真机发现；**走另一条路（写像素/截图断言）**：WSL 无窗口能力且仓库无先例。

### Q8 Ruova 兼容性（不动代码，写进报告 ★）？

**选它：本单不动 Ruova；在 ADR/报告的 ★ 项写清风险评估与建议后续单：Ruova.UI 与两个探针仍精确锁 MewUI 0.22.1 且 Ruova.UI 还 `ProjectReference` 本仓 `Mew.Workbench.csproj`；Mew 升 0.23.0 后重建 Ruova 会出现 0.22.1 vs 0.23.0 的 NuGet 直接依赖/传递依赖冲突，且 Ruova 现有已编译 `Ruova.dll`（0.22.1 编译）在 Mew.PluginHost(0.23.0) 中因插件加载器强制 MewUI/Mew.Workbench 走 Default 单例，SimpleName 绑定虽不校验程序集版本号，但 0.23.0 已移除 `ListBox.ItemHeight`/`FixedHeightPresenter`（Ruova `UsageTimelineView.cs:108-116` 用了它们）会在 JIT/首次打开用时页时抛 `MissingMethodException`/`TypeLoadException` 类加载失败，属真实不兼容；建议下一步单独给 Ruova 升 0.23.0 并迁移 ItemsLayout（RowsLayout/WrapLayout）与两个探针版本。**
**走另一条路（本单顺手改 Ruova）**：违反「不动 Ruova」约束、超出 Mew v0.4.0 范围且会引入跨仓联动；**走另一条路（不评估）**：owner 装 Ruova 插件时可能直接遇到加载/运行失败而不知原因。

### Q9 范围外不做什么清单

- 不新增/不采用 0.23.0 新特性（`TrayIcon`、`ApplicationId`、`Headless` 测试包、`SystemBackdrop`/`BackdropFilter`、触控、模板定制 Dock 样式、`KeySequence` 等）——留后续票。
- 不改 Ruova 仓库；不改 `Directory.Build.props` 的 0.2.1；不为了过编译糊掉行为；不恢复已退役的 #253 workaround。
- 不做 `NativeChromeWindow.OnThemeChanged`/模板语义重构（仅确认 0.23 模板不重建对现有「不调 base + 手动 PerformLayout」路径无新破坏；0.23 新增 `RebuildOnThemeChange` 能力留给后续）。
- 不 push、不碰 main、不建/删其他 worktree、不合 develop、不自行勾票。
- 不改 `docs/run.md` 的发布说明（双 exe 发布命令不变）；不改 `.scratch/` 与 `docs/adr/` 旧版本归档（仅在 ADR-000101-01 顶部追加本轮修订注记）。

## 注册点清单（本单会碰的文件/位置）

1. 四工程包引用：`src/Mew.Host/Mew.Host.csproj:25-26`、`src/Mew.Workbench/Mew.Workbench.csproj:15-16`、`src/Mew.Launcher/Mew.Launcher.csproj:26-27`、`src/Mew.PluginHost/Mew.PluginHost.csproj:24-25`。
2. API 迁移：`src/Mew.Workbench/NativeChromeWindow.cs`（AlphaTextPanel）、`src/Mew.Workbench/TitleBarBuilder.cs:64`、`src/Mew.Launcher/LauncherModule.cs:677-680`、`src/Mew.Workbench/MewDockShell.cs:525/533`。
3. 行为适配：`src/Mew.Workbench/MewDockShell.cs`（全部 MewDock 反射/样式点）、`src/Mew.PluginHost/PluginHostApp.cs`（ShutdownRequested 标记 + Closing 放行）、`src/Mew.Workbench/WorkbenchView.cs`（核对 `TabMenuOpening`/`GroupMenuOpening`/`DockEdge` 无改名断点，预计不改）。
4. 测试：`tests/Mew.Host.Tests/MewDockShellTests.cs`（20 项适配 + 新增窄测）。
5. 版本/文档：`src/Mew.Host/MewHost.cs:19`、`docs/adr/000400-01-mewui-023-upgrade.md`、`docs/adr/README.md`、`docs/adr/000101-01-lock-mewui-version.md`、`.scratch/v0.4.0-mewui-upgrade/{grill.md,spec.md,issues/*,report.md}`；`README.md` 核对无版本说明不改。

## 默认假设（owner 可复核）

1. 样式适配策略：`DockGroupView`/`DockTabButton`/`DockSplitter` 用 `OverridesDefaultStyle = true` 复刻 0.22.1 的有效覆盖样式；`ExtendedBorderBar` 保留默认样式 + 无条件 trigger 压掉 BorderBrush。这是可回退的适配层内部选择，不阻塞。
2. 0.23.0 的 MewDock public 类型仍用反射按名解析，保持 `MewDockShell` 单边界与「类型缺失则该功能静默跳过、测试拦截」的既有契约。
3. WSL 测试基线采用 owner 给定的 5+2 失败数字（不再跑 0.22.1 双跑基线）；全量只在票 04 跑 1 次。
4. 系统关机行为按「保留 0.22.1 语义」适配（允许系统关闭，不新增确认框）；文档不新增 ADR 之外的说明。
5. 票切 4 张：01 包升+API 迁移（含行为修复）、02 MewDock 反射/样式适配+窄测、03 版本 v0.4.0/ADR/README/spec/walkthrough、04 收口（全量回归+报告+清单）；协调者收口时勾票。

## ★ 项（每条三行：两条路 / 我的推荐 / 推翻后果）

1. **MewDock 0.23.0 样式在应用样式层叠变化下采用 `OverridesDefaultStyle = true` 还是保留默认样式再逐状态补 trigger**
   - 两条路：A 对 DockGroupView/DockTabButton/DockSplitter 用 `OverridesDefaultStyle = true` 复刻旧有效样式；B 保留 0.23 默认样式，逐一给 Active/Hot/Pressed/Selected/Disabled 写应用 trigger（或无条件 trigger）覆盖。
   - 我的推荐：A（改动小、直接对应旧 0.22.1「应用样式整段覆盖」语义，旧自定义样式内容可原样搬；默认样式的新状态只在未覆盖属性上出现，工作台观感确定）。已按 A 落地；ExtendedBorderBar 因仍需默认背景用 B 的无条件 trigger。
   - 推翻后果：若 owner 更喜欢 0.23 新默认 dock 观感（比如保留 tab 默认 Hot/Active 边框/圆角），只需把三个 `Create*Style` 的 `OverridesDefaultStyle` 去掉并调 trigger；改动全在 `MewDockShell.cs` 与对应窄测。
2. **系统关机/注销行为：沿用 0.23.0 新 `Closing` 语义并允许系统关闭（不加遮罩） vs 弹确认/拒绝关机**
   - 两条路：A `Application.ShutdownRequested` 置标记，系统关机时 `window.Closing` 不取消直接放行（保留 0.22.1 时系统直接结束进程的行为）；B 关机时仍取消并隐藏到托盘（0.23 直接把无条件 Cancel 放大会拒绝关机）。
   - 我的推荐：A（符合 0.22.1 既有行为，无新增交互；用户手动关闭 × 仍隐藏到托盘）。
   - 推翻后果：若 owner 希望关机时保留应用/确认，改成在 `ShutdownRequested` 里 `e.Cancel = true` 或弹确认即可，改动在 `PluginHostApp.cs` 一处。
3. **Ruova 仍锁 0.22.1 的兼容风险**
   - 两条路：A 本单只评估、不碰 Ruova，下个跨仓票给 Ruova 升 0.23.0 + 2 探针 + ItemsLayout 迁移；B 本单同步改 Ruova（越界）。
   - 我的推荐：A。已核实 `ListBox.ItemHeight`/`FixedHeightPresenter` 在 0.23.0 移除而 Ruova `UsageTimelineView.cs:108-116` 在用 → 现有 0.22.1 编译的 Ruova.dll 在 0.23 扩展主机上打开「用时」页会触发缺失成员；重新构建 Ruova 也会因 0.22.1 直接包引用与本仓 Workbench(0.23.0) 冲突/API 不兼容。
   - 推翻后果：若 owner 近期就要用 Ruova，必须尽快立跨仓单升级 Ruova 到 0.23.0；否则 Ruova 插件在 Mew v0.4.0 下可能加载失败或页签崩溃（需回退 Mew 0.22.1 或修 Ruova）。
