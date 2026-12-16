# 02: MewDockShell 适配 0.23 结构与反射依赖核对 + 窄测

**What to build:** 核对并适配 MewDock 0.23.0 结构重写后 `src/Mew.Workbench/MewDockShell.cs` 的全部反射/样式触点：`DockCaption` → `Aprillz.MewUI.MewDock.Controls.DockCaption`（`_buildMenu` 字段、pin 按钮 tooltip 判定、`MewUIDockString` 成员核对）；`FlexTabSetView`→`DockGroupView`（`_maximizeButton` 字段仍在）；`FlexTabButton`→`DockTabButton`（无 `_closeButton`，改从 `_closePart` 或私有 `_ownLayout` 内第一个 Button 接线关闭悬浮）；`FlexSplitter`→`DockSplitter`（`IsColumnAxis` 变 internal，反射加 `NonPublic`）；`DisableDockZoneBorders` 在根 `FlexLayoutView` 确保 `StyleSheet` 并向新类型注册无边框/细线覆盖样式（`DockGroupView`/`DockTabButton`/`DockSplitter` 用 `OverridesDefaultStyle = true` 复刻旧样式、`DockTabButton` 补 `MinHeight=20`；`ExtendedBorderBar` 保留默认样式并用无条件 trigger 固定 BorderBrush 透明）。更新 `tests/Mew.Host.Tests/MewDockShellTests.cs` 的 0.23 类型名/字段定位（断言语义不动）并新增样式作用面/关闭悬浮窄测，既有 20 项 + 新增全部全绿。核对 MewUI #253 状态：上游 0.22.0 已修、本仓 `5b6c03f` 已恢复三处 ToolTip，本轮无 workaround 需再处理，在票/ADR 记退役。

**Blocked by:** 01: 两包升 0.23.0 + 破坏性 API/行为迁移

**Status:** done

- [x] `DisableDockZoneBorders` 使用 0.23 新类型名并在根视图无 `StyleSheet` 时创建；`ZoneStylesApplied` 在空停靠为 false、添加窗格后重试成功
- [x] `HideCaptionPinButtons`/`PruneToolCaptionMenus` 用 `Controls.DockCaption`；tooltip pin 判定（自动隐藏/停靠）与 Options 菜单剪枝（浮动/关闭保留、自动隐藏/停靠剪掉）行为不变
- [x] `HideMaximizeButtons` 用 `DockGroupView._maximizeButton`；模型 `TabSetEnableMaximize`/`SplitterSize` 重申不变
- [x] `WireSplitterCursors` 适配 `DockSplitter` + internal `IsColumnAxis`（或确认上游 init 已设同值光标）
- [x] `ConfigureTabCloseHover` 适配 `DockTabButton` 的 `_closePart`/`_ownLayout` 关闭按钮，悬浮显隐 glyph/命中逻辑不变；`ConfiguredTabCloseCount > 0`
- [x] 新增窄测证明 0.23 样式层叠下覆盖样式真实生效（DockGroupView/DockTabButton/DockSplitter/ExtendedBorderBar 的 BorderBrush 透明等）
- [x] 窄测命令 `dotnet build Mew.slnx && dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell` 全绿（既有 20 + 新增，无失败）
- [x] #253 核对记录：三处 ToolTip 当前行号存在、无摘除注释、无新 workaround

## Comments

- 2026-12-16（WSL）：按 `ilspycmd -p` 还原的 MewDock 0.23.0 结构核对并适配 `src/Mew.Workbench/MewDockShell.cs`：
  - `DisableDockZoneBorders`（`:156-195`）：新类型名 `DockGroupView`/`ExtendedBorderBar`/`DockTabButton`/`DockSplitter`；0.23 `FlexLayoutView` 无自带 `StyleSheet`，先在本 adapter 新建/复用非冻结 `StyleSheet` 并 Define 4 条规则后再赋给根（setter 的 `InvalidateDescendantStyles` 才会带上新规则重解析已解析成默认样式的子树；先赋值后 Define 不生效）。`DockGroupView`/`DockTabButton`/`DockSplitter` 样式加 `OverridesDefaultStyle = true` 复刻旧覆盖（`DockTabButton` 补旧构造器的 `MinHeight=20`，`:260-299`）；`ExtendedBorderBar` 保留默认样式背景，加无条件 `StateTrigger`（`Match=None`）把 BorderBrush 固定透明以压掉默认 Active trigger（`:243-261`）。
  - `WireSplitterCursors`（`:338-364`）：`DockSplitter` + `IsColumnAxis` 反射加 `BindingFlags.NonPublic`（0.23 internal；其 init 自身也设同值光标，重申无副作用）。
  - `HideMaximizeButtons`（`:365-404`）：类型名 `DockGroupView`，`_maximizeButton` 字段仍在（`DockGlyphButton?`），始终隐藏逻辑不变。
  - `HideCaptionPinButtons` / `PruneToolCaptionMenus`（`:405-452`）：类型名 `Aprillz.MewUI.MewDock.Controls.DockCaption`；按钮仍在 Content `DockPanel` 直接子元素、`_buildMenu` 字段同名同签名 `Action<ContextMenu, CommandScope>`；pin 文案比对与 Options 剪枝（保留浮动/关闭，剪自动隐藏/停靠）不变。`Localize()` 的 `MewUIDockString` 19 成员全部存在。
  - `ConfigureTabCloseHover`/`WireTabCloseHover`（`:485-555`）：新 `DockTabButton` 无 `_closeButton`；改为先取模板 `_closePart`（默认 null），为空则取私有 `_ownLayout`（`DockPanel?`）内第一个 `Button`（默认路径的 `DockGlyphButton{Kind=TabClose}`）；隐藏 glyph / 切 `IsHitTestVisible` / 鼠标进出恢复逻辑不变，事件 lambda 加 `_ =>`。
  - 其余触碰：`TryGetModel` 的 `_model` 与 `TabSetEnableMaximize`/`SplitterSize` 仍在模型；`_buildMenu` 幂等计数不变；`TryGetRoot` 为 `DockingManager` 首个 UIElement 子视图（`ExtendedLayoutView : FlexLayoutView : Panel`）。注释里旧类型名同步为 0.23 名称（`NativeChromeWindow.cs:178/313` 两处历史注释顺带更名）。
- 窄测 `tests/Mew.Host.Tests/MewDockShellTests.cs`：既有 20 项仅改定位（`CaptionType` → `Aprillz.MewUI.MewDock.Controls.DockCaption`，父类型名 `FlexTabSetView` → `DockGroupView`），断言语义不变；新增 2 项：`Tune_0_23样式覆盖_新类型控件无边框且分隔条去grip`（真实无头 DockingManager 断言 `DockGroupView` BorderThickness=0/CornerRadius=0/BorderBrush A=0、`DockTabButton` BorderThickness=0/BorderBrush A=0/MinHeight=20、`DockSplitter` BorderBrush A=0、`ExtendedBorderBar` BorderBrush A=0 且保留背景 A≠0）、`Tune_0_23文档tab关闭按钮接线_默认glyph隐藏并关闭命中测试`（文档 tab `_ownLayout` 内 Button glyph 初始 IsVisible=false、IsHitTestVisible=false、`ConfiguredTabCloseCount > 0`，工具 tab `_ownLayout=null` 不误接）。
- 验证：`dotnet build Mew.slnx` → Build succeeded，0 Error / 仅既有 NU1903；`dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell` → **Failed 0 / Passed 22 / Skipped 0 / Total 22 / Duration 144 ms**（既有 20 项全绿 + 新增 2 项）。
- #253 核对：issue `closed/completed`（2026-09-28，确认含于 v0.22.0），本仓 `5b6c03f` 已恢复三处 ToolTip（`WorkbenchView.cs:396`、`TitleBarBuilder.cs:54`、`PluginHostApp.cs:247` 当前仍在），源码无摘除注释/无新 workaround；本轮不改 ToolTip。
- 仅真机可验：边框/背景/细化分隔条实际像素观感、DockCaption Options 菜单点击、文档 tab 悬浮显隐与 tab 宽度、分隔条光标/拖动、最大化按钮不渲染（已由模型 flag+隐藏双保险）；WSL 只能验属性与接线。本票未自行勾选验收项。
- 提交：`fix(workbench): 票 02 MewDockShell 适配 0.23 结构与反射点`（SHA 见 `git log --grep="票 02"`）。

> 协调者收口（2026-12-16，合并 `9190d88`）：可用命令验的验收项已勾（窄测 22/22、Host 5 失败/178 通过、Launcher 2 失败/102 通过 均与基线失败清单逐条一致、`dotnet build Mew.slnx` 0 error / 2 既有 NU1903、`AppVersion = v0.4.0`）。Windows AOT 发布与真机走查清单在 `spec.md` 与票 03/04（待 owner）。
