# 02: MewDockShell 适配 0.23 结构与反射依赖核对 + 窄测

**What to build:** 核对并适配 MewDock 0.23.0 结构重写后 `src/Mew.Workbench/MewDockShell.cs` 的全部反射/样式触点：`DockCaption` → `Aprillz.MewUI.MewDock.Controls.DockCaption`（`_buildMenu` 字段、pin 按钮 tooltip 判定、`MewUIDockString` 成员核对）；`FlexTabSetView`→`DockGroupView`（`_maximizeButton` 字段仍在）；`FlexTabButton`→`DockTabButton`（无 `_closeButton`，改从 `_closePart` 或私有 `_ownLayout` 内第一个 Button 接线关闭悬浮）；`FlexSplitter`→`DockSplitter`（`IsColumnAxis` 变 internal，反射加 `NonPublic`）；`DisableDockZoneBorders` 在根 `FlexLayoutView` 确保 `StyleSheet` 并向新类型注册无边框/细线覆盖样式（`DockGroupView`/`DockTabButton`/`DockSplitter` 用 `OverridesDefaultStyle = true` 复刻旧样式、`DockTabButton` 补 `MinHeight=20`；`ExtendedBorderBar` 保留默认样式并用无条件 trigger 固定 BorderBrush 透明）。更新 `tests/Mew.Host.Tests/MewDockShellTests.cs` 的 0.23 类型名/字段定位（断言语义不动）并新增样式作用面/关闭悬浮窄测，既有 20 项 + 新增全部全绿。核对 MewUI #253 状态：上游 0.22.0 已修、本仓 `5b6c03f` 已恢复三处 ToolTip，本轮无 workaround 需再处理，在票/ADR 记退役。

**Blocked by:** 01: 两包升 0.23.0 + 破坏性 API/行为迁移

**Status:** ready-for-agent

- [ ] `DisableDockZoneBorders` 使用 0.23 新类型名并在根视图无 `StyleSheet` 时创建；`ZoneStylesApplied` 在空停靠为 false、添加窗格后重试成功
- [ ] `HideCaptionPinButtons`/`PruneToolCaptionMenus` 用 `Controls.DockCaption`；tooltip pin 判定（自动隐藏/停靠）与 Options 菜单剪枝（浮动/关闭保留、自动隐藏/停靠剪掉）行为不变
- [ ] `HideMaximizeButtons` 用 `DockGroupView._maximizeButton`；模型 `TabSetEnableMaximize`/`SplitterSize` 重申不变
- [ ] `WireSplitterCursors` 适配 `DockSplitter` + internal `IsColumnAxis`（或确认上游 init 已设同值光标）
- [ ] `ConfigureTabCloseHover` 适配 `DockTabButton` 的 `_closePart`/`_ownLayout` 关闭按钮，悬浮显隐 glyph/命中逻辑不变；`ConfiguredTabCloseCount > 0`
- [ ] 新增窄测证明 0.23 样式层叠下覆盖样式真实生效（DockGroupView/DockTabButton/DockSplitter/ExtendedBorderBar 的 BorderBrush 透明等）
- [ ] 窄测命令 `dotnet build Mew.slnx && dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell` 全绿（既有 20 + 新增，无失败）
- [ ] #253 核对记录：三处 ToolTip 当前行号存在、无摘除注释、无新 workaround

## Comments

- 待实施后回填：各反射点 0.22.1→0.23.0 对照、改动文件:行号、窄测命令与数字（Failed 0 / Passed N / Total N / 耗时）、`dotnet build Mew.slnx` 结果、仅真机可验项（视觉边框/悬浮/菜单/分隔条光标等）。
