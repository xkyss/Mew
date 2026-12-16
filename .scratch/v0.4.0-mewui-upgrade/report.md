# v0.4.0 MewUI 0.23.0 升级——交付报告

## 1. 四阶段产出（ADR / spec / 票数）

- 采访：`.scratch/v0.4.0-mewui-upgrade/grill.md`（owner 输入逐字、当场核实事实与代码位置/命令证据、自问自答含「选它 / 走另一条路」、默认假设、★ 项）。
- ADR：`docs/adr/000400-01-mewui-023-upgrade.md`（Status `Proposed`，owner 验收前不转 accepted）；索引 `docs/adr/README.md` 已加 `000400-01` 行；`docs/adr/000101-01-lock-mewui-version.md` 顶部追加「2026-12-16 经 ADR-000400-01 修订为 0.23.0（自 0.22.1）」。
- spec（PRD）：`.scratch/v0.4.0-mewui-upgrade/spec.md`（Problem Statement、测试基线三件套、Solution、User Stories、Implementation Decisions、Testing Decisions、Out of Scope、Windows 真机走查清单、实现结果）。
- 票数：**4 张**（`.scratch/v0.4.0-mewui-upgrade/issues/01-bump-and-api-migration.md`、`02-mewdock-shell-reflection-audit.md`、`03-release-docs-walkthrough.md`、`04-closeout-regression.md`；末张固定为收口）。协调者负责收口勾票，本 worker 未自行勾选任何验收项/Status。
- 规划提交：`927c205 docs(v0.4.0): MewUI 0.23.0 升级规划产物（grill/spec/ADR/票 01-04）`。

## 2. 0.23.0 破坏性变更清单与以编译为准的原始报错

### 2.1 命中本仓库源码/行为的项（已迁移）

| 0.23.0 变更 | 怎么改 | 涉及位置 |
| --- | --- | --- |
| **Breaking — Custom-Drawn Controls**：`UIElement.RenderSubtree` 移除（子元素改由框架在 `OnRender` 后绘制；覆写移动到 `OnRenderOverlay`） | `AlphaTextPanel` 不再 override `RenderSubtree`：`OnRender` 先调 base 再 `context.EnableAlphaTextHint = true`，`OnRenderOverlay` 先置 false 再调 base；子元素绘制落在两钩子之间 | `src/Mew.Workbench/NativeChromeWindow.cs:365-378` |
| **Breaking — Input**：`MouseEnter`/`MouseLeave` 事件类型 `Action` → `Action<MouseEventArgs>` | lambda `() =>` → `_ =>`（6 处） | `src/Mew.Launcher/LauncherModule.cs:677-680`；`src/Mew.Workbench/MewDockShell.cs:571/579`（0.23 改造前为 525/533） |
| **Deprecated**：`MenuItem.Menu(menu)` → `SubMenu(menu)`（CS0618） | `new MenuItem(text).Menu(subMenu)` → `.SubMenu(subMenu)` | `src/Mew.Workbench/TitleBarBuilder.cs:64` |
| **Breaking — Application**：系统注销/关机现在关闭窗口并抛 `Closing`，取消会拒绝关机 | `PluginHostApp` 用 `var systemShutdown = false;`；`window.Loaded` 订阅 `Application.Current.ShutdownRequested += _ => systemShutdown = true`；`window.Closing` 在 `systemShutdown` 为真时直接 return 允许关闭，否则维持 `e.Cancel = true; window.HideToTray()`（用户关窗仍隐藏到托盘，系统关机放行） | `src/Mew.PluginHost/PluginHostApp.cs:146-158,167` |
| **Breaking — Styles**：应用样式只设 setter 不再压掉默认样式的 hover/pressed/active/disabled 状态值（默认 trigger 仍生效） | MewDockShell 样式适配：`DockGroupView`/`DockTabButton`/`DockSplitter` 用 `OverridesDefaultStyle = true` 复刻旧有效覆盖（Tab 补旧构造器 `MinHeight=20`）；`ExtendedBorderBar` 保留默认样式（背景）并加无条件 `StateTrigger`（`Match=None`）把 `BorderBrush` 固定透明压掉默认 Active trigger；并且先 Define 规则再把 `StyleSheet` 赋给根（setter 的 `InvalidateDescendantStyles` 才用新规则重解析既有子树） | `src/Mew.Workbench/MewDockShell.cs:163-195,198-309` |
| **Breaking — MewDock**：dock 按钮不再跟随 `flat-button` 样式（改 `DockGlyphButton` 类型样式）+ MewDock 0.23 结构重写（`Flex*` 改名/公开、`DockStyles` 移入 `DefaultStyles`、`FlexLayoutView` 无自带 `StyleSheet`、`DockTabButton` 无 `_closeButton`、`DockSplitter.IsColumnAxis` 变 internal） | `MewDockShell` 全部 MewDock 反射点按新结构更新（详见第 4 节）：新类型名、根 `StyleSheet` 自建、`_closePart`/`_ownLayout` 取关闭按钮、internal `IsColumnAxis` 反射带 NonPublic、`DockCaption` 移到 `Controls` 命名空间。不改变 0.23 默认 `DockGlyphButton` 样式（工作台不靠 flat-button 定制） | `src/Mew.Workbench/MewDockShell.cs`（多行）；`tests/Mew.Host.Tests/MewDockShellTests.cs` |

### 2.2 经 grep 核实本仓库未直接使用、无需源码改动的 0.23.0 Breaking/Deprecated 项

- Custom-Drawn：`GlobalAlpha` 相对语义、`MewObject.ResolveInheritedValue` 移除（无使用）。
- Controls：`ProgressRing`→新控件/`ProgressIndicator`、`NumericUpDown` 默认范围、`NavigationList.ItemInvoked` 参数、`ScrollBar.Thumb` 跟随 `CornerRadius`、`Slider.Height` NaN、`RotationDecorator` 鼠标坐标、`SegmentButton`→`SegmentedItem`、`Separator` 继承 `Control`、`Image.ViewBoxUnitsProperty` 类型（均无直接使用；`WrapPanel.ItemHeight` 是 WrapPanel 自有属性，0.23 仍存在，Launcher 门禁不受影响）。
- Text/Input：同族字体注册行为、`InputMap.Map` KeySequence、标点键/macOS `Key` 值、macOS 键事件顺序（Mew HotkeyKeys 只映射字母/数字/功能键与具名键；盘子标点原本就返回空并提示，无回归）。
- Popups：`Popup.ShowAt`/`MoveTo`/`ContextMenu.ShowAt` 移除、`IPopupOwner` 移除（Launcher 0.21 起已用 `ContextMenu.Show(target)`，无 `ShowAt`）。
- Items Controls：`ItemHeight`/presenter 选择（`ItemsPresenterMode`/`FixedHeightPresenter`/`VariableHeightPresenter`/`StackPresenter`/`WrapPresenter`）移除、`GridView` 列用法变化（Mew 源码无使用；Ruova 有用，见 ★）。
- Commands：`CommandContext.Window` 可为 null（Mew 命令只 Action，不读 Window）。
- Control Templates：主题/DPI 变化不再重建模板、`TemplateContext` 重名/缺名抛异常（Mew 的 `NativeChromeWindow` 本就手写 `OnThemeChanged` 不调 base + `PerformLayout`，沿用；不引入 `RebuildOnThemeChange`）。
- C# Markup 链式方法生成/浏览器触摸渲染/MewCharts 渐变与默认 tooltip 基类（无使用）；`NumericUpDown.Step`、MewDock `WithCenterContent`、`ViewBox` 拼写、`BuiltInStyles` 内部样式名（无使用）。
- **纯视觉差异（0.23 默认变化，记录进走查）**：`ContextMenu`/`ListBox`/`TreeView`/`Calendar` 内边距 4 DIP、`ScrollBar.Thumb` 跟随 CornerRadius、菜单外观/分隔线/勾选、焦点框仅键盘导航后显示、MewDock `DockGlyphButton` 默认外观。

### 2.3 以编译为准的原始报错摘要

1. 首轮 `dotnet build Mew.slnx`（升 0.23.0 + restore 后）：
   `src/Mew.Workbench/NativeChromeWindow.cs(367,33): error CS0115: 'NativeChromeWindow.AlphaTextPanel.RenderSubtree(IGraphicsContext)': no suitable method found to override`
2. 修完 `RenderSubtree` 与 Launcher 4 处 MouseEnter/Leave 后第二轮：
   - `src/Mew.Workbench/TitleBarBuilder.cs(64,67): warning CS0618: 'MenuExtensions.Menu(MenuItem, Menu?)' is obsolete: 'Use SubMenu(menu), named after the MenuItem.SubMenu property it sets.'`
   - `src/Mew.Workbench/MewDockShell.cs(525,9): error CS1593: Delegate 'Action<MouseEventArgs>' does not take 0 arguments`
   - `src/Mew.Workbench/MewDockShell.cs(533,9): error CS1593: Delegate 'Action<MouseEventArgs>' does not take 0 arguments`
3. 修复后最终 `dotnet build Mew.slnx`：**Build succeeded，0 Error / 2 Warning（均为既有 NU1903 `Microsoft.DotNet.ILCompiler` 10.0.11：restore 一条 + build 一条），无任何 CS 代码警告**。

## 3. 每张票：改了什么 / 提交 / 测试与构建数字

- **票 01**（`681d807 build(mewui): 票 01 两包升 0.23.0 并迁移破坏性 API/行为`）
  - 改：四 csproj 两包 `0.22.1`→`0.23.0`（`Mew.Host.csproj:25-26`、`Mew.Workbench.csproj:15-16`、`Mew.Launcher.csproj:26-27`、`Mew.PluginHost.csproj:24-25`）；`NativeChromeWindow.cs:365-378` RenderSubtree 迁移；`LauncherModule.cs:677-680` + `MewDockShell.cs` 2 处 MouseEnter/Leave；`TitleBarBuilder.cs:64` SubMenu；`PluginHostApp.cs:146-158,167` 系统关机放行；票 01 Comments。
  - 构建：`dotnet build Mew.slnx` 0 Error / 2 Warning（既有 NU1903），0 CS 警告；`dotnet restore Mew.slnx` 成功。
  - 测试：本票无独立窄测新增；后续窄测/全量覆盖。
- **票 02**（`a7dc2cb fix(workbench): 票 02 MewDockShell 适配 0.23 结构与反射点`）
  - 改：`src/Mew.Workbench/MewDockShell.cs` 全部反射/样式触点按 0.23.0 适配（见第 4 节）；`src/Mew.Workbench/NativeChromeWindow.cs` 两处注释旧类型名更新；`tests/Mew.Host.Tests/MewDockShellTests.cs` 既有 20 项定位适配 + 新增 2 项样式覆盖/关闭按钮接线窄测；票 02 Comments。
  - 窄测命令：`dotnet build Mew.slnx && dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell`
  - 窄测数字：**Failed 0 / Passed 22 / Skipped 0 / Total 22 / Duration 144 ms**（既有 20 项全绿 + 新增 2 项）。
  - 构建：`dotnet build Mew.slnx` 0 Error / 仅既有 NU1903。
- **票 03**（`9ed04af chore(release): 票 03 版本号提升至 v0.4.0 与文档收口`）
  - 改：`src/Mew.Host/MewHost.cs:19` `AppVersion` `v0.3.5`→`v0.4.0`（唯一运行时版本常量：`:19` 定义、`:98` 托盘悬停提示；`Directory.Build.props` 0.2.1 未动）；`docs/adr/000400-01-mewui-023-upgrade.md`（Proposed）+ `docs/adr/README.md` 索引 + `docs/adr/000101-01-lock-mewui-version.md` 修订注记；spec 实现结果与走查清单；票 03 Comments。README 无 MewUI 版本号说明，未改（`grep` 核对）。
  - 构建：`dotnet build Mew.slnx` 0 Error / 2 Warning（既有 NU1903）。
  - 窄测：沿用票 02 结果 22/22 通过。
- **票 04**（收口提交，见 `git log --grep="票 04"` / `git log -1`）
  - 改：全量回归记录回填 `spec.md`/`report.md`、票 04 Comments；未改产品代码/未自行勾票。
  - 构建：`dotnet build Mew.slnx` → Build succeeded，**0 Error / 2 Warning（既有 NU1903 ×2，与基线一致）**，无代码警告。
  - **全量测试（本分支各跑 1 次，票 04 唯一一次）**：
    - `dotnet test tests/Mew.Host.Tests --no-build` → **Failed 5 / Passed 178 / Skipped 0 / Total 183 / Duration 4 s（wall 5.58 s）**。基线（owner 给定）为 176 通过/5 失败（总 181），本轮新增 2 项窄测使总数 183、通过 178；**5 条失败与基线逐条相同**：`HostCompositionTests.Configure_真实Launcher加假模块_Build成功_五区含各模块贡献`、`HostCompositionTests.组装_跨模块停靠ID冲突_Build拒绝`、`PluginDllLoaderTests.Load_真实Launcher_作为T2加载成功`、`PluginHostCompositionTests.PluginHost_未Build前_可重复注册模块`、`PluginHostCompositionTests.PluginHost_真实Launcher_Build成功_五区含贡献`（均为 WSL 缺 `SHELL32.dll`）。**无新增失败**。
    - `dotnet test tests/Mew.Launcher.Tests --no-build` → **Failed 2 / Passed 102 / Skipped 0 / Total 104 / Duration 390 ms（wall 1.28 s）**。2 条失败与基线逐条相同：`LauncherModuleTests.Configure_贡献五区与设置节_注册搜索源_Build通过`、`LauncherModuleTests.Configure_非SettingsService实现_仅按契约读写不崩溃`（均为缺 `SHELL32.dll`）。**无新增失败**。

## 4. 反射与 workaround 核对结果

### 4.1 MewDock 0.22.1 → 0.23.0 内部结构变化与适配（全部收在 `MewDockShell`，ADR-000205 边界不变）

| 0.22.1 触点 | 0.23.0 结构 | 适配结果 |
| --- | --- | --- |
| `Aprillz.MewUI.MewDock.Extended.DockCaption`（internal） | `Aprillz.MewUI.MewDock.Controls.DockCaption`（public sealed；构造仍把 Options/Close/Pin 三个 `DockGlyphButton` 放进 Content `DockPanel`；tooltip 仍 `BindText<TextBlock>` 绑 `MewUIDockString`；新增模板 `PART_*` 不影响默认路径） | 改类型名解析；`HideCaptionPinButtons`（`MewDockShell.cs:413-441`）按 tooltip 当前字符串表值隐藏 pin，逻辑不变 |
| `DockCaption._buildMenu`（`Action<ContextMenu, CommandScope>`） | 字段同名同类型，`ShowMenu()` 仍直接 `_buildMenu(menu, commands)` | `PruneToolCaptionMenus`/`WireCaptionMenu` 不改（`:450-484`）；Options 剪枝保持「保留浮动/关闭、剪自动隐藏/停靠」 |
| `DockingManager._model` → `TabSetEnableMaximize`/`SplitterSize` | 字段/模型属性仍在 | 不变 |
| `FlexTabSetView` | `Aprillz.MewUI.MewDock.Controls.DockGroupView`（public）；`_maximizeButton`（`DockGlyphButton?`）仍在，caption 作为其直接子元素（Parent 类型名为 `DockGroupView`） | `HideMaximizeButtons`（`:371-403`）类型改名，逻辑不变；测试父类型名更新 |
| `FlexTabButton` | `Aprillz.MewUI.MewDock.Controls.DockTabButton`（public）；**无 `_closeButton` 字段**；默认关闭按钮在私有 `_ownLayout`（`DockPanel?`，仅文档 tab 创建）里；模板路径用 `_closePart`（`PART_CloseButton`） | `ConfigureTabCloseHover`（`:497-544`）/`WireTabCloseHover`（`:546-588`）先取 `_closePart`，空则取 `_ownLayout` 内第一个 `Button`；隐藏 glyph/切 `IsHitTestVisible`/MouseEnter/Leave 恢复逻辑不变；工具 tab `_ownLayout=null` 跳过 |
| `FlexSplitter` / public `IsColumnAxis` | `Aprillz.MewUI.MewDock.Controls.DockSplitter`（public）；`IsColumnAxis` 变 internal（init 本身按同值设 `CursorType`） | `WireSplitterCursors`（`:340-363`）类型改名，反射加 `BindingFlags.NonPublic`；与上游同值重申光标 |
| `FlexLayoutView` 自带 `StyleSheet = DockStyles.CreateStyleSheet()` | 0.23 把 `DockStyles.*` 注册进 `DefaultStyles`（各控件静态构造），`FlexLayoutView` 不再挂 sheet，`ScopedStyleSheet()` 向上取最近祖先（popout 复制） | `DisableDockZoneBorders`（`:163-195`）在根视图新建/复用非冻结 `StyleSheet`，Define 4 条新类型规则后再赋给根（借 setter 的 `InvalidateDescendantStyles` 重解析已存在的子树）。4 条样式：`DockGroupView`（`:231-243`，OverridesDefaultStyle）、`ExtendedBorderBar`（`:250-261`，保留默认背景+无条件 trigger 压 BorderBrush）、`DockTabButton`（`:269-309`，OverridesDefaultStyle + `MinHeight=20`）、`DockSplitter`（`:202-225`，OverridesDefaultStyle） |
| `MewUIDockString` 19 个成员 | 原 19 个成员全在（另新增 3 个） | `Localize()` 不变（`:62-83`） |

### 4.2 窄测与结果

- 现有 `tests/Mew.Host.Tests/MewDockShellTests.cs` 共 **20 项**（`MewDockShellTests` 9 + `MewDockShellCaptionTrimTests` 11）：仅改 0.23 类型定位（`Controls.DockCaption`、父类型名 `DockGroupView`），**断言语义未改，20 项全部通过**。
- 新增 2 项（票 02）：`Tune_0_23样式覆盖_新类型控件无边框且分隔条去grip`（真实无头 DockingManager 上断言 `DockGroupView` BorderThickness=0/CornerRadius=0/BorderBrush A=0、`DockTabButton` BorderThickness=0/BorderBrush A=0/MinHeight=20、`DockSplitter` BorderBrush A=0、`ExtendedBorderBar` BorderBrush A=0 且背景 A≠0）与 `Tune_0_23文档tab关闭按钮接线_默认glyph隐藏并关闭命中测试`（文档 tab `_ownLayout` 内按钮 glyph `IsVisible=false`、`IsHitTestVisible=false`、`ConfiguredTabCloseCount>0`，工具 tab `_ownLayout=null`）。
- 最终窄测：**Failed 0 / Passed 22 / Total 22 / Duration 144 ms**。WSL 只能验属性/接线，真实像素与点击见第 6 节真机清单。

### 4.3 MewUI #253 ToolTip workaround 去留

- 上游 issue #253（Buttons with ToolTip needs to be double-clicked）状态 **closed/completed（2026-09-28）**，维护者 `al6uiz` 评论确认「included in the v0.22.0 release」。
- 本仓已在升 0.22.1 的提交 `5b6c03f` 恢复三处 `.ToolTip` 并删除摘除注释/TEMP-DIAG；本轮核对当前仍在：`src/Mew.Workbench/WorkbenchView.cs:396`、`src/Mew.Workbench/TitleBarBuilder.cs:54`、`src/Mew.PluginHost/PluginHostApp.cs:247`；源码无「MewUI #253」摘除注释。
- 结论：**旧 workaround 已彻底退役，0.23.0 无新增 ToolTip 摘除/恢复；保留三处 ToolTip 原样**，ADR-000400-01 已记录；真机仍做一次「悬停出 tooltip 后单击一次生效」回归。

## 5. 关键假设 + ★ 项（含 Ruova 仍 0.22.1 风险评估）

### 关键假设（可复核）

1. 样式适配选 `OverridesDefaultStyle = true`（DockGroupView/DockTabButton/DockSplitter）并补 `MinHeight=20`；`ExtendedBorderBar` 保留默认样式 + 无条件 trigger 压 BorderBrush。目标是在 0.23 新样式层叠下复刻 0.22.1 的有效覆盖观感，不改上游默认样式。
2. 0.23 MewDock 新 public 类型仍由 `MewDockShell` 按名反射解析（保持单文件适配边界与「类型缺失静默跳过、窄测拦截」契约），不用静态引用扩散到业务代码。
3. WSL 测试基线采用 owner 给定数字（Host 5 失败/176 通过、Launcher 2 失败/102 通过），不做 0.22.1 基线双跑；全量只在票 04 各跑 1 次；新增 2 项窄测使 Host 通过数由 176→178、总数 181→183，失败清单逐条一致。
4. 系统关机行为按「保留 0.22.1 语义」处理：不新增确认框，`ShutdownRequested` 置标记后放行 `Closing`；用户点 ×/Alt+F4 仍隐藏到托盘。
5. 未改 `Directory.Build.props`（0.2.1 历史漂移不动）、未改 Ruova、不采用 0.23 新特性、不 push/不合 develop/不自行勾票。
6. WSL 只能验证编译、属性与无头接线；所有视觉/交互/系统集成项须按第 6 节在 Windows 真机验收。

### ★ 项

- **★1 0.23 样式层叠策略（`OverridesDefaultStyle = true` vs 保留默认样式逐状态补 trigger）**：已选前者（复刻 0.22.1 覆盖语义、改动集中在 MewDockShell）。若 owner 更偏好 0.23 默认 Dock 外观（保留默认 tab 状态边框/圆角等），只需去掉三个 `Create*Style` 的 `OverridesDefaultStyle` 并改 trigger/窄测；不影响其它文件。
- **★2 系统注销/关机行为（放行 vs 仍隐藏到托盘/确认）**：已选放行（保留 0.22.1 时系统直接结束的行为，避免 0.23 新 `Closing` 语义下拒绝关机）。若 owner 希望关机时保留/确认，改 `PluginHostApp.cs` 一处（在 `ShutdownRequested` 里取消或弹确认）。
- **★3 Ruova 仍锁 `Aprillz.MewUI 0.22.1` 的兼容风险（本单未动 Ruova）**：
  - 现状：`/home/xkyii/code/Ruova/src/Ruova.UI/Ruova.UI.csproj:29-30` 与 `tools/PinShadowProbe/PinShadowProbe.csproj:16`、`tools/UsageProbe/UsageProbe.csproj:15` 仍引 `Aprillz.MewUI 0.22.1`；`Ruova.UI` 还 `ProjectReference` 本仓 `src/Mew.Workbench/Mew.Workbench.csproj`；现有 `Ruova.dll` 按 0.22.1 / 旧 Workbench 编译（`.build-linux/Ruova.UI/bin/.../Ruova.deps.json` 显示 `Aprillz.MewUI 0.22.1`、`Mew.Workbench 0.2.1`）。
  - 加载机制：`src/Mew.PluginHost/PluginDllLoader.cs:24-27` 的 `IsSharedContractAssembly` 对 `Mew.Workbench` 与 `Aprillz.MewUI*` 恒返回 true → `PluginLoadContext.Load` 返回 null 走宿主 Default 单例（0.23.0）。程序集版本号 `0.22.1.0` vs `0.23.0.0`：.NET Core 按简单名绑定默认不因版本号数字不同拒绝，但 0.23.0 的成员删除/签名变化会造成真实 API 不兼容。
  - 具体不兼容点：Ruova `src/Ruova.UI/UsageTimelineView.cs:108-116` 使用 `ListBox.ItemHeight` 与 `list.FixedHeightPresenter(EventRowHeight)`；两者在 0.23.0 已移除（改 `ItemsLayout` 的 `RowsLayout`/`WrapLayout`）。现有按 0.22.1 编译的 `Ruova.dll` 在 0.23.0 扩展主机中首次 JIT/打开「用时」页会出现缺失成员（`MissingMethodException`/加载失败类问题），导致 Ruova 插件不可用/页签崩溃；此外后续重建 Ruova 时，其直接 `PackageReference 0.22.1` 与本仓 `Mew.Workbench` 传递的 0.23.0 冲突（NuGet 降级/编译 API 不匹配）。
  - 建议：本单不动 Ruova；下一步单独开跨仓票把 Ruova（`Ruova.UI` + `PinShadowProbe` + `UsageProbe`）升到 `0.23.0`，并把 `UsageTimelineView` 迁到 `ItemsLayout`（`RowsLayout`/`WrapLayout`），重新编译部署插件；在迁移前不要用 Mew v0.4.0 加载旧 Ruova.dll。

## 6. 需要 owner 真机验的清单（Windows；硬门槛）

详见 `.scratch/v0.4.0-mewui-upgrade/spec.md`「Windows 真机走查清单（v0.4.0）」：

1. 按 `docs/run.md` 发布/启动双 exe：`dotnet publish src/Mew.Host -c Release -r win-x64 /p:PublishAot=true -o publish` + `dotnet publish src/Mew.PluginHost -c Release -r win-x64 -o publish`；产物可启动、无新崩溃。
2. 启动五区（活动栏/侧栏/编辑器区/底部面板/状态栏）布局/内容/布局持久化重启恢复如旧。
3. 自绘标题栏：拖动、双击最大化/还原、窗口按钮、标题文字清晰（验证 `RenderSubtree`→`OnRender/OnRenderOverlay` 替换后 alpha 文本不发虚）；标题栏左区菜单栏（File/View/Help）、访问键、View 显隐文本反转与点击正常（`SubMenu` 迁移）。
4. 主题切换（跟随系统/亮/暗）后五区/菜单/列表/标题栏颜色重绘正常。
5. 侧栏/底部面板标题栏：自动隐藏/停靠 pin 仍隐藏不占位，只剩 Options + Close；Options 菜单仅浮动/关闭且操作生效；文档 tab × 悬浮显隐、tab 宽度不随悬浮变化；tab 右键（含侧边栏定位）正常。
6. 自动隐藏展开条：标题栏剩 Options+Close，Options 为浮动/关闭；停靠/浮动/关闭能力入口仍在。
7. 分隔条最细 3px、平时无 grip 线，悬停/拖动 accent 细高亮、光标方向正确（左右/上下缩放）、拖动生效；tabset 最大化/恢复按钮不出现；底部组头右键菜单仍只留浮动/关闭全部。
8. 托盘悬停提示「Mew Launcher — v0.4.0」、关于对话框 v0.4.0；托盘打开/重启主界面/退出正常；全局热键/浮层呼出/搜索混排正常；插件页（T2/T3/插件日志）正常。
9. MewUI #253 回归：悬停活动栏按钮/主题按钮出现 tooltip 后单击一次生效。
10. 系统注销/关机（如 `shutdown /l` 模拟）时扩展主机窗口正常关闭、不阻塞关机；用户点 ×/Alt+F4 仍隐藏到托盘。
11. 0.23 纯视觉差异确认：ContextMenu/ListBox/TreeView/Calendar 4 DIP 内边距、ScrollBar Thumb 圆角、菜单外观/勾选/分隔线、键盘导航焦点框仅键盘后出现；记录 owner 是否接受（不接受则另立视觉对齐票）。
12. 真机走查若有失效项，按单文件边界在 `MewDockShell` 修复并回填 spec 清单/票据。

## 7. 账本一行

本单用 **v0.4.0** / **ADR 000400-01**，下一个真版本 **v0.4.1**。
