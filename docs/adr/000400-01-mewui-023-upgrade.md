# MewUI 0.22.1 → 0.23.0:MewDock 结构重写适配 + 破坏性 API/行为迁移

**Status:** Accepted

> **一句话定调:0.23.0 的 MewDock 是结构级重写（旧 `Flex*` 类型改名/公开、样式表从 view 移到 `DefaultStyles`、`DockTabButton` 无 `_closeButton` 字段），但公共 `DockingManager` 契约与本仓库所用的反射语义全部可重新对齐；核心/Launcher 只需 3 处 API 迁移 + 1 处 0.23 `Closing` 行为适配。**

ADR-000101-01 锁定 MewUI 0.21.1 的锁版机制不变（v0.3.4 时锁 0.21.1、v0.3.5 期间于 0.22.1 提交 `5b6c03f` 后锁定 0.22.1，本轮为下一次显式升级评审）。评审依据 = `aprillz/MewUI` GitHub release notes v0.23.0（2026-12-13，含中间版 v0.22.0/0.22.1 通读）+ 两包 NuGet 元数据（`Aprillz.MewUI.MewDock 0.23.0` nuspec 精确依赖 `Aprillz.MewUI.Core 0.23.0`）+ 本仓库 0.23.0 实编译报错 + `ilspycmd -p` 还原 0.22.1/0.23.0 MewDock 程序集逐项比对。证据：

- **编译断点（以编译器为准）**：首轮 `CS0115 NativeChromeWindow.AlphaTextPanel.RenderSubtree`（0.23.0 移除 `UIElement.RenderSubtree`）；次轮 `CS1593` 5 处（`MouseEnter`/`MouseLeave` 由 `Action` 改 `Action<MouseEventArgs>`：LauncherModule ×4、MewDockShell ×2）+ `CS0618 MenuExtensions.Menu(MenuItem, Menu?)` 弃用（TitleBarBuilder ×1，建议 `SubMenu(menu)`）。其余 Breaking 条目经 grep 逐项核实本仓库未直接使用（`GlobalAlpha`/`ResolveInheritedValue`/`ProgressRing`/`NumericUpDown`/`NavigationList`/`SegmentButton`/`ViewBox`/`Popup.ShowAt`/`IPopupOwner`/`ItemsPresenterMode`/`FixedHeightPresenter`/`ItemHeight`(ItemsControl)/`WithCenterContent` 等）。
- **行为变化**：① 0.23 样式层叠改为「应用 setter 不再压掉默认样式的状态 trigger」——Mew 在 MewDockShell 用应用类型规则覆盖 MewDock 默认样式，需调整；② 系统注销/关机现在走窗口 `Closing` 且可被取消——`PluginHostApp` 的 `Closing` 无条件取消会变成拒绝关机；③ 列表/菜单/日历内边距 4 DIP、ScrollBar Thumb 跟随 CornerRadius、菜单外观、焦点框仅键盘导航后出现等纯视觉差异（列入走查）。
- **MewDock 结构重写**：0.22.1 的 `FlexTabSetView`/`FlexTabButton`/`FlexSplitter`/`Extended.DockCaption`（全 internal）在 0.23.0 变为 `DockGroupView`/`DockTabButton`/`DockSplitter`/`Controls.DockCaption`（全 public）；`FlexLayoutView` 不再挂 MewDock 自带 `StyleSheet`，`DockStyles` 改注册进 `DefaultStyles`；`DockCaption._buildMenu` 字段与 `DockGroupView._maximizeButton` 字段仍在，`DockTabButton` 的 `_closeButton` 字段被删除（默认路径用私有 `_ownLayout` 的 `DockGlyphButton{Kind=TabClose}`，模板路径用 `_closePart`）。
- **上游 #253 处置**：issue #253「Buttons with ToolTip needs to be double-clicked」已 `closed/completed`（2026-09-28，维护者确认 included in v0.22.0）；本仓已在升 0.22.1 的 `5b6c03f` 恢复三处 `.ToolTip(...)`（`WorkbenchView.cs:396`、`TitleBarBuilder.cs:54`、`PluginHostApp.cs:247`）并删除摘除注释与 TEMP-DIAG。本轮核实无需再摘除或恢复，旧绕过正式退役；0.23.0 不再保留该待办。

## Considered Options

- **留在 0.22.1**:锁定少动一次，但 0.23.0 的 MewDock 重写（public 定制面、模板/样式能力）与核心修复（滚动增量重绘、文本/分配优化、菜单键盘导航、系统关机事件、Direct2D 透明窗口文字修复等）全部拿不到；旧 `Flex*` internal 结构继续腐烂，下一次升级跨越版本与样式层叠变化的源码形态会更贵。→ 未选。
- **只升主包 `Aprillz.MewUI`（不升 `Aprillz.MewUI.MewDock`）**:两包同 tag 发布且 0.23.0 MewDock 的 nuspec 精确依赖 Core 0.23.0；只升主包会逼 NuGet 降级或留下 MewDock 0.22.1 对 0.23.0 Core 的错配（旧样式表/旧类型与新核心共存），拿不到 MewDock 新结构，也违反 ADR-000101-01「两包同步精确锁」。→ 未选。
- **只修编译断点、不做行为适配**:能过编译，但会实际回归——MewDock 默认 Active/Hot trigger 重新画出五区边框；系统注销/关机被 `window.Closing` 无条件取消；且 `FlexLayoutView.StyleSheet` 已不存在导致全部边框/样式覆盖静默失效。→ 未选。
- **同步实现 0.23.0 新特性**（`TrayIcon`、`Headless` 测试包、`SystemBackdrop`、模板化 Dock 外观、`KeySequence` 等）:扩大验收面、与「升级票小、可验收」节奏冲突。→ 未选，留后续票。
- **两包同步升 0.23.0 + 最小 API/行为迁移 + MewDockShell 逐点适配（选定）**:见决策。

## 决策

1. **目标 0.23.0**：四个 csproj（Host/Workbench/Launcher/PluginHost）的 `Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock` 同步精确升 `0.23.0`，升后继续精确锁版；ADR-000101-01 的锁版机制不变，仅修订版本号（顶部追加本轮注记）。不新增包、不采用新特性。
2. **API 迁移（票 01）**：
   - `NativeChromeWindow.AlphaTextPanel`：`RenderSubtree` 移除 → 覆写 `OnRender`（先 `base.OnRender(context)` 再 `context.EnableAlphaTextHint = true`）与 `OnRenderOverlay`（先 `EnableAlphaTextHint = false` 再 `base.OnRenderOverlay`），子元素绘制位于两个钩子之间，保持首启/标题栏透明文字的 alpha hint 语义。
   - `MouseEnter`/`MouseLeave`：事件改 `Action<MouseEventArgs>` → `LauncherModule.cs` 4 处与 `MewDockShell.cs` 2 处 `() =>` 改 `_ =>`。
   - 弃用 `MenuItem.Menu(subMenu)` → `SubMenu(subMenu)`（`TitleBarBuilder.cs:64`）；编译零代码警告（仅既有 2 条 NU1903）。
3. **行为迁移（票 01/02）**：
   - `PluginHostApp` 订阅 `Application.ShutdownRequested` 置本地标记；`window.Closing` 在标记为真时放行关闭（让系统注销/关机正常结束扩展主机），否则维持「取消 + `HideToTray()`」。保留 0.22.1 的「系统关机不拦」语义。
   - `MewDockShell.DisableDockZoneBorders()`：0.23 `FlexLayoutView` 不再自带 `StyleSheet` → 在根视图上确保一个 `StyleSheet`（为空则新建并赋值），向它注册新类型规则；`DockGroupView`/`DockTabButton`/`DockSplitter` 样式设 `OverridesDefaultStyle = true` 复刻 0.22.1 的有效覆盖（`DockTabButton` 补旧构造器的 `MinHeight = 20`）；`ExtendedBorderBar` 保留默认样式（背景 ContainerBackground 由默认提供）并加无条件 `StateTrigger` 把 `BorderBrush` 固定为透明，覆盖 0.23 默认 Active trigger，保持五区无边框。
4. **MewDock 反射依赖核对结果（票 02，全部收敛在 `MewDockShell`，ADR-000205 边界不变）**：

| 反射点（0.22.1） | 0.23.0 结构 | 适配 |
| --- | --- | --- |
| `Extended.DockCaption`（internal） | `Controls.DockCaption`（public sealed；模板 parts 可选，默认仍是 Content `DockPanel` 3 按钮） | 改名解析；按钮/ tooltip pin 比对逻辑不变 |
| `DockCaption._buildMenu`（`Action<ContextMenu, CommandScope>`） | 字段同名同类型；`ShowMenu()` 仍直接调用 | 不变；反射包装/幂等计数不变 |
| `DockingManager._model` | 字段仍在；`TabSetEnableMaximize`/`SplitterSize` 仍在模型 | 不变 |
| `FlexTabSetView` / `_maximizeButton` | `DockGroupView`（public）/ `_maximizeButton`（`DockGlyphButton?`）仍在 | 类型名改 `Controls.DockGroupView`；隐藏逻辑不变 |
| `FlexTabButton` / `_closeButton` | `DockTabButton`（public）/ 无 `_closeButton`；默认内容 `_ownLayout`（私有 `DockPanel?`）内 `DockGlyphButton{TabClose}`，模板 `_closePart` | 类型改 `Controls.DockTabButton`；先从 `_closePart` 取，空则取 `_ownLayout` 内第一个 `Button`；悬浮隐藏 glyph/切命中逻辑不变 |
| `FlexSplitter` / public `IsColumnAxis` | `DockSplitter`（public）/ `IsColumnAxis` internal（init 自行设光标） | 类型改名；反射加 `NonPublic`；继续重申光标（与上游同值） |
| `FlexLayoutView.StyleSheet`（MewDock 自带） | `FlexLayoutView` 无自带 sheet，`DockStyles` 注册进 `DefaultStyles`；`ScopedStyleSheet()` 向上取最近祖先 sheet | 在根视图确保自有 `StyleSheet` 并注册 4 条新类型规则（见 3） |
| `MewUIDockString` 各文案成员 | 原 19 个成员全在（另加 3 个） | `Localize()` 不变 |

5. **MewUI #253 workaround**：上游已在 0.22.0 修复、本仓 0.22.1 已恢复三处 ToolTip；0.23.0 本轮不摘除、不恢复任何 ToolTip，仅核对并记录退役（不再列入下一轮待办）。
6. **不采用新特性、不动范围外**：不改 Ruova；不改 `Directory.Build.props` 的 0.2.1；不做 `NativeChromeWindow` 模板重构；不改 `docs/run.md` 发布命令；不 push/不合 develop/不自行勾票。
7. **验收硬门槛 = Windows 侧 AOT 发布 + 手工走查清单**（在既有走查清单上追加 0.23 专项：五区/标题栏/菜单/Tab/分隔条/自动隐藏条/关闭悬浮、主题、托盘、热键、浮层、系统关机和 #253 单击回归）。WSL 编译 + 窄测/全量绿不免除走查。

## Consequences

- ADR-000101-01 修订：锁定版本 0.22.1 → **0.23.0**；「升级是显式决策、须评审发布说明」的要求原样延续。
- 反射核对表成为下次升级基线；`MewDockShell` 仍是唯一 MewDock 适配文件。
- 已知视觉差异（非 bug，来自 0.23 默认样式/布局变化）：`ContextMenu`/`ListBox`/`TreeView`/`Calendar` 内边距 4 DIP、`ScrollBar.Thumb` 跟随 CornerRadius、菜单分隔线/勾选外观、焦点框仅键盘导航后显示、MewDock 默认 `DockGlyphButton` 替代 `flat-button` 样式（已通过 MewDockShell 覆盖相关 dock 外观保持工作台无边框设计）。真机走查逐项确认。
- **Ruova 跨仓兼容风险（★）**：`/home/xkyii/code/Ruova`（`src/Ruova.UI/Ruova.UI.csproj:29-30` 与 `PinShadowProbe`/`UsageProbe`）仍锁 `Aprillz.MewUI 0.22.1`，且 `Ruova.UI` 还 `ProjectReference` 本仓 `Mew.Workbench.csproj`。`PluginDllLoader.IsSharedContractAssembly` 强制 `Mew.Workbench`/`Aprillz.MewUI*` 走宿主 Default（0.23.0）单例，程序集版本 0.22.1.0 与 0.23.0.0 在 .NET Core 按简单名绑定不拦，但 0.23.0 已移除 `ListBox.ItemHeight`/`FixedHeightPresenter`（Ruova `UsageTimelineView.cs:108-116` 在用）→ 现有按 0.22.1 编译的 `Ruova.dll` 在 0.23 扩展主机里打开「用时」页会触发缺失成员/加载失败；重建 Ruova 还会遇到 0.22.1 直接包引用与 Workbench(0.23.0) 传递依赖冲突。本单不动 Ruova，建议下一张跨仓票把 Ruova 与两个探针升到 0.23.0 并迁移 ItemsLayout。
- 实施证据（2026-12-16，WSL 无头）：`dotnet build Mew.slnx` 0 Error / 2 Warning（仅既有 NU1903）；MewDockShell 窄测 Failed 0 / Passed 22 / Total 22 / Duration 144 ms（既有 20 项 + 新增样式/关闭悬浮 2 项）；全量 `Mew.Host.Tests` Failed 5 / Passed 178 / Total 183（基线 5 失败/176 通过 + 新增 2 项通过，失败清单逐条相同）、`Mew.Launcher.Tests` Failed 2 / Passed 102 / Total 104（与基线相同），无新增失败。交付报告见 `.scratch/v0.4.0-mewui-upgrade/report.md`。
- 若编译断点出现（预期外）逐条补记于此：（无——实际断点即上文 RenderSubtree/MouseEnter/MenuItem.Menu 三类，已全部清零；编译零错误零代码警告）。
- 本仓库版本迭代为 v0.4.0（`.scratch/v0.4.0-mewui-upgrade/spec.md`），`AppVersion` 随实施提升。

## Alternatives Rejected

见 Considered Options：留 0.22.1（拿不到重写/修复、债务累积）、只升主包不升 MewDock（依赖错配且违反同步锁版）、只修编译不做行为/样式适配（五区边框回归+关机被拒+样式覆盖静默失效）、顺带接新特性（扩大验收面）。
