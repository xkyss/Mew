# v0.4.1 底部 Panel 停靠位置调整规格

Status: ready-for-agent

> 版本: v0.4.1
> 对应 ADR: `docs/adr/000401-panel-dock-layout.md`（Status: Proposed）
> 输入（owner 原话逐字）: 项目 Mew / 版本 0.4.1 / 任务「`Panel`停靠位置调整」/ 模式 全完成 / 需求「从目前的与主编辑区对齐, 修改为: 左侧靠活动栏, 右侧靠边(同现在); 你画个示意图跟我确认(包括修改前和修改后的)」
> owner 已确认布局口径: 修改前 Panel 左缘与主编辑区左缘对齐（侧栏右侧开始）、右缘贴窗口右边、侧边栏满高；修改后 Panel 左缘靠活动栏（从活动栏右侧开始，横跨侧边栏 + 编辑区下方）、右缘贴窗口右边、侧边栏止于 Panel 上沿；标题栏、活动栏（48 DIP）、状态栏位置与尺寸不变。

## Problem Statement

当前主窗口的底部面板（Panel）从侧边栏右缘开始，左缘与编辑器区对齐：用户看到的底部面板只横跨编辑器区下方，侧边栏一直占满到状态栏上沿，与 VSCode 惯用的「底栏横贯工作区、侧栏止于底栏上沿」不同。owner 希望把 Panel 左缘移到活动栏右侧（横跨侧边栏与编辑器区下方），右缘保持贴窗口右边，同时侧边栏在 Panel 上沿结束；标题栏、活动栏、状态栏与其余五区行为保持不变。

现有实现中，Panel 与侧边栏都是同一个 `DockingManager` 的 pinned tool pane（`DockEdge.Left` / `DockEdge.Bottom`）。MewDock 0.23.0 的 `ExtendedLayoutView.ReserveDocks` 按 `DockLayout.DockRank` 升序依次切分 docking 矩形，而默认 `NextDockRank` 让 Left/Right 靠外、Top/Bottom 靠内，导致先切侧边栏、后切面板，形成「修改前」几何。外层外壳 Grid（活动栏列 | docking 列 + 状态栏行）已经满足「活动栏 48 DIP 不变、Panel 不到活动栏下方、右侧贴边」，问题只在两个 dock 的排序。

## Solution

在 MewDock 适配层 `MewDockShell` 内，把底部面板 dock 排序提升到侧边栏 dock 之外（`Bottom.DockRank < Left.DockRank`）：每次 `Tune()` 幂等地归一化排序，作为不变量持续生效。这样 MewDock 先切 Panel（横跨 docking 全宽 = 活动栏右侧到窗口右缘），再从 Panel 上方的剩余区域切侧边栏与编辑器区；侧边栏与编辑器区底边止于 Panel 上沿，标题栏/活动栏/状态栏/右侧贴边保持不变。不改外层 Grid、不改 `layout.json` 格式、不改 MewUI/MewDock 包版本、不新增/修改 Workbench 公开 API。

## User Stories

1. As 用户, I want 底部面板左缘从活动栏右侧开始, so that 面板横跨侧边栏与编辑器区下方、视觉上归属于整个工作区底部。
2. As 用户, I want 侧边栏在底部面板上沿结束, so that 底部面板像 VSCode 一样横贯而下，而不是只垫在编辑器区下面。
3. As 用户, I want 底部面板右缘继续贴窗口右边, so that 右侧贴边与现在一致、不出现多余空隙。
4. As 用户, I want 活动栏保持左侧 48 DIP 竖栏且位置尺寸不变, so that 既有导航入口与图标布局不受本版影响。
5. As 用户, I want 标题栏与状态栏保持原位置与尺寸, so that 整个窗口 chrome 零变化。
6. As 用户, I want 编辑器区相对侧边栏的左右关系保持不变, so that 主编辑区仍在侧边栏右侧、只是底边止于面板上沿。
7. As 已有用户, I want 旧版本保存的 `layout.json` 启动后自动按新口径排布, so that 不用手动删除布局文件或重置设置。
8. As 用户, I want 隐藏/重新显示底部面板、隐藏/重新显示侧边栏后布局仍符合新口径, so that 日常切换区域不会把几何退回旧样式。
9. As 用户, I want 侧边栏或底部面板自动隐藏后再停靠回来时仍符合新口径, so that 自动隐藏与恢复流程不遗留旧排序。
10. As 用户, I want 面板高度与侧边栏宽度的手动调整、拖动分隔条继续生效, so that 本版只改相对位置、不破坏既有尺寸交互。
11. As 用户, I want 标题栏菜单、pin 隐藏、关闭悬浮、无边框样式与最大化禁用等既有行为保持不变, so that v0.3.5/v0.4.0 的成果不回归。
12. As 用户, I want 仅一侧可见时（如面板隐藏时侧栏铺满高度）表现自然, so that 不出现为已隐藏区域预留的空白块。
13. As 框架主人, I want 改动收敛在 `MewDockShell` 单 adapter 内且 `Tune()` 保持幂等, so that ADR-000205 边界不扩散、未来 MewUI 升级排查面可控。
14. As 框架主人, I want 不新增或修改 `Mew.Workbench` 公开接口, so that 通过 ProjectReference 引用 Workbench 的 Ruova 编译不受影响。
15. As 开发者, I want 用无头真实控件 `Measure`/`Arrange` 的几何断言钉住左右上下关系, so that 在 WSL 就能拦截布局回归且不写死内容数量或像素。
16. As 开发者, I want 旧布局恢复与关闭重开/自动隐藏后停靠都有窄测覆盖, so that 动态路径与持久化路径不会漏测。
17. As 文档读者, I want ADR 000401（Proposed）与索引、grill、PRD、票与 Windows 真机清单齐备, so that 决策与验收可追溯。
18. As 框架主人, I want 收口票单行提升 `AppVersion` 到 `v0.4.1` 并记录全量基线对照, so that 版本唯一来源与历史先例一致。

## Implementation Decisions

- **布局不变量**：当 Left dock（侧边栏）与 Bottom dock（底部面板）同时存在且当前 `Left.DockRank < Bottom.DockRank` 时，交换两者 `DockRank`；结果 `Bottom.DockRank < Left.DockRank`。交换保留同边/其它边的既有排序语义，不引入新数值体系。
- **实现落点**：`MewDockShell`（`Mew.Workbench`）内新增私有归一化逻辑，由既有 `Tune()` 调用。经既有 `TryGetModel()` 反射 `_model`，反射 `Layouts` 遍历 `DockLayout`（按 `Edge` 识别 Left/Bottom），反射 `DockRank` 属性读写；仅当两个 dock 都存在且不满足不变量时交换。反射类型/成员缺失时与既有 `Tune` 调参一致地安全跳过、不抛异常；不改 `WorkbenchView` 的模型协调逻辑。
- **调用节奏与幂等**：不做新订阅；沿用 `WorkbenchView` 既有 `Tune()` 调用（首次构建/`LoadLayout` 后、每次 `docking.Changed`、外壳与 tabset 就绪后）。`DockRank` setter 触发 MewDock 的 `PlacementChanged` 重排而不触发 `docking.Changed`，不递归。重复 `Tune()` 在不变量已满足时 no-op。
- **动态路径**：旧 `layout.json` 加载后在内存归一化（不改文件格式、不强制写盘；下一次布局 `Changed` 写盘自然带新顺序）；关闭后重开面板/侧栏、自动隐藏后 `Pin` 回停靠产生的新 dock 由下一次 `Tune()` 归位；仅一侧存在时 no-op（自然铺满）。
- **保持不变**：外层 `BuildShell` Grid（活动栏列/状态栏行/右侧贴边）、`WorkbenchLayoutStore` 文件格式与呈现状态、`MewDockShell` 现有全部调参（无边框样式、最大化禁用、细分隔条、标题栏 pin 全藏、Options/组菜单剪枝、tab 关闭悬浮、分隔条光标）、自动隐藏/浮动/关闭/拖拽规则、MewUI/MewDock 0.23.0 锁版、`Directory.Build.props` 的 0.2.1、Ruova 仓库代码。
- **接口影响面**：`Mew.Workbench` 公开 API 无变更（不新增 `MewDockShell` 公开成员）；Ruova 通过 `ProjectReference` 引用 `Mew.Workbench` 编译不受影响；其 Workbench UI 共享新的底部面板布局口径（框架行为变更）。
- **测试接缝**：新增 `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`（真实 `Workbench.Build()` / 真实无头 `DockingManager`，固定尺寸 `Measure`/`Arrange` 后断言 `Bounds` 相对几何）；既有 `MewDockShell` 窄测作为回归守卫；不模拟真实点击、不做像素断言、不写死内容/控件数量。
- **版本与文档**：收口票单行提升 `src/Mew.Host/MewHost.cs:19` `AppVersion` 至 `v0.4.1`（历史先例单文件单行）；ADR `docs/adr/000401-panel-dock-layout.md`（规划已落盘，Status Proposed，真机走查通过后由协调者/owner 转 Accepted）与 `docs/adr/README.md` 索引（规划已落盘）；PRD/票/实现记录/Windows 真机清单归入 `.scratch/v0.4.1-panel-dock/`。

## Testing Decisions

- **好测试的标准**：只测外部可观察行为——停靠后的相对几何与显隐/恢复后的结果；不测私有字段值、不测归一化内部实现细节、不做像素/截图断言、不写死内容/控件数量。
- **单一高位接缝**：`tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`，使用真实 `Workbench.Build()`（无头先例：`HostCompositionTests`/`WorkbenchConfigurationTests`）或真实无头 `DockingManager`（先例：`MewDockShellTests`），在固定画布（如 1000×700）上调用 public `Measure`/`Arrange` 后读取 `DockGroupView.Bounds`（通过 `DockGroupView.Group.Edge`/`IsDocument` 识别侧栏/面板/编辑器，不依赖内部结构路径）。测试需隔离 `%APPDATA%/Mew/{layout.json,presentation.json}`（沿用既有 `IsolateUserLayoutFiles` 模式），不污染用户布局。
- **断言口径**：相对不变量而非绝对像素/内容数，例如：
  - 面板左缘 = 侧栏左缘 = docking 内容区左缘；面板右缘 = docking 右缘；
  - 口径说明（2026-12-17 协调者确认选 A）：MewDock 0.23 在每个空 pinned 边上保留空的 `ExtendedBorderBar`（`DockTabStrip` 26 DIP + splitter 3 DIP = 29 DIP），因此 docking 内容区相对 docking/活动栏右缘与状态栏上沿内缩 29 DIP；该内缩 v0.4.0 已存在、非本版引入，本版不扩范围去收空边缘条，断言以 docking 内容区左缘（= 侧栏左缘）为准；
  - 侧边栏与编辑器区底边 ≤ 面板上沿（容许分隔条间隙，符合现有 3 DIP 细线）；
  - 侧边栏左缘 = docking 内容区左缘（不变），编辑器区在侧边栏右侧（不变）；活动栏/状态栏位置与尺寸不变；
  - 重复 `Tune()` 后几何稳定；旧 `layout.json` 恢复后仍满足上述关系；关闭再打开面板/侧栏、自动隐藏后 `Pin` 回停靠后仍满足上述关系。
- **既有回归窄测**：`MewDockShell` 既有窄测全部保持绿（覆盖标题栏按钮/菜单/样式/关闭悬浮/分隔条/Tune 幂等）。
- **测试基线三件套（WSL，本工作区规划时实测）**：
  - 全量用例数：`tests/Mew.Host.Tests` Total 184；`tests/Mew.Launcher.Tests` Total 104。
  - 当前失败数：7（Host 5 + Launcher 2），均为 WSL 缺 Windows 原生依赖（`SHELL32.dll` 等），失败清单见 `grill.md`「现有事实」第 10 条；**不许新增失败**。
  - 耗时：Host Duration 4 s / wall 约 5.5 s；Launcher Duration 343 ms / wall 约 1.2 s；两工程 `xunit.runner.json` 均关闭并行（`parallelizeTestCollections=false`、`parallelizeAssembly=false`），因此只有串行数据，两工程合计约 7 s。`dotnet build Mew.slnx` 0 Error / 2 既有 NU1903 警告，约 6.6–6.9 s。
  - **窄测命令**（先 `dotnet build Mew.slnx`）：
    - `dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~WorkbenchPanelDockLayout`
    - `dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell`
  - 基线不做 A/B 双跑：实现票只跑窄测；收口票全量各跑 1 次并与上述失败清单逐条 diff。
- **真机边界（Windows）**：WSL 只能编译 + 无头 `Measure`/`Arrange` 几何断言；真实窗口像素、拖动分隔条、面板/侧栏自动隐藏展开条与浮动、AOT/JIT 发布必须 Windows 真机走查，见 Further Notes 清单。

## Out of Scope

- 不改右/顶停靠（本仓无生产入口，不新增）；不新增任何停靠边或自定义布局算法。
- 不改活动栏（48 DIP）、标题栏/菜单栏、状态栏的位置与尺寸；不改外部 `BuildShell` Grid。
- 不改侧边栏/底部面板的内容、tab 行为、标题栏按钮/菜单、关闭悬浮、无边框/分隔条样式、自动隐藏/浮动/关闭/拖拽能力。
- 不改 `layout.json` / `presentation.json` 格式，不做一次性 JSON 迁移重写，不强制立即写盘。
- 不改 MewUI/MewDock 版本、不 fork/改包、不新增 NuGet 包。
- 不新增/修改 `Mew.Workbench` 公开 API；不动 Ruova 仓库代码。
- 不改 `Directory.Build.props` 的 `<Version>0.2.1</Version>`；不改旧版本归档 `.scratch`/ADR（只新增本版文件与索引行）。
- 不 push、不碰 `main`、不自行建/删 worktree、不自行合回 develop、不自行勾票。

## 实现结果

- 版本：`v0.4.1`（`src/Mew.Host/MewHost.cs:19` `AppVersion` 单行 `v0.4.0` → `v0.4.1`，`Directory.Build.props` 的 0.2.1 未动）。
- 提交：票 01 `b215055`（`MewDockShell` 幂等排序归一 + 无头几何窄测）、票 02 `07c604f`（旧布局/动态显隐/自动隐藏 Pin 几何回归）、票 03 `8dd26fd`（版本号提升）与本收口文档提交。
- 实现：`MewDockShell.Tune()` 链新增私有 `NormalizeBottomDockOrder()`，经既有 `TryGetModel()` 反射 `Model.Layouts` / `DockLayout.Edge` / `DockLayout.DockRank`；Left 与 Bottom 同时存在且 `Left.DockRank < Bottom.DockRank` 时交换两者 rank，已满足或单侧存在时 no-op，反射成员缺失安全跳过。未改 `WorkbenchView` 外层 Grid、`layout.json` 格式、MewUI/MewDock 包版本、`Directory.Build.props`、`Mew.Workbench` 公开 API 及 `Tune()` 既有全部调参。反射触点新增 `Model.Layouts` / `DockLayout.Edge` / `DockLayout.DockRank`，已纳入 MewDockShell 升级核对范围（ADR-000205）。
- 既有项/口径偏差：MewDock 0.23 在每个空 pinned 边上保留空的 `ExtendedBorderBar`（`DockTabStrip` 26 DIP + splitter 3 DIP = 29 DIP），docking 内容区左/底各内缩 29 DIP（v0.4.0 起存在，非本版引入）。2026-12-17 协调者确认选口径 A：Panel 左缘 = 侧栏左缘 = docking 内容区左缘验收，本版不扩范围去收空边缘条，是否后续收掉留 owner 真机确认（见下清单）。
- 测试（WSL 无头，2026-12-17，分支已包含 `develop` 且无冲突，无需 `git merge`）：
  - `dotnet build Mew.slnx`：Build succeeded，0 Error / 2 Warning（仅既有 2 条 NU1903 `Microsoft.DotNet.ILCompiler 10.0.11`），约 1.4 s。
  - 全量 `dotnet test tests/Mew.Host.Tests --no-build`：Total 191 / Passed 186 / Failed 5 / Skipped 0，Duration 4 s；较基线 Total 184 增加本版新增 7 项且全部通过；失败 5 条与基线逐条相同（均为 WSL 缺 Windows 原生依赖）：`PluginHostCompositionTests.PluginHost_真实Launcher_Build成功_五区含贡献`、`PluginHostCompositionTests.PluginHost_未Build前_可重复注册模块`、`HostCompositionTests.Configure_真实Launcher加假模块_Build成功_五区含各模块贡献`、`HostCompositionTests.组装_跨模块停靠ID冲突_Build拒绝`、`PluginDllLoaderTests.Load_真实Launcher_作为T2加载成功`。
  - 全量 `dotnet test tests/Mew.Launcher.Tests --no-build`：Total 104 / Passed 102 / Failed 2 / Skipped 0，Duration 416 ms；失败 2 条与基线逐条相同：`LauncherModuleTests.Configure_贡献五区与设置节_注册搜索源_Build通过`、`LauncherModuleTests.Configure_非SettingsService实现_仅按契约读写不崩溃`。
  - 窄测 `dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~WorkbenchPanelDockLayout`：Passed 7 / Failed 0 / Total 7，Duration 234 ms。
  - 窄测 `dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell`：Passed 22 / Failed 0 / Total 22，Duration 152 ms。
- Windows 真机走查：尚未执行（WSL 无法验真实窗口渲染/交互/AOT）；清单见下，ADR `000401` 保持 Proposed，走查通过后由协调者/owner 转 Accepted。

## Further Notes

- 版本号唯一来源 `src/Mew.Host/MewHost.cs:19`（规划时 `v0.4.0`，收口已提升为 `v0.4.1`）；`Directory.Build.props` 的 0.2.1 不动。
- 规划文档命名：本 PRD 主文件为 `.scratch/v0.4.1-panel-dock/PRD.md`（按 dev-plan/任务约定），同目录 `spec.md` 为一行指针以兼容仓库 issue-tracker 的 `spec.md` 约定。
- ADR 决策要点与替代方案见 `docs/adr/000401-panel-dock-layout.md`；采访过程、现有事实证据、★ 项与默认假设见 `grill.md`。
- 实现票完成后回填本文件「实现结果」与测试实际数字；Windows 真机走查清单如下，走查通过后由协调者/owner 将 ADR 状态转 Accepted。
- 反射触点新增 `Model.Layouts` / `DockLayout.Edge` / `DockLayout.DockRank`，已纳入 MewDockShell 升级核对范围（ADR-000205）。

### Windows 真机走查清单（v0.4.1）

- [ ] 按 `docs/run.md` 构建并启动主界面（AOT/JIT），五区正常显示、无新崩溃
- [ ] 初始布局：底部面板左缘从活动栏右侧内容区开始（与侧边栏左缘对齐），横跨侧边栏 + 编辑器区下方；右缘贴窗口右边；侧边栏止于面板上沿
- [ ] 已知既有项（v0.4.0 起，非本版引入）：空 pinned 边保留 26+3 DIP 空自动隐藏边缘条，docking 内容区左/底内缩 29 DIP；本版按口径 A 未改动，请 owner 真机确认是否后续单独收掉
- [ ] 修改前对照：标题栏、活动栏（48 DIP）、状态栏位置与尺寸未变；编辑器区仍在侧边栏右侧
- [ ] 手动拖动侧边栏宽度与底部面板高度：分隔条方向/命中/拖动正常，拖动后相对几何仍正确
- [ ] 隐藏底部面板（View 菜单/关闭按钮）：侧边栏铺满高度，无空白占位；重新显示后恢复新几何
- [ ] 隐藏侧边栏：底部面板仍从活动栏右侧横贯到窗口右缘；重新显示后侧边栏止于面板上沿
- [ ] 底部面板/侧边栏自动隐藏（Unpin）后再停靠（Pin）：展开条位置与钉回流程正常，停靠后几何符合新口径
- [ ] 面板浮动/停靠/关闭流程正常，浮动窗与关闭后的主界面几何正常
- [ ] 旧布局兼容：携带旧版本 `layout.json` 启动后仍按新几何排布；重启后布局恢复且不丢宽度/高度调整
- [ ] 标题栏工具标题栏菜单/pin 隐藏、文档 tab 关闭悬浮、无边框与分隔条样式、View 菜单显隐文案与点击均无回归
- [ ] 托盘悬停提示/关于显示 `v0.4.1`
