# v0.4.0 MewUI 0.23.0 升级规格

Status: ready-for-agent

> 版本: v0.4.0
> 对应 ADR: `docs/adr/000400-01-mewui-023-upgrade.md`（Proposed，修订 ADR-000101-01 锁定版本号）
> 输入（owner 原话）: 项目 Mew / 版本 0.4.0 / 任务「更新依赖MewUI版本到`0.23.0`」/ 模式 全完成 / 需求「更新依赖MewUI版本到`0.23.0`」「参考: https://github.com/aprillz/MewUI」

## Problem Statement

MewUI 0.23.0（2026-12-13 发布，`Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock` 同步）相对当前锁定版本 0.22.1 有三类影响：

1. **核心 Breaking API 命中仓库源码**（以 0.23.0 编译器实测为准）：`UIElement.RenderSubtree` 移除（`NativeChromeWindow.AlphaTextPanel` CS0115）；`MouseEnter`/`MouseLeave` 事件由 `Action` 改为 `Action<MouseEventArgs>`（`LauncherModule.cs:677-680` ×4、`MewDockShell.cs` ×2，CS1593）；弃用 `MenuItem.Menu(menu)`（`TitleBarBuilder.cs:64` CS0618，改 `SubMenu(menu)`）。其余 Breaking 条目（GlobalAlpha/ResolveInheritedValue/ProgressRing/NumericUpDown/NavigationList/SegmentButton/ViewBox/Popup.ShowAt/IPopupOwner/ItemsPresenterMode/FixedHeightPresenter/ItemsControl.ItemHeight 等）经 grep 核实本仓库未直接使用。
2. **MewDock 0.23.0 结构级重写**：0.22.1 的 internal `FlexTabSetView`/`FlexTabButton`/`FlexSplitter`/`Extended.DockCaption` 变为 public `DockGroupView`/`DockTabButton`/`DockSplitter`/`Controls.DockCaption`；`DockStyles` 从 `FlexLayoutView.StyleSheet` 移入 `DefaultStyles`，`FlexLayoutView` 不再自带样式表；`DockTabButton` 不再有 `_closeButton` 字段（默认内容 `_ownLayout` 里放 `DockGlyphButton{Kind=TabClose}`，模板用 `_closePart`）；`DockSplitter.IsColumnAxis` 改 internal；`_buildMenu` 与 `_maximizeButton` 字段仍在。`MewDockShell` 现有反射点与新结构不一致，未适配前窄测 20 项中 9 项失败。
3. **行为变化**：① 0.23 样式层叠改为默认样式的状态 trigger 不再被应用 setter 压掉（影响 MewDockShell 的无边框/细线覆盖样式）；② 系统注销/关机现在触发窗口 `Closing`，可被取消（`PluginHostApp` 无脑 `e.Cancel = true` + `HideToTray()` 会拒绝关机）；③ 纯视觉差异（菜单/列表/树/日历内边距 4 DIP、ScrollBar Thumb 跟随 CornerRadius、菜单外观、键盘导航焦点框等）。

## 测试基线三件套（owner 给定，WSL）

- 当前全量用例数：`Mew.Host.Tests` 总 181（176 通过 / 5 失败）；`Mew.Launcher.Tests` 总 104（102 通过 / 2 失败）。
- 当前失败：7 条，均为缺 Windows 原生依赖（`SHELL32.dll` 等）：HostComposition ×2、PluginDllLoader ×1、PluginHostComposition ×2、LauncherModule ×2。
- 耗时：实现期只跑窄测（`MewDockShell` 约 0.1–0.2s）；全量在票 04 跑一次并记录两工程实际耗时（历史同规模 Host 约 7s、Launcher 约 1s）。**基线不做 A/B 双跑**，票 04 只与上述失败清单 diff，判定「无新增失败」。
- **窄测命令**：`dotnet build Mew.slnx && dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell`

## Solution

四工程两包同步精确升 0.23.0；清零 3 类源码断点/弃用警告；按 0.23 MewDock 结构重写 `MewDockShell` 反射/样式适配并更新+补充窄测；`PluginHostApp` 用 `Application.ShutdownRequested` 保留系统关机语义；`AppVersion` → `v0.4.0`；ADR 000400-01 + 锁版 ADR 注记 + ADR 索引 + spec/票据/走查清单；Windows AOT 发布与手工走查为验收硬门槛（测试绿不免除）。

## User Stories

1. As 框架主人, I want 四个工程的 `Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock` 同步精确升到 0.23.0, so that 拿到 0.23 的 MewDock 公开/样式能力与核心修复且升级仍是 ADR-000101-01 的显式决策。
2. As 用户, I want 编译零错误零新增警告（保留既有 2 条 NU1903）, so that 升级没有源码层残留断点/弃用 API。
3. As 用户, I want 五区/标题栏/标题栏菜单/停靠/自动隐藏展开条/Tab 关闭悬浮/分隔条/最大化按钮的行为与观感与 0.22.1 一致, so that 升级无感。
4. As 用户, I want 用户点窗口 ×/Alt+F4 仍隐藏到托盘，而系统注销/关机不被扩展主机拒绝, so that 0.23 的 `Closing` 新语义不造成关机回归。
5. As 框架主人, I want MewDockShell 全部反射点按 0.23.0 新结构核对并适配, so that 适配层单边界（ADR-000205）延续且下一次升级有基线。
6. As 框架主人, I want 既有 MewDockShell 20 项窄测全部绿（只改定位/字段不改断言语义）+ 新增样式/反射窄测, so that 类型/字段/样式漂移能在 WSL 立即变红。
7. As 框架主人, I want MewUI #253 ToolTip 绕过状态核实并记为已退役, so that 旧票据不再误导下一轮升级。
8. As 文档读者, I want ADR-000400-01（Proposed）、ADR 索引、ADR-000101-01 修订注记、spec 与 Windows 走查清单齐备, so that 决策可追溯。
9. As 用户, I want 托盘悬停提示/关于显示 `v0.4.0`, so that 版本唯一来源与历史先例一致。
10. As 框架主人, I want 明确评估 Ruova 仍锁 0.22.1 的兼容风险（本单不动 Ruova）, so that owner 可安排后续跨仓票。

## Implementation Decisions

- **目标 0.23.0**：只升两个 MewUI 包，均精确锁 `0.23.0`；四工程同步；不取中间版本（0.22.1 已是本仓基线）；不新增包、不采用 0.23 新特性（Headless/TrayIcon/SystemBackdrop/KeySequence/模板定制等留后续票）。
- **API 迁移（票 01）**：
  - `NativeChromeWindow.AlphaTextPanel`：`OnRender` 末尾 `context.EnableAlphaTextHint = true`，`OnRenderOverlay` 开头设 false；不再覆盖 `RenderSubtree`。
  - `MouseEnter`/`MouseLeave` lambdas：`() =>` → `_ =>`（LauncherModule 4 处、MewDockShell 2 处）。
  - `TitleBarBuilder.SubMenu` helper：`.Menu(subMenu)` → `.SubMenu(subMenu)`。
- **行为迁移（票 01/02）**：
  - `PluginHostApp`：`window.Loaded` 里订阅 `Application.Current.ShutdownRequested += _ => systemShutdown = true`；`window.Closing` 在 `systemShutdown` 时直接 return（允许关闭），否则 `e.Cancel = true; window.HideToTray();`。
  - `MewDockShell` 样式：`DisableDockZoneBorders` 在 `TryGetRoot()` 根 `FlexLayoutView` 上确保 `StyleSheet`（null 则 new 并赋值）；注册新类型规则 `Controls.DockGroupView`、`Extended.ExtendedBorderBar`、`Controls.DockTabButton`、`Controls.DockSplitter`。`DockGroupView`/`DockTabButton`/`DockSplitter` 的样式 `OverridesDefaultStyle = true` 并复刻旧有效样式（Tab 样式额外补 `MinHeight = 20`，旧构造器里设的）；`ExtendedBorderBar` 保留默认样式，加一条 `Match = VisualStateFlags.None` 的无条件 `StateTrigger` 把 `BorderBrush` 设透明压掉默认 Active trigger。`Localize` 字符串表成员不变。
  - `MewDockShell` 反射：`DockCaption` 类型名 → `Aprillz.MewUI.MewDock.Controls.DockCaption`（`HideCaptionPinButtons`/`PruneToolCaptionMenus`）；`HideMaximizeButtons` 类型 → `DockGroupView`，`_maximizeButton` 字段不变；`WireSplitterCursors` 类型 → `DockSplitter` 且 `IsColumnAxis` 反射加 `BindingFlags.NonPublic`（新 `DockSplitter` 自身也会在 init 设同值 Cursor）；`ConfigureTabCloseHover` 类型 → `DockTabButton`，反射取 `_closePart`（模板，默认 null）或 `_ownLayout`（私有 `DockPanel?`）第一个 `Button`（默认 `DockGlyphButton{TabClose}`），悬浮隐藏/恢复 glyph 与命中开关逻辑不变，事件 lambda 加 `_ =>`。
- **#253 处置**：上游 0.22.0 已修（issue closed 2026-09-28）；本仓 `5b6c03f` 已恢复三处 ToolTip（`WorkbenchView.cs:396`、`TitleBarBuilder.cs:54`、`PluginHostApp.cs:247`）；本单只核对、不改 ToolTip 调用，ADR 标记旧绕过退役。
- **版本与文档（票 03）**：`src/Mew.Host/MewHost.cs:19` `AppVersion` → `v0.4.0`；`docs/adr/000400-01-mewui-023-upgrade.md`（Proposed）+ `docs/adr/README.md` 索引 + `docs/adr/000101-01-lock-mewui-version.md` 顶部修订注记；spec/走查清单；`README.md` 无 MewUI 版本说明不改；`Directory.Build.props` 0.2.1 不动。
- **收口（票 04）**：全量 `Mew.Host.Tests` + `Mew.Launcher.Tests` 各跑 1 次，与基线 5+2 对照；`dotnet build Mew.slnx` 0 error；回填各票 Comments/实现结果/报告；**不自行勾票**（协调者收口勾选）。

## Testing Decisions

- **接缝**：沿用 `tests/Mew.Host.Tests/MewDockShellTests.cs`（真实无头 `DockingManager` + 反射取控件，先例 v0.2.5/v0.3.5）；不模拟真机窗口/像素。
- **既有 20 项**：只改 0.23.0 结构变化导致的定位（Caption 类型名 → `Controls.DockCaption`，父类型名 `FlexTabSetView` → `DockGroupView`，close 反射路径由 `_closeButton` 变为 `_ownLayout`/`_closePart`），断言语义保持；必须全绿。
- **新增窄测（票 02）**：在真实无头 `DockingManager` 上 `shell.Tune()` 后验证样式覆盖真实作用于新类型（`DockGroupView`/`DockTabButton`/`DockSplitter`/`ExtendedBorderBar` 的 BorderBrush 透明或 Tab 背景基色）；验证 `ConfigureTabCloseCount > 0` 且文档 tab 的关闭按钮在 `_ownLayout` 内被接线；不写死控件数量、不用固定 sleep。
- **测试命令**：窄测 `dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell`；构建 `dotnet build Mew.slnx`（0 error，允许既有 2 条 NU1903，要求无新增警告/CS0618）；全量 `dotnet test tests/Mew.Host.Tests --no-build` 与 `dotnet test tests/Mew.Launcher.Tests --no-build`（票 04 各 1 次）。
- **真机边界（Windows）**：WSL 只能编译 + 无头单测；MewUI 的样式/主题/窗口/弹层/托盘/热键/AOT 发布必须 Windows 真机走查，见 Further Notes 清单。

## Out of Scope

- 不改 Ruova 仓库（仅评估风险写报告 ★）。
- 不采用 MewUI 0.23 新特性、不新增 NuGet 包、不改主题/模板体系。
- 不改 `Directory.Build.props` 的 `<Version>0.2.1</Version>`；不改旧版本归档 ADR/`.scratch`（除在 `000101-01` 顶部加修订注记）。
- 不 push、不碰 `main`、不自行建/删 worktree、不自行合回 develop、不自行勾票。
- 不做 `NativeChromeWindow` 模板/主题回退逻辑重构；不为了过编译糊掉行为。

## Further Notes

- 测试基线（WSL，owner 给定）：`Mew.Host.Tests` 5 失败 / 176 通过，`Mew.Launcher.Tests` 2 失败 / 102 通过；失败均为 Windows 原生依赖（HostComposition ×2、PluginDllLoader ×1、PluginHostComposition ×2、LauncherModule ×2）。
- 版本号唯一来源 `src/Mew.Host/MewHost.cs:19`，本版 `v0.4.0`；`Directory.Build.props` 0.2.1 不动。
- 实现结果（票 03，WSL）：
  - 包版本：四工程两包均 `0.23.0`；`dotnet restore Mew.slnx` 成功。
  - API/行为迁移：`NativeChromeWindow.AlphaTextPanel` 改 `OnRender`/`OnRenderOverlay` 包裹 `EnableAlphaTextHint`；`MouseEnter/MouseLeave` 6 处 lambda 加 `_ =>`；`TitleBarBuilder` `.Menu`→`.SubMenu`；`PluginHostApp` 订阅 `ShutdownRequested` 放行系统关机。`dotnet build Mew.slnx` → 0 Error，仅既有 2 条 NU1903（restore+build），零 CS0115/CS1593/CS0618。
  - MewDockShell 适配：`DisableDockZoneBorders` 在根 `FlexLayoutView` 新建/复用 `StyleSheet`，Define 4 条新类型规则后再赋给根（借 setter `InvalidateDescendantStyles` 重解析）；`DockGroupView`/`DockTabButton`/`DockSplitter` 用 `OverridesDefaultStyle=true` 复刻旧覆盖（Tab 补 `MinHeight=20`），`ExtendedBorderBar` 保留默认样式+无条件 trigger 压 BorderBrush；`DockCaption`/`DockGroupView`/`DockTabButton`/`DockSplitter` 类型名与反射字段全部对到 0.23.0 新结构（`_maximizeButton`/`_buildMenu` 仍在，关闭悬浮改走 `_closePart`/`_ownLayout`）。
  - 窄测：`dotnet build Mew.slnx && dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell` → Failed 0 / Passed 22 / Total 22 / Duration 144 ms（既有 20 项适配后全绿 + 新增 2 项样式/关闭悬浮窄测）。
  - #253：上游 0.22.0 已修、本仓 `5b6c03f` 已恢复三处 ToolTip；本轮核对三处仍在（`WorkbenchView.cs:396`、`TitleBarBuilder.cs:54`、`PluginHostApp.cs:247`），不再摘除/恢复。
  - 版本与文档：`src/Mew.Host/MewHost.cs:19` `AppVersion` = `v0.4.0`；ADR-000400-01（Proposed）+ ADR 索引 + ADR-000101-01 修订注记；`Directory.Build.props` 0.2.1 未动；README 无 MewUI 版本号说明未改。
  - 收口全量（票 04，各跑 1 次）：`dotnet test tests/Mew.Host.Tests --no-build` → Failed 5 / Passed 178 / Skipped 0 / Total 183 / Duration 4 s（wall 5.58 s）；5 条失败与基线逐条相同（HostComposition ×2、PluginDllLoader ×1、PluginHostComposition ×2，均缺 `SHELL32.dll`）；比基线多的 2 条通过即新增 2 项窄测（176→178；总 181→183），**无新增失败**。`dotnet test tests/Mew.Launcher.Tests --no-build` → Failed 2 / Passed 102 / Skipped 0 / Total 104 / Duration 390 ms（wall 1.28 s）；2 条失败与基线逐条相同（LauncherModule ×2，缺 `SHELL32.dll`），**无新增失败**。`dotnet build Mew.slnx` → 0 Error / 2 Warning（仅既有 NU1903 restore+build）。交付报告：`.scratch/v0.4.0-mewui-upgrade/report.md`。
- 只真机可验：见下方清单。

### Windows 真机走查清单（v0.4.0，硬门槛）

- [ ] 按 `docs/run.md` 发布/启动双 exe（`Mew.Host` AOT + `Mew.PluginHost` JIT），产品可启动、无新崩溃
- [ ] 启动五区（活动栏/侧栏/编辑器区/底部面板/状态栏）布局与内容正常；布局持久化/重启恢复如旧
- [ ] 标题栏与自绘 chrome：拖动、双击最大化/还原、最小化/最大化/关闭按钮、标题文字与 alpha 文本正常（验证 `RenderSubtree`→`OnRender/OnRenderOverlay` 替换后标题栏文字不发虚不退色）
- [ ] 标题栏左区菜单栏（File/View/Help）、访问键、View 显隐项文本反转与点击正常；点击菜单项正常（`MenuItem.Menu`→`SubMenu` 迁移后）
- [ ] 主题循环切换（跟随系统/亮/暗）后五区/菜单/列表/标题栏颜色重绘正常；各控件默认样式状态（hover/pressed/selected/active）无异常边框
- [ ] 侧栏/底部面板标题栏：只剩 Options + Close（自动隐藏/停靠 pin 仍隐藏、不占位）；Options 菜单仅浮动/关闭；菜单操作生效
- [ ] 文档 tab 与工具 tab：tab 按钮无边框、未选中/选中背景区分正确；文档 tab × 按钮悬浮显示/隐藏且 tab 宽度不随悬浮变化；tab 右键菜单（含「在侧边栏定位」）正常
- [ ] 自动隐藏展开条：标题栏仍只剩 Options+Close（停靠 pin 隐藏），Options 仅浮动/关闭；停靠/浮动/关闭能力仍可经边缘条按钮右键/模型入口触发
- [ ] 分隔条：最细 3px、平时无 grip 线；分隔条悬停/拖动显示 accent 细高亮、光标方向正确（左右/上下缩放），拖动调整大小生效
- [ ] tabset 最大化/恢复按钮不出现；底部组头右键菜单仍只留浮动/关闭全部（无自动隐藏/关闭）
- [ ] 托盘悬停提示显示「Mew Launcher — v0.4.0」；关于对话框显示 Mew Launcher v0.4.0；托盘打开/重启主界面、退出正常
- [ ] 全局热键（浮层呼出键与启动项热键）注册/触发/捕获改绑正常；浮层搜索与结果混排正常
- [ ] 快捷键/按键输入：字母/数字/功能键热键捕获正常；AltGr/标点键无异常（0.23 Key 值变化回归）
- [ ] MewUI #253 回归：悬停活动栏按钮/主题按钮出现 tooltip 后，单击按钮一次生效（不会只关 tooltip）
- [ ] 系统关机/注销（或 `shutdown /l` 等模拟）时扩展主机窗口正常关闭、不阻塞关机；用户点 ×/Alt+F4 仍隐藏到托盘（不退出进程）
- [ ] 插件页：设置→插件、插件日志、T2 插件加载/禁用、T3 独立插件行为正常
- [ ] 视觉差异确认（0.23 默认变化）：ContextMenu/ListBox/TreeView/Calendar 4 DIP 内边距、ScrollBar Thumb 圆角、菜单外观/勾选/分隔线、键盘导航焦点框仅键盘后出现 − 记录 owner 是否接受
- [ ] 若 `AOT` 发布或真机走查有失效项：按 `MewDockShell` 单文件边界修复并回填本清单/票据
