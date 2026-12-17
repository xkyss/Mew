# v0.4.1 底部 Panel 停靠位置调整——采访记录（grill.md）

> 模式：只做规划（规划完后由协调者另派实现 worker；本 worker 不写实现、不派实现、不 push、不合 develop、不勾票）
> 版本：v0.4.1　ADR：`docs/adr/000401-panel-dock-layout.md`　PRD：`.scratch/v0.4.1-panel-dock/PRD.md`
> 分支：`xkyii/v0.4.1-panel-dock`

## 输入（owner 原话，逐字，不许改写）

```text
项目: Mew
版本: 0.4.1
任务: `Panel`停靠位置调整
模式: 全完成
需求: 
1. 从目前的与主编辑区对齐, 修改为: 左侧靠活动栏, 右侧靠边(同现在); 你画个示意图跟我确认(包括修改前和修改后的)
```

## 已与 owner 确认的布局口径（协调者已出示意图，owner 回「确认，按此开工」）

- **修改前**：底部面板（Panel）左缘与主编辑区左缘对齐（即侧边栏右侧开始），右缘贴窗口右边；侧边栏占满高度。
- **修改后**：底部面板（Panel）左缘靠活动栏（即从活动栏右侧开始，横跨侧边栏 + 编辑区下方），右缘照样贴窗口右边；侧边栏止于 Panel 上沿。
- 标题栏、活动栏（48 DIP 竖栏）、状态栏位置与尺寸不变；右侧贴边同现在。
- 上述即 owner 确认的范围上限；实现细节由本规划核实并自定（见「自问自答」与 ★ 项）。

## 现有事实（每条都由代码位置或已跑命令证明；写前已当场核实）

1. **外层 Grid 与五区位置**：`src/Mew.Workbench/WorkbenchView.cs:246-257` 的 `BuildShell` 用 `Rows("*,Auto")` + `Columns("Auto,*")`：活动栏 `(0,0)`、`docking` `(0,1)`、状态栏 `(1,0)` 跨 2 列。故 docking（进而 Panel）已被限制在活动栏右侧到窗口右缘之间；活动栏内部宽 48 见 `WorkbenchView.cs:343`/`:354`/`:369`/`:375`。**外层 Grid 无需改。**
2. **停靠注册顺序**：`src/Mew.Workbench/WorkbenchView.cs:277` 先 `AddToolPane(..., DockEdge.Left)`（侧边栏）、`:282` `AddDocumentPane(...)`（文档）、`:287` `AddToolPane(..., DockEdge.Bottom)`（底部面板）。运行期显隐走 `ApplyToolPane`（`:203-223`；底部调用在 `:134`、侧栏在 `:162`）。
3. **Tune 调用时机**：`WorkbenchView.cs:59`（首次构建/恢复布局后、进入外壳前）、`:69`（`docking.Changed` 处理器内）、`:109`（外壳与初始 tabset 就绪后）调用 `MewDockShell.Tune()`。
4. **MewDock 0.23.0 的停靠排序机制**（`ilspycmd -p ~/.nuget/packages/aprillz.mewui.mewdock/0.23.0/lib/net10.0/Aprillz.MewUI.MewDock.dll -o /tmp/mewdock-023/decomp` 实测核对）：
   - pinned dock 是 `Model.Layouts` 里的 internal `DockLayout`（`DockLayout.Edge` + `DockRank` + `Size`）；`DockRank` setter 触发 `PlacementChanged`（`decomp/Aprillz.MewUI.MewDock.Extended/DockLayout.cs:37-47`）。
   - `ExtendedLayoutView.ReserveDocks`（`decomp/Aprillz.MewUI.MewDock.Extended/ExtendedLayoutView.cs:146-163`）按 `DockRank` 升序依次 `Carve`，**rank 小 = 更靠外、先从完整 docking 矩形切走**。
   - 默认排序 `ExtendedDockModel.NextDockRank`（`decomp/Aprillz.MewUI.MewDock.Extended/ExtendedDockModel.cs:250-277`）：Left/Right 为 outer（取最小 rank - 1）、Top/Bottom 为 inner（取最大 rank + 1）。当前先 Left 后 Bottom → Left 0、Bottom 1 → 先切 Left（侧栏满高），再从剩余区域切 Bottom（Panel 从侧栏右缘开始），即「修改前」。交换两者 rank（Bottom < Left）→ 先切 Bottom（横跨 docking 全宽 = 活动栏右侧到窗口右缘），再切 Left（只剩 Panel 上方的剩余区域）=「修改后」。**机制可行，且无需外改 Grid。**
   - `DockingManager.LoadLayout`/`SaveLayout`（`decomp/Aprillz.MewUI.MewDock/DockingManager.cs:131`/`:154`）与 `JsonSubLayout.DockRank`（public）会把 rank 序列化/恢复；旧 `layout.json` 会带旧顺序加载。
5. **MewDockShell 边界与现状**：`src/Mew.Workbench/MewDockShell.cs:45-59` 的 `Tune()` 收拢全部 MewDock 反射调参并声明幂等契约（ADR-000205）；`TryGetModel()` 在 `MewDockShell.cs:150` 反射 `_model`；`DisableTabSetMaximize()` 在 `:313` 读取模型属性；现有 v0.3.5/v0.4.0 调参项（无边框样式、最大化按钮、标题栏 pin 全藏、Options/组菜单剪枝、tab 关闭悬浮、分隔条光标）都在 `Tune()` 链上。
6. **本仓只用 Left/Bottom 停靠边**：`rg -n "DockEdge\\.(Right|Top)" src tests` 无生产代码命中；`WorkbenchView.cs` 仅 Left/Bottom，`src/Mew.Workbench/Workbench.cs:169` 仅 `AddDocumentPane`。浮动/自动隐藏入口为 `DockPane.Float()`/`Unpin()`/`Pin()`（`decomp/Aprillz.MewUI.MewDock/DockPane.cs`）。
7. **持久化**：`src/Mew.Workbench/WorkbenchLayout.cs:15` 布局存 `%APPDATA%/Mew/layout.json`、`:19` 呈现状态存 `presentation.json`；`WorkbenchView.Build` 在 `:43` `LoadLayout` 恢复；`:59` 首次 `Tune()` 在 `LoadLayout` 之后。
8. **版本账本与依赖**：`.scratch` 最大现存版本 `v0.4.0-mewui-upgrade`，`docs/adr` 最大 `000400-01`；`src/Mew.Host/MewHost.cs:19` `AppVersion = "v0.4.0"`；`docs/adr/README.md` 末行 `000400-01`。四工程引 `Aprillz.MewUI 0.23.0` + `Aprillz.MewUI.MewDock 0.23.0`（`src/Mew.Workbench/Mew.Workbench.csproj:15-16`、`src/Mew.Host/Mew.Host.csproj:25-26`、`src/Mew.PluginHost/Mew.PluginHost.csproj:24-25`、`src/Mew.Launcher/Mew.Launcher.csproj:26-27`）。
9. **Ruova 引用面**：Ruova 通过 `ProjectReference` 引用 `Mew.Workbench`（工作区符号链接 `/home/xkyii/orca/workspaces/Ruova/Mew -> /home/xkyii/code/Mew`）。本规划不改 `Mew.Workbench` 公开接口（归一化为 `Tune()` 内私有逻辑），Ruova 编译不受影响；其 UI 因共用 Workbench 布局而继承新口径。
10. **测试基线（本工作区实测，`dotnet build Mew.slnx` 后）**：
    - `dotnet build Mew.slnx` → Build succeeded，**0 Error / 2 Warning**（仅既有 2 条 NU1903 `Microsoft.DotNet.ILCompiler 10.0.11`），耗时约 6.6–6.9 s。
    - `dotnet test tests/Mew.Host.Tests --no-build` → **Total 184 / Passed 179 / Failed 5 / Skipped 0，Duration 4 s，wall 约 5.5 s**；失败 5 条均为 WSL 缺 Windows 原生依赖：`PluginDllLoaderTests.Load_真实Launcher_作为T2加载成功`、`HostCompositionTests.Configure_真实Launcher加假模块_Build成功_五区含各模块贡献`、`HostCompositionTests.组装_跨模块停靠ID冲突_Build拒绝`、`PluginHostCompositionTests.PluginHost_真实Launcher_Build成功_五区含贡献`、`PluginHostCompositionTests.PluginHost_未Build前_可重复注册模块`。
    - `dotnet test tests/Mew.Launcher.Tests --no-build` → **Total 104 / Passed 102 / Failed 2 / Skipped 0，Duration 343 ms，wall 约 1.2 s**；失败 2 条均为 WSL 缺 Windows 原生依赖：`LauncherModuleTests.Configure_贡献五区与设置节_注册搜索源_Build通过`、`LauncherModuleTests.Configure_非SettingsService实现_仅按契约读写不崩溃`。
    - 并行/串行：`tests/Mew.Host.Tests/xunit.runner.json` 与 `tests/Mew.Launcher.Tests/xunit.runner.json` 均设 `"parallelizeTestCollections": false`、`"parallelizeAssembly": false`，实际为**串行**（无并行配置行）；两工程依次跑合计 wall 约 7 s。
    - **窄测命令**（新增布局测试落地后）：`dotnet build Mew.slnx && dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~WorkbenchPanelDockLayout`；既有适配层窄测：`dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell`。

## 注册点清单 / 触点清单（本需求不是加/删内容，但列清所有会被牵动的点）

1. `src/Mew.Workbench/MewDockShell.cs` —— 唯一实现改动点：`Tune()` 内私有 dock 排序归一化（反射 `_model` → `Layouts` → `DockLayout.Edge/DockRank`），幂等、无公开 API 变更。
2. `src/Mew.Workbench/WorkbenchView.cs` —— 预期**不改**（外层 Grid 已满足活动栏/状态栏/右侧贴边；`Tune()` 调用时机已覆盖构建/恢复/Changed）。仅作为位置事实来源。
3. `src/Mew.Workbench/WorkbenchLayout.cs` —— 预期**不改**（不改 `layout.json` 格式；旧 rank 在内存归一化）。
4. `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`（新建） —— 高位几何接缝测试；既有 `MewDockShellTests.cs` 保持全绿。
5. `src/Mew.Host/MewHost.cs:19` —— 收口票单行 `AppVersion` → `v0.4.1`；`Directory.Build.props` 的 0.2.1 不动。
6. 文档：`docs/adr/000401-panel-dock-layout.md`、`docs/adr/README.md`（规划已落盘）、`.scratch/v0.4.1-panel-dock/{grill.md,PRD.md,spec.md,issues/*.md}`；收口回填实现结果、测试数字与 Windows 真机清单。
7. 升级反射核对清单（ADR-000205 后果）：新增 `Model.Layouts` / `DockLayout.Edge` / `DockLayout.DockRank` 三个反射触点，下次 MewUI 升级须核对。

## 不做什么清单

- **本次改哪种模式/入口**：仅主窗口 Workbench 五区里 pinned 停靠的侧边栏（Left）与底部面板（Bottom）相对排布——通过 `MewDockShell.Tune()` 适配层在 `Workbench.Build()` 主界面生效；单测在 `tests/Mew.Host.Tests` 的无头 `Workbench.Build()`/真实 `DockingManager` 接缝。
- **明确不动哪些模式/入口**：标题栏/菜单栏/状态栏/活动栏（48 DIP）尺寸与位置；Right/Top 停靠（本仓无入口，不新增）；自动隐藏（Unpin/Pin/展开条）、浮动（Float/Popout）、关闭/恢复、拖拽落点与分隔条拖动语义；编辑器文档标签/关闭悬浮/右键「在侧边栏定位」；标题栏 pin 全藏与 Options/组菜单剪枝（v0.3.5 成果）；无边框/最大化禁用/细分隔条（v0.4.0 成果）；主题与五区色板；托盘/热键/浮层；MewUI/MewDock 包版本；`Directory.Build.props`；Ruova 仓库代码；设计出的公开 API（不新增）。
- **这块代码在哪些文件**：`src/Mew.Workbench/MewDockShell.cs`（实际改动）、`src/Mew.Workbench/WorkbenchView.cs`（事实来源/预计不改）、`src/Mew.Workbench/WorkbenchLayout.cs`（持久化/预计不改）、`tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`（新增测试）、`src/Mew.Host/MewHost.cs`（版本收口）、`docs/adr/*` 与 `.scratch/v0.4.1-panel-dock/*`（文档）。

## 自问自答（每问：选它 / 走另一条路会怎样）

### Q1 布局怎么实现：改外层 Grid vs 调整 MewDock 停靠排序？

**选它：外层 Grid 保持不动，在 `MewDockShell` adapter 内把 Bottom dock 的 `DockRank` 调到 Left dock 之外（`Bottom.DockRank < Left.DockRank`）。**
理由：Panel 与 Side Bar 同属一个 `DockingManager` 的 pinned dock（`Model.Layouts` 的 `DockLayout`），MewDock 的 `ReserveDocks` 按 `DockRank` 升序切分。换 rank 即可精确得到 owner 确认的几何；外层 Grid 已把 docking 限定在活动栏右侧到窗口右缘之间，无需改。
**走另一条路 A（改 BuildShell Grid 或有额外包裹层）会怎样**：Panel 的视觉树在 docking 内部，外层怎么拆都要把 Panel 从 docking 拿出来，丢失同一模型下的拖拽/持久化/自动隐藏。**走另一条路 B（WorkbenchView 改写 layout.json 再 LoadLayout）**：每次调整都 detach 句柄重建视图、丢活动态，并在 Workbench 层复制 MewDock JSON 结构。**走另一条路 C（改包/等上游公开 API）**：违反 ADR-000101-01 锁版且阻塞。

### Q2 改在哪个类？会不会破坏 ADR-000205 的边界？

**选它：实现收在 `MewDockShell.Tune()` 新增的私有逻辑里（反射 `_model` → `Layouts` → `DockLayout`）；不改 `WorkbenchView` 的模型协调代码，不新增公开 API。**
理由：触碰 MewDock internal（`DockLayout.DockRank`/`Layouts`）按 ADR-000205 必须进 adapter；`Tune()` 已有调用时机覆盖构建/恢复/Changed，幂等契约现成；`WorkbenchView` 只负责五区协调。新增反射触点列入下次升级核对清单。
**走另一条路（在 WorkbenchView 直接反射模型/改 JSON）**：违反单 adapter 边界，下一次 MewUI 升级排查面扩散。

### Q3 旧 `layout.json`、关闭重开、自动隐藏/恢复停靠会不会回到旧布局？

**选它：归一化作为不变量在每次 `Tune()` 全量重申（已满足则 no-op），不依赖一次性迁移；旧 `layout.json` 加载后立刻被归一化；关闭面板/侧栏后再开、自动隐藏后 `Pin` 回停靠，MewDock 重建 dock 默认给回旧顺序，下一次 `Tune` 再交换；仅一侧存在时 no-op。**
理由：`Tune` 在 `LoadLayout` 之后（`WorkbenchView.cs:59`）与每次 `Changed`（`:69`）都调用；放到 `Changed` 里 Refresh 无需额外订阅。持久化文件不必立即改写，下次写盘自然带新 rank。
**走另一条路（只在首次启动迁移一次并重写 layout.json）会怎样**：用户关掉再打开侧栏/面板（`AddToolPane` 按 `NextDockRank` 生成旧顺序）几何立刻回退到修改前；且写盘时机/失败处理更复杂。

### Q4 面板/侧栏隐藏或自动隐藏时，另一区怎么表现？

**选它：自然继承 MewDock 单 dock 行为——面板关闭（无 Bottom dock）时侧边栏铺满 docking 高度；侧边栏隐藏时面板仍从活动栏右侧横贯到窗口右缘；面板自动隐藏（Unpin 移除 dock layout）时按 MewDock 既有边缘条语义显示，重新 Pin 后由 Tune 恢复新几何。**
理由：不额外引入占位/伪造 dock，不扩大范围；与 VSCode 及现有显隐逻辑一致（`ApplyToolPane` 关闭面板窗格）。
**走另一条路（隐藏面板时也给它留空高度、让侧栏保持止于原面板上沿）会怎样**：需要额外维护占位布局并与 MewDock 的 `PruneEmptyDocks` 对抗，属于 owner 未要求的新交互；owner 口径只描述 Panel 存在时的相对位置。

### Q5 会不会碰到标题栏/菜单/pin/关闭悬浮等 v0.3.5/v0.4.0 成果？

**选它：不会改它们的实现；仅在同一 `Tune()` 链上新增私有归一化调用，既有调参函数一律不动；既有 `MewDockShell` 窄测全部必须保持绿。**
理由：现有实现全在 `MewDockShell.Tune()`（`:45-59`），新增只读模型 `Layouts`、只写 `DockRank`，不触碰视觉树样式/菜单委托/事件接线；`docking.Changed` 不被 `DockRank` setter 触发（只触发 `PlacementChanged`），不新增重入。
**走另一条路（顺手重构 Tune 或改样式/菜单）会怎样**：扩大回归面、与 v0.3.5/v0.4.0 验收项重叠，违背「范围以已确认口径为上限」。

### Q6 测试怎么钉？WSL 能验到什么程度？

**选它：在 `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs` 用真实 `Workbench.Build()`（或真实无头 `DockingManager`）+ 固定尺寸 `Measure`/`Arrange`，断言相对几何不变量：Panel 左缘 = docking 左缘 = 活动栏右缘、Panel 右缘 = docking 右缘、侧栏/编辑器底边 ≤ Panel 上沿、活动栏/状态栏位置尺寸不变；再覆盖重复 `Tune` 几何稳定、旧布局恢复、关闭重开/自动隐藏后停靠。断言用相对关系与不变量，不写死内容数量、不做像素断言。**
理由：`Element.Measure/Arrange/Bounds` 为 public（`Aprillz.MewUI.Core 0.23.0` `Aprillz.MewUI.Controls/Element.cs:83,511,582`），无头可算真实布局；`Workbench.Build()` 无头先例已存在于 HostComposition/WorkbenchConfiguration 测试。既有 `MewDockShell` 窄测继续跑。
**走另一条路（只测 `SaveLayout` JSON 的 dockRank）会怎样**：测的是内部实现细节，容易被不同归一化数值写法打碎，也不能证明真实几何；**走另一条路（只测像素/截图）**：WSL 无窗口无法跑。真实窗口视觉、拖动分隔条、自动隐藏展开条/浮动与 AOT 发布留给 Windows 真机清单。

### Q7 影响面：Ruova 会不会编译坏？公开接口要不要动？

**选它：不改 `Mew.Workbench` 公开接口（归一化为 `Tune()` 内私有逻辑）；Ruova 经 `ProjectReference` 引用 Workbench，编译不受影响，运行时继承新的 Workbench 布局口径。**
理由：`MewDockShell` 新增逻辑不需要公开 API；跨仓影响仅在共享框架行为。
**走另一条路（新增公开方法/改 `MewDockShell` 签名）会怎样**：需要额外在 Ruova 仓评估调用面，且本次并无外部调用需求。

### Q8 版本号、文件命名、提交与收口怎么落？

**选它：沿用 owner 给的 `v0.4.1`；ADR `docs/adr/000401-panel-dock-layout.md`（Status Proposed，索引行按 `000401-01` 惯例链到该文件）；PRD 按 dev-plan 落 `.scratch/v0.4.1-panel-dock/PRD.md`（仓库 issue-tracker 习惯是 `spec.md`，同目录放一行指针 `spec.md` 指回 PRD.md）；拆 3 张票（01 核心排序+几何窄测、02 持久化与动态状态、03 收口），最后一张固定收口；收口票单行改 `AppVersion`，`Directory.Build.props` 的 0.2.1 不动；不 push、不合 develop、不自己勾票。**
理由：账本最大 v0.4.0/000400-01 → 下一真版本 v0.4.1/ADR 000401；与 v0.4.0 的 4 票/3 票切片及单行版本先例一致；dev-plan 要求 PRD 路径为 PRD.md 而仓库 tracker 文档要求 spec.md，用指针兼容两者。
**走另一条路（不写 spec.md 指针）会怎样**：后续按仓库文档找不到 spec；**走另一条路（不升 AppVersion）**：违反 AGENTS 版本唯一来源约定，托盘提示仍显示 v0.4.0。

## 默认假设（owner/协调者可复核）

1. 不新增/不修改 `Mew.Workbench` 公开 API；归一化放 `MewDockShell.Tune()` 内，Ruova 编译不受影响但共享新布局行为。
2. 只处理 Left/Bottom 两种 pinned dock 的相对排序；本仓无 Right/Top 停靠入口，不为它们新增规则；单侧存在时自然铺满，不加占位。
3. PRD 主文件为 `.scratch/v0.4.1-panel-dock/PRD.md`（按 dev-plan/任务），同目录 `spec.md` 一行指针兼容仓库 issue-tracker 约定；ADR 文件名 `000401-panel-dock-layout.md`，索引编号 `000401-01`。

## ★ 需要协调者/owner 复核的项（不阻塞，已按推荐规划）

### ★1 布局实现机制：MewDockShell 归一化 dock rank vs 外层/JSON 方案

- 两条路：A. `MewDockShell.Tune()` 内反射归一化 `DockLayout.DockRank`（Bottom 排在 Left 之外），单文件、幂等、不改包/不改公开 API；B. 在 WorkbenchView 改写 `layout.json` 后 `LoadLayout`（或拆分两个 DockingManager/改外层 Grid）。
- 我的推荐：**A**（符合 ADR-000205 单 adapter 边界、无公开 API 变更、覆盖运行期动态场景；代价是多一个已纳入升级核对的反射触点）。
- 推翻后的后果：改为 B 需在 `WorkbenchView` 操作布局 JSON 并在每次调整时 detach/重建视图（可能丢活动态）或接受外层结构重构；测试接缝与 ADR 决策需同步改写，工作量明显上升。

### ★2 归一化时机：每次 Tune 重申不变量 vs 仅首次启动迁移重写 layout.json

- 两条路：A. 每次 `Tune()` 检查 `Left.DockRank < Bottom.DockRank` 就交换，幂等、覆盖关闭重开/自动隐藏后再停靠；B. 只在首次启动把旧 `layout.json` 迁移一次并落盘，之后不再管。
- 我的推荐：**A**（关掉侧栏/面板再打开时 MewDock `NextDockRank` 会重新生成旧顺序，一次性迁移会回退；A 无额外状态）。
- 推翻后的后果：改为 B 需在关闭重开路径补迁移钩子或每次 `AddToolPane` 后手工重排，回归面更大，且可能引入 JSON 写盘时机的兼容分支。

### ★3 单侧存在/自动隐藏时的行为：自然铺满 vs 保留占位

- 两条路：A. 自然继承 MewDock 单 dock 布局：面板隐藏时侧栏铺满高度、侧栏隐藏时面板仍从活动栏右侧横贯，自动隐藏由 MewDock 边缘条语义处理（Pin 回来由 Tune 归位）；B. 隐藏面板时仍保留一块空高度让侧栏止于原位置。
- 我的推荐：**A**（与显隐/自动隐藏/浮动既有语义一致，不新增占位布局与范围外交互）。
- 推翻后的后果：改为 B 需在 `WorkbenchView`/MewDock 外维护占位面板或伪造空 dock，牵动区域显隐与布局持久化，超出 owner 已确认口径。

## 问过协调者的问题与答案摘要

- 本规划**未使用** `orca orchestration ask` 停问：owner 已确认布局口径（修改前/修改后示意图），范围无歧义；实现机制、归一化时机、单侧行为均为可回退的内部决定，已按 dev-plan「层的、可回退的决定自己拿定」写入上述 ★ 项与默认假设，供协调者/owner 事后一句「全按推荐」复核。若 owner 想改 ★ 任一条，按「推翻后的后果」改 ADR/PRD/票即可。

## 度量占位（实施后回填）

- 解冲突轮次：0（规划阶段未合并）
- 端到端耗时 / 规划→开工间隔 / 收尾耗时：见交付报告
