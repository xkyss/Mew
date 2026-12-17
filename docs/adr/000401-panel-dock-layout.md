# 底部面板停靠位置：Panel 左缘靠活动栏、侧边栏止于 Panel 上沿

**Status:** Proposed

> **一句话定调：底部面板（Panel）与左侧边栏（Side Bar）同属 MewDock 的 pinned dock，只需把 Panel 的 dock rank 排到 Side Bar 之外（更靠外先切分），就能让 Panel 横跨活动栏右侧到窗口右缘、而 Side Bar 止于 Panel 上沿；改动收在 `MewDockShell` 的幂等 adapter 内，不动外层 Grid、不改 MewUI/MewDock 包、不改 Workbench 公开 API。**

## Context

### 需求与已确认布局口径

owner 原话（逐字）：

```text
项目: Mew
版本: 0.4.1
任务: `Panel`停靠位置调整
模式: 全完成
需求: 
1. 从目前的与主编辑区对齐, 修改为: 左侧靠活动栏, 右侧靠边(同现在); 你画个示意图跟我确认(包括修改前和修改后的)
```

协调者已出示意图，owner 回复「确认，按此开工」：

- **修改前**：底部面板（Panel）左缘与主编辑区左缘对齐（即侧边栏右侧开始），右缘贴窗口右边；侧边栏占满高度。
- **修改后**：底部面板（Panel）左缘靠活动栏（即从活动栏右侧开始，横跨侧边栏 + 编辑区下方），右缘照样贴窗口右边；侧边栏止于 Panel 上沿。
- 标题栏、活动栏（48 DIP 竖栏）、状态栏位置与尺寸不变；右侧贴边同现在。

### 现有事实（代码/命令已核实）

- **外层 Grid 位置**：`src/Mew.Workbench/WorkbenchView.cs:246-257` 的 `BuildShell` 是 `Rows("*,Auto")` + `Columns("Auto,*")`：活动栏在 `(0,0)`、`DockingManager` 在 `(0,1)`、状态栏在 `(1,0)` 跨两列。因此 docking 区域（进而 Panel）天然从活动栏右侧开始、到窗口右缘结束；活动栏宽度 48 见 `WorkbenchView.cs:343` / `:354` / `:369` / `:375`。**外层 Grid 不需要改。**
- **五区停靠注册**：`WorkbenchView.cs:277` 注册侧边栏 `AddToolPane(..., DockEdge.Left, ...)`、`:282` 注册文档 `AddDocumentPane(...)`、`:287` 注册底部面板 `AddToolPane(..., DockEdge.Bottom, ...)`；运行期显隐经 `ApplyToolPane`（`WorkbenchView.cs:203-223`，底部在 `:134`、侧边栏在 `:162`）增删窗格。
- **Tune 调用节奏**：`WorkbenchView.cs:59`（首次停靠/恢复布局后、进入外壳前）、`:69`（每次 `docking.Changed`）、`:109`（外壳与初始 tabset 就绪后）调用 `MewDockShell.Tune()`。
- **MewDock 0.23.0 布局排序机制**（`Aprillz.MewUI.MewDock 0.23.0` 经 `ilspycmd -p` 还原到 `/tmp/mewdock-023/decomp` 核实）：
  - `DockingManager` 的 `_model` 为 `ExtendedDockModel`；每个 pinned 边（Left/Right/Top/Bottom）在 `Model.Layouts` 里各有一个 internal `DockLayout`（`Edge` + `DockRank` + `Size`），`DockLayout.DockRank` 的 setter 会触发 `PlacementChanged`。
  - `ExtendedLayoutView.ReserveDocks`（`Aprillz.MewUI.MewDock.Extended/ExtendedLayoutView.cs:146-163`）按 `DockRank` 升序排序后依次 `Carve`：**rank 越小越靠外、先从完整 docking 矩形上切走**。当前 `ExtendedDockModel.NextDockRank`（`ExtendedDockModel.cs:250-277`）：Left/Right 属 `outer=true` 取现有最小 rank - 1，Top/Bottom 取现有最大 rank + 1。因此默认（先加 Left 后加 Bottom）Left rank 0、Bottom rank 1 → 先切 Left（侧栏占满高度），再在剩余区域切 Bottom（Panel 左缘 = 侧栏右缘 = 编辑区左缘），即 owner 描述的「修改前」。
  - 同一机制下把 Bottom 的 `DockRank` 调到比 Left 更小（交换两者 rank），切分顺序变成先 Bottom（横跨 docking 全宽）再 Left（只剩 Panel 上方的剩余区域）→ 正好对应 owner 确认的「修改后」：Panel 左缘 = docking 左缘 = 活动栏右侧、右缘 = docking 右缘；侧边栏在 Panel 上方的剩余区域结束。
  - `DockingManager.LoadLayout`（`DockingManager.cs:131`）/`SaveLayout`（`:154`）与 `JsonSubLayout.DockRank`（`Aprillz.MewUI.MewDock.Model.Json/JsonSubLayout.cs`）公开可序列化 rank；旧 `layout.json` 会带着旧顺序（Left 0 / Bottom 1）恢复。
- **MewDockShell 边界**：`src/Mew.Workbench/MewDockShell.cs:45-59` 的 `Tune()` 已收敛全部 MewDock 反射不停顿调参并声明「幂等、可安全反复调用」契约（ADR-000205）；`TryGetModel()` 在 `MewDockShell.cs:150` 反射 `_model`；现有 `DisableTabSetMaximize`（`:313`）等读取模型属性。本版新增的 `DockLayout.DockRank` / `Model.Layouts` 触碰属于 MewDock 内部，按 ADR-000205 应留在 `MewDockShell`。
- **本仓只有 Left / Bottom 两种停靠边**：`rg "DockEdge\.(Right|Top)" src tests` 无生产代码命中（`src/Mew.Workbench/WorkbenchView.cs` 仅 `Left`/`Bottom`；`Workbench.cs:169` 只用 `AddDocumentPane`；Launcher 不改停靠边）。浮动/自动隐藏由 `DockPane.Float()`/`Unpin()`/`Pin()` 触发（`Aprillz.MewUI.MewDock/DockPane.cs`）。
- **持久化**：`src/Mew.Workbench/WorkbenchLayout.cs:15` 布局存 `%APPDATA%/Mew/layout.json`，`:19` 呈现状态存 `presentation.json`；`WorkbenchView.Build` 在 `:43` 调 `LoadLayout` 恢复。
- **版本账本**：`.scratch` 最大现存目录 `v0.4.0-mewui-upgrade`，`docs/adr` 最大编号 `000400-01`；`src/Mew.Host/MewHost.cs:19` 当前 `AppVersion = "v0.4.0"`；`docs/adr/README.md` 最后一行是 `000400-01`。
- **依赖锁版**：四工程（`src/Mew.Host/Mew.Host.csproj:25-26`、`src/Mew.Workbench/Mew.Workbench.csproj:15-16`、`src/Mew.PluginHost/Mew.PluginHost.csproj:24-25`、`src/Mew.Launcher/Mew.Launcher.csproj:26-27`）均引 `Aprillz.MewUI 0.23.0` + `Aprillz.MewUI.MewDock 0.23.0`；本版不动版本与包。
- **Ruova 引用面**：Ruova 通过 `ProjectReference` 引用 `Mew.Workbench`（工作区符号链接 `Ruova/Mew -> /home/xkyii/code/Mew`）；本版不新增/不修改 `Mew.Workbench` 公开接口（归一化做成 `Tune()` 内私有逻辑），Ruova 仅因共用 Workbench 布局行为而继承新口径，编译不受影响。
- **WSL 无法真机验证**：真实窗口像素、拖动分隔条、自动隐藏展开条/浮动、Windows AOT 发布须 owner Windows 真机走查。

## Considered Options

- **维持现状（Panel 与编辑区左对齐、侧栏占满高度）**：无改动风险，但不符合 owner 已确认的新布局口径。→ 未选。
- **改造 `WorkbenchView.BuildShell` 外层 Grid 或引入两个 DockingManager**：Panel 与 Side Bar 都是同一个 `DockingManager` 的停靠组，靠外层 Grid 拆不开两者的上下关系；拆两个停靠管理器会丢失跨区拖拽/停靠、布局持久化与自动隐藏语义。→ 未选。
- **改 MewUI/MewDock 包、fork 或等上游公开 dock rank API**：违反 ADR-000101-01 锁版与「不改包」既定约束，且上游当前无此公开入口，阻塞交付。→ 未选。
- **在 `WorkbenchView` 读写布局 JSON 强行改写 `dockRank` 后 `LoadLayout`**：可行但每次调整都会 detach 句柄/重建视图、丢活动态，还要在 Workbench 层复制 MewDock JSON 结构；且运行期打开/关闭面板仍需反复往返。→ 未选。
- **在 `MewDockShell.Tune()` 内反射归一化 `DockLayout.DockRank`（选定）**：单文件、幂等、不改包、不改公开 API、不改外层 Grid，且天然覆盖旧布局恢复与运行期重开面板；代价是多一个 MewDock internal 反射触点（已收在 adapter 并纳入升级核对）。→ 见下。

## 决策

1. **布局不变量**：当侧边栏（Left dock）与底部面板（Bottom dock）同时存在时，必须满足 `Bottom.DockRank < Left.DockRank`，使切分顺序为「先 Bottom 横跨 docking 全宽，再 Left 占据 Panel 上方剩余区域」。结果：Panel 左缘 = docking 左缘（活动栏右侧）、右缘 = 窗口右缘；Side Bar 与 Editor Area 的底边止于 Panel 上沿（分隔条之上）；标题栏、活动栏（48 DIP）、状态栏位置与尺寸不变。
2. **实现落点与形状**：在 `MewDockShell` 内新增私有归一化逻辑（由既有 `Tune()` 调用，不新增公开 API）：经既有 `TryGetModel()` 反射取 `Model`，反射 `Layouts` 找到各 `DockLayout`（按 `Edge` 匹配目标 Left/Bottom），仅当两者都存在且 `Left.DockRank < Bottom.DockRank` 时**交换两者 `DockRank`**（保留相对其它边/同边排序语义，不引入新数值尺度）；通过 `DockRank` 属性 setter 赋值（`DockLayout` 自身触发 `PlacementChanged`，驱动视图重排，不触发 `docking.Changed` 故不会递归）。反射类型/属性缺失时按现有 `Tune` 惯例安全跳过，不抛异常；几何测试会拦截漂移。
3. **持续幂等**：归一化在每次 `Tune()` 全量执行并天然幂等（已满足不变量则 no-op）；覆盖首次构建（默认窗格左后右/底）、`LoadLayout` 恢复旧 `layout.json`、`docking.Changed` 后新窗格创建、关闭后重开侧栏/面板、自动隐藏后重新停靠（`Unpin` 删除 dock layout，`Pin` 重建时 MewDock 默认给回旧顺序，下一次 `Tune` 再归位）。仅一侧存在时 no-op（面板隐藏时侧栏自然铺满高度；侧栏隐藏时面板仍从活动栏右侧横贯）。
4. **持久化兼容**：不改 `layout.json` 格式与 `WorkbenchLayoutStore`；旧布局文件加载后在内存里归一化，下一次 `docking.Changed` 写盘时自然带上新 rank，不额外强制写盘；`presentation.json` 不变。
5. **边界与零回归**：不改 `WorkbenchView` 的外层 Grid、活动栏/状态栏构建、区域显隐/布局恢复/关闭未知窗格/内容缓存协调语义；不改 `MewDockShell` 现有全部调参（无边框样式、最大化禁用、细分隔条、标题栏 pin 全藏、Options/组菜单剪枝、tab 关闭悬浮、分隔条光标——v0.3.5/v0.4.0 修复均保持）；不改自动隐藏/浮动/关闭/拖拽规则；不改 MewUI/MewDock 包版本；不改 `Workbench`/`MewDockShell` 公开接口；不扩到右侧/顶部停靠（本仓无入口）。
6. **测试接缝**：沿用无头真实控件先例（`tests/Mew.Host.Tests`，xUnit 串行配置），新增 `WorkbenchPanelDockLayoutTests`：以真实 `Workbench.Build()` / 真实无头 `DockingManager` 在固定尺寸下 `Measure` + `Arrange`，断言面板/侧栏/编辑器相对活动栏与窗口的几何关系（外部行为，不写死内容数量、不做像素断言）；涵盖默认构建、旧布局恢复、关闭重开/自动隐藏后停靠；既有 `MewDockShell` 窄测必须保持全绿。
7. **版本与文档**：版本 `v0.4.1`，ADR 编号 `000401`，PRD 目录 `.scratch/v0.4.1-panel-dock/`；收口票单行提升 `src/Mew.Host/MewHost.cs:19` 的 `AppVersion = "v0.4.1"`，`Directory.Build.props` 的 0.2.1 不动；本 ADR 先以 Proposed 落盘，Windows 真机走查通过后由协调者/owner 转 Accepted。

## Consequences

- 底部面板左缘与活动栏右侧对齐、横跨侧边栏与编辑区下方；侧边栏与编辑区止于面板上沿（分隔条之上）；面板右缘仍贴窗口右缘。
- 旧用户 `layout.json` 无需手工删除；打开即按新口径排布，下一次布局变更后写盘即带新 rank。
- `MewDockShell` 反射触点新增 `Model.Layouts` / `DockLayout.Edge` / `DockLayout.DockRank`，须列入下次 MewUI 升级的反射核对清单（ADR-000205）；若上游改名/改语义，布局窄测会立刻变红。
- `Mew.Workbench` 公开 API 无变化，Ruova 编译不受影响；Ruova 使用 Workbench 时将继承同一底部面板布局口径（属于共享框架行为变更）。
- 新增窄测覆盖几何不变量与动态状态；WSL 无头验证不免除 Windows 真机走查（真实窗口像素、拖动分隔条、面板自动隐藏/浮动/恢复布局）。

## Alternatives Rejected

见 Considered Options：维持现状（不符合已确认布局）、改外层 Grid/拆两个 DockingManager（拆不开同一模型且丢停靠语义）、改包/等上游（违反锁版且阻塞）、JSON 往返 `LoadLayout`（重建视图且复制内部结构）。

## 实现记录（2026-12-17）

- 按决策 1/2/3/4/5 落地：`MewDockShell.Tune()` 新增私有 `NormalizeBottomDockOrder()`（反射 `Model.Layouts` / `DockLayout.Edge` / `DockLayout.DockRank`，Left 与 Bottom 同时存在且 `Left.DockRank < Bottom.DockRank` 时交换；否则 no-op；反射成员缺失安全跳过）；未改外层 Grid、`layout.json` 格式、MewUI/MewDock 包版本、`Mew.Workbench` 公开 API 与既有 `Tune()` 调参。提交：票 01 `b215055`、票 02 `07c604f`、票 03 `8dd26fd`。
- 实测发现（既有行为，非本版引入）：MewDock 0.23 在每个空 pinned 边上保留空 `ExtendedBorderBar`（`DockTabStrip` 26 DIP + splitter 3 DIP = 29 DIP），docking 内容区相对 docking 左缘/状态栏上沿内缩 29 DIP（v0.4.0 已存在）。经协调者 2026-12-17 确认口径 A：测试断言以 docking 内容区左缘（= 侧栏左缘）验收，本版不扩范围去收空边缘条，空边缘条是否后续收掉留 owner 真机决定；本 ADR 决策不放宽，仅记录该既有内缩与验收口径。
- 测试证据（WSL 无头）：`dotnet build Mew.slnx` 0 Error / 2 既有 NU1903；`WorkbenchPanelDockLayout` 7/7 通过、`MewDockShell` 22/22 通过；全量 `Mew.Host.Tests` Total 191 / Passed 186 / Failed 5（与基线 5 条逐条相同，新增 7 项通过）、`Mew.Launcher.Tests` Total 104 / Passed 102 / Failed 2（与基线相同）。真实窗口像素/分隔条拖动/自动隐藏展开条/浮动/AOT 仍待 Windows 真机走查；Status 保持 Proposed。
