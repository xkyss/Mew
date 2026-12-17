# 02: 持久化布局与动态显隐/自动隐藏回归（新口径持续生效）

**What to build:** 在票 01 的归一化基础上补齐动态路径与旧布局兼容，确认或修正（仍只在 `MewDockShell` 私有逻辑范围内）：① 旧 `layout.json`（Left rank < Bottom rank 的旧顺序）加载并 `Build()` 后几何立即符合新口径；② 关闭底部面板再显示、关闭侧边栏再显示、`View` 菜单切换后几何仍符合新口径；③ 底部面板/侧边栏 `Unpin()` 自动隐藏后再 `Pin()` 回停靠，几何仍符合新口径；④ 单独存在一侧时自然铺满（面板隐藏→侧栏铺满高度；侧栏隐藏→面板仍从活动栏右缘横贯），无异常；⑤ 不强制立即改写 `layout.json`，下一次布局 `Changed` 写盘后重新加载仍符合新口径。在 `tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs` 增加对应无头几何/状态测试（沿用票 01 的测试接缝与 `%APPDATA%/Mew` 隔离方式；旧布局场景通过写入旧 rank 的 `layout.json` 或等价真实 `DockingManager` 顺序构造）。断言继续用相对几何与不变量，不写死内容/控件数量、不做像素断言；既有 `MewDockShell` 窄测与 `Mew.Launcher.Tests` 相关 Workbench 配置测试保持不回归（如改动波及则串行核对）。

**Blocked by:** 01: 底部面板停靠排序（Panel 左缘靠活动栏、侧边栏止于 Panel 上沿）

**Status:** done

**验证命令:**
```sh
dotnet build Mew.slnx
dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~WorkbenchPanelDockLayout
dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell
```
（期望：`dotnet build` 0 Error / 仅既有 2 条 NU1903；新布局测试 Failed 0；既有 `MewDockShell` 窄测 Failed 0）

**依赖/冲突面:**
- 会碰的文件：`tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs`（扩展）；仅当测试暴露缺陷时修 `src/Mew.Workbench/MewDockShell.cs`（私有归一化）。
- 预计不改：`src/Mew.Workbench/WorkbenchView.cs`（`Tune()` 调用时机已覆盖全部路径）、`src/Mew.Workbench/WorkbenchLayout.cs`、包引用。
- 冲突面：依赖票 01（同一测试文件与 `MewDockShell.cs`），必须串行在 01 之后；`layout.json`/`presentation.json` 测试须隔离，避免与任何操作 `%APPDATA%/Mew` 的测试并行互踩（工程已关闭并行，保留隔离）。
- 公开 API 无变化，Ruova 编译不受影响。
- 需在 Windows 真机验的项见 `PRD.md` 走查清单。

- [x] 旧顺序 `layout.json` 启动后几何立即符合新口径（面板左缘 = 侧栏左缘 = docking 内容区左缘（既有空边条 29 DIP 内缩按口径 A 保留）、右缘贴边、侧栏止于面板上沿）
- [x] 关闭再显示底部面板、关闭再显示侧边栏后几何仍符合新口径，且无异常/抛错
- [x] 面板/侧边栏自动隐藏后 `Pin()` 回停靠几何仍符合新口径
- [x] 仅一侧存在时自然铺满（无空白占位、无异常）
- [x] 写盘后重新加载仍符合新口径
- [x] 新增/扩展的 `WorkbenchPanelDockLayout` 窄测 Failed 0；既有 `MewDockShell` 窄测 Failed 0；`dotnet build Mew.slnx` 0 Error / 无新增警告
- [x] 未改 `layout.json` 格式/`WorkbenchView` 协调逻辑/公开 API/包版本

## Comments

## Comments

- 2026-12-17：票 01 的 `MewDockShell.NormalizeBottomDockOrder()` 已覆盖本票全部动态/持久化路径，无需再改生产代码；`tests/Mew.Host.Tests/WorkbenchPanelDockLayoutTests.cs` 扩展 5 项几何回归：旧顺序 `layout.json`（由未 Tune 的真实 `DockingManager` SaveLayout 生成 Left rank 0 / Bottom rank 1）启动即新口径 + 写盘重建仍新口径、关闭再显示底部面板（侧栏自然铺满）、关闭再显示侧边栏（面板仍从内容区左缘横贯）、侧边栏/面板自动隐藏后 `Pin()` 归位。
- 验证：`dotnet build Mew.slnx` 0 Error / 2 既有 NU1903；`WorkbenchPanelDockLayout` Passed 7 / Failed 0；`MewDockShell` Passed 22 / Failed 0；`Mew.Launcher.Tests` WorkbenchConfiguration 窄测 Passed 12 / Failed 0。
- 仅真机项：真实窗口像素与交互（拖动分隔条、边缘条展开/钉回、浮动）见 PRD Windows 真机走查清单；WSL 无头已验证相对几何与状态路径。
