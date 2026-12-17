# 01: 底部面板停靠排序（Panel 左缘靠活动栏、侧边栏止于 Panel 上沿）

**What to build:** 在 `src/Mew.Workbench/MewDockShell.cs` 的 `Tune()` 链内新增私有 dock 排序归一化：经既有 `TryGetModel()` 反射 `_model`，反射 `Layouts` 找 `DockLayout`（按 `Edge` 识别 Left/Bottom），当两者都存在且 `Left.DockRank < Bottom.DockRank` 时交换两者 `DockRank`（不变量 `Bottom.DockRank < Left.DockRank`，使 MewDock 先切底部面板横跨 docking 全宽、再切侧边栏占面板上方剩余区域）。不改 `WorkbenchView` 外层 Grid、不改 `layout.json` 格式、不改 MewUI/MewDock 包、不新增/修改 `Mew.Workbench` 公开 API；不触碰 `Tune()` 既有调参（无边框样式、最大化禁用、细分隔条、标题栏 pin 全藏、Options/组菜单剪枝、tab 关闭悬浮、分隔条光标）。在 `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs` 新建无头几何测试：真实 `Workbench.Build()`（或真实无头 `DockingManager`）固定画布 `Measure`/`Arrange` 后断言相对几何（面板左缘 = docking 左缘 = 活动栏右缘、面板右缘 = docking 右缘、侧边栏与编辑器区底边 ≤ 面板上沿、侧边栏左缘/编辑器区左右关系/活动栏与状态栏位置尺寸不变）；重复 `Tune()` 几何稳定；隔离 `%APPDATA%/Mew/{layout.json,presentation.json}`。断言用相对关系/不变量，不写死内容或控件数量、不做像素断言。

**Blocked by:** None (can start immediately)

**Status:** done

**验证命令:**
```sh
dotnet build Mew.slnx
dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~WorkbenchPanelDockLayout
dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell
```
（期望：`dotnet build` 0 Error / 仅既有 2 条 NU1903；新布局测试 Failed 0；既有 `MewDockShell` 窄测 Failed 0）

**依赖/冲突面:**
- 会碰的文件：`src/Mew.Workbench/MewDockShell.cs`、新增 `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`。
- 预计不改：`src/Mew.Workbench/WorkbenchView.cs`、`src/Mew.Workbench/WorkbenchLayout.cs`、MewUI/MewDock 包引用。
- 冲突面：`MewDockShell.cs` 是多版本共用适配文件，若并行有其他版本改动 `MewDockShell.cs` 须串行或堆叠基线；新增测试文件为 v0.4.1 独占，无重叠。
- 公开 API 无变化，Ruova 编译不受影响（共享 Workbench 布局行为继承新口径）。
- 需在 Windows 真机验的项见 `PRD.md` 走查清单；本票 WSL 只验证编译与无头几何断言。

- [x] `MewDockShell.Tune()` 链上的归一化满足不变量 `Bottom.DockRank < Left.DockRank`（仅两 dock 都存在时；反射缺失安全跳过不抛异常）
- [x] 默认构建几何：面板左缘 = 侧栏左缘 = docking 内容区左缘（空边缘条 29 DIP 既有内缩按口径 A 保留）、右缘 = docking 右缘；侧栏/编辑器底边 ≤ 面板上沿；活动栏/状态栏/编辑器相对位置不变
- [x] 连续两次 `Tune()` 几何稳定且不抛异常
- [x] `dotnet build Mew.slnx` 0 Error / 无新增警告
- [x] 新增 `WorkbenchPanelDockLayout` 窄测 Failed 0；既有 `MewDockShell` 窄测 Failed 0
- [x] 未改 `WorkbenchView` 外层 Grid、未改包版本、未新增/修改公开 API、未改 `Directory.Build.props`

## Comments

## Comments

- 2026-12-17：实现完成。`MewDockShell.Tune()` 新增私有 `NormalizeBottomDockOrder()`（反射 `Model.Layouts`/`DockLayout.Edge`/`DockRank`，Left 与 Bottom 同时存在且 Left.DockRank < Bottom.DockRank 时交换，已满足或单侧存在时 no-op；反射成员缺失安全跳过）；新增 `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`（真实 `Workbench.Build()` + 无头 Measure/Arrange，`%APPDATA%/Mew/{layout.json,presentation.json}` 隔离）。
- 验证：`dotnet build Mew.slnx` 0 Error / 2 既有 NU1903；`WorkbenchPanelDockLayout` Passed 2 / Failed 0；`MewDockShell` Passed 22 / Failed 0。
- 口径：实测 docking 内容区因既有空 `ExtendedBorderBar`（26+3 DIP）左/底内缩 29 DIP（v0.4.0 起存在），协调者确认选 A：断言按内容区左缘（= 侧栏左缘），本版不收空边缘条，已写入 PRD 验收口径与真机清单；空边条是否收掉留 owner 后续决定。
