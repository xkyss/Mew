# v0.3.5 侧栏/面板标题栏菜单收敛——交付报告

## 1. 四阶段产出（ADR / spec / 票数）

- 采访：`.scratch/v0.3.5-pane-caption-menu/grill.md`（含当场核实事实、自问自答、默认假设、★ 项；纠正了「Options 菜单由 TabMenuOpening/GroupMenuOpening 填充」的前提）。
- ADR：`docs/adr/000305-pane-caption-menu-trim.md`（Status `Proposed`）；索引：`docs/adr/README.md`（原仓库无此文件，新建最小全量索引并列入 000305-01）。
- spec：`.scratch/v0.3.5-pane-caption-menu/spec.md`（含测试基线、接缝、实现结果、Windows 真机清单）。
- 票数：**3 张**（`.scratch/v0.3.5-pane-caption-menu/issues/01-hide-auto-hide-button.md`、`02-prune-options-menu.md`、`03-release-docs-walkthrough.md`）；任务文字里的「票 06 收口」按上下文取「收口票」之意，按任务建议的 3 张切片落地。

## 2. 每张票：改了什么 / 提交 / 窄测命令与数字

- **票 01**（提交 `341db83` `feat(workbench): 票 01 隐藏侧栏与面板标题栏的自动隐藏按钮`）
  - 改：`src/Mew.Workbench/MewDockShell.cs` 增 `HideAutoHideButtons()`（`Tune()` 调用）、纯函数 `IsAutoHideButtonToolTip(string?)`、测试缝 `HiddenAutoHideButtonCount`；`tests/Mew.Host.Tests/MewDockShellTests.cs` 增真实无头 `DockingManager` 窄测；票 01 `## Comments`。
  - 窄测命令：`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell`
  - 数字（票 01 完成时）：Failed 0 / Passed 13 / Total 13 / Duration 143 ms；构建 `dotnet build Mew.slnx` 0 Error（仅既有 NU1903 警告 ×2）。
- **票 02**（提交 `3c0a48a` `feat(workbench): 票 02 Options 菜单剪掉自动隐藏项`）
  - 改：菜单剪枝收敛为通用纯函数 `PruneMenuTexts` / `PruneMenu`；新增 `RedundantToolOptionsMenuTexts`（`{MenuAutoHide}`）与 `PruneToolOptionsMenu`，`PruneGroupMenu` 复用同一实现（`{MenuAutoHide, MenuClose}`）；`Tune()` 增 `PruneToolCaptionMenus()` + `WireCaptionMenu()` 幂等包装 `DockCaption._buildMenu`、测试缝 `ConfiguredCaptionMenuCount`。**核实补丁**：0.22.1 下 `MenuItem(Command)` 的 `Text` 为空，`PruneMenu` 改取 `MenuItem.ToString()`（走 `GetParsedText()`）才能命中真实命令菜单项；补真实命令菜单测试。票 02 `## Comments` 与 ADR 决策 3 记录。
  - 窄测命令：`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell`
  - 数字：Failed 0 / Passed 19 / Skipped 0 / Total 19 / Duration 124 ms（最终复跑 126 ms）；构建 0 Error（同上警告 ×2）。
- **票 03**（本提交 `chore(release): 票 03 版本号提升至 v0.3.5 与文档收口`，SHA 见 `git log -1`）
  - 改：`src/Mew.Host/MewHost.cs:19` `AppVersion` 单行 `v0.3.4` → `v0.3.5`（`Directory.Build.props` 0.2.1 未动）；ADR 000305 + `docs/adr/README.md` 索引；spec 实现结果/真机清单；票 03 `## Comments`；本报告。README 无侧栏/面板菜单对应说明，未改。
  - 验证命令与数字：`dotnet build Mew.slnx` → 0 Error / 2 Warning（NU1903 既有）；`dotnet test tests/Mew.Host.Tests --no-build` → Failed 5 / Passed 175 / Total 180，Duration 6 s（wall 7.1 s，失败清单与基线 5 条完全相同）；`dotnet test tests/Mew.Launcher.Tests --no-build` → Failed 2 / Passed 102 / Total 104，Duration 527 ms（wall 1.3 s，与基线 2 条相同）；`--filter FullyQualifiedName~MewDockShell` → 19/19 通过（126 ms）。基线 WSL 失败均为缺 `SHELL32.dll` 等 Windows 原生依赖（Host：HostCompositionTests ×2、PluginDllLoaderTests ×1、PluginHostCompositionTests ×2；Launcher：LauncherModuleTests ×2）。

## 3. 怎么区分「侧栏/面板的 DockCaption」与其它按钮（关键代码行）与幂等证据

- 只处理运行时类型为 `Aprillz.MewUI.MewDock.Extended.DockCaption` 的元素，并只看其 `Content` 的 `DockPanel` 直接子按钮：`src/Mew.Workbench/MewDockShell.cs:364-390`（`HideAutoHideButtons`；`VisitDockElements` 自 `:471` 起遍历视觉树）。
- 判定条件：子按钮 `ToolTip`（`TextBlock.Text`）等于当前 `MewUIDockString.ToolTipAutoHide.Value`（`MewDockShell.cs:393-394` `ToolTipText`；`:130-131` 纯函数 `IsAutoHideButtonToolTip`）。取消隐藏命中 Options（`ToolTipOptions`）与关闭（`ToolTipClose`）。
- MewDock 结构（ilspycmd 还原 0.22.1 核对）：`DockCaption.ForTool`（`DockCaption.cs:114` 起）pin 按钮 tooltip = `ToolTipAutoHide`（自动隐藏），用于 `FlexTabSetView`（侧栏/底面板/浮动工具窗口）；`DockCaption.ForBorder`（`DockCaption.cs:143` 起）pin 按钮 tooltip = `ToolTipDock`（停靠），用于 `ExtendedBorderBar` 自动隐藏展开条 → 不匹配，保持可见。
- 其它按钮不属 `DockCaption`：文档 tab 按钮是 `FlexTabButton`（内部 `_closeButton`，Cross）；自动隐藏边缘条按钮是 `FlexBorderButton`/`ExtendedBorderButton` → 不在判定内。
- 菜单接线：`MewDockShell.cs:401-437`（`PruneToolCaptionMenus` / `WireCaptionMenu`）反射包装 `DockCaption` 私有 `_buildMenu` 委托（仅首次，`HashSet<object>` 去重），原构建照跑后调 `PruneToolOptionsMenu`（`:89`，内部走 `PruneMenu` `:105` + 纯函数 `PruneMenuTexts` `:120`）。`WorkbenchView` 的底部组头剪枝入口仍在 `src/Mew.Workbench/WorkbenchView.cs:90-95` 调 `MewDockShell.PruneGroupMenu`。
- 幂等性证据（窄测，均 Failing 0）：
  - `MewDockShellTests.Tune_工具标题栏_连调两次_隐藏按钮计数稳定且按钮保持隐藏`（`tests/Mew.Host.Tests/MewDockShellTests.cs:230`）：`HiddenAutoHideButtonCount` 两次相等且按钮仍 `IsVisible=false`。
  - `MewDockShellCaptionTrimTests.Tune_标题栏菜单接线_连调两次_计数稳定且菜单项不重复`（`:350`）：`ConfiguredCaptionMenuCount` 两次相等，菜单项无重复且不含自动隐藏。
  - `MewDockShellTests.Tune_空停靠_连调两次_不抛异常`（`:86`）：空停靠两计数均为 0、不抛异常；`Tune()` 契约注释与 `HashSet` 去重见 `MewDockShell.cs:17-32,45-59`。

## 4. 菜单剪枝最终清单（逐项）

- **SideBar Options**（`DockCaption.ForTool` 标题栏 ⋯ 按钮菜单）：**浮动、关闭**（自动隐藏已删；Options/关闭按钮保留）。
- **Panel Options**（`DockCaption.ForTool` 标题栏 ⋯ 按钮菜单）：**浮动、关闭**（同上）。
- **浮动工具窗口 Options**（同一 `ForTool` 控件）：**浮动、关闭**（★1 范围选择，同控件一致）。
- **自动隐藏展开条标题栏 Options**（`ForBorder`）：**停靠、浮动、关闭**（未变；钉回按钮保留）。
- **底部面板组头右键菜单**（`GroupMenuOpening` 仅 `DockEdge.Bottom`）：原 **浮动、自动隐藏、分隔线、关闭全部** → 剪后 **浮动、分隔线、关闭全部**（`PruneGroupMenu` 冗余 `{自动隐藏, 关闭}`；`关闭` 集合项在当前菜单中无对应项，保留关闭全部）。
- **侧栏组头右键菜单**：保持 **浮动、自动隐藏、分隔线、关闭全部**（本单未改；保留自动隐藏能力入口）。
- **文档 tab 右键菜单**（`TabMenuOpening` 追加「在侧边栏定位」）：保持原项 + 「在侧边栏定位」，未改。
- **非文档 tab 右键菜单**：保持 **浮动、自动隐藏、关闭**（未改；能力入口保留）。

## 5. 测试数字 + AppVersion 0.3.5

- 构建：`dotnet build Mew.slnx` → Build succeeded，0 Error，2 Warning（NU1903 `Microsoft.DotNet.ILCompiler` 10.0.11，与基线一致，无新增警告）。
- 窄测：`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell` → Failed 0 / Passed 19 / Total 19（新增 10 条）。
- 全量（本分支 1 次）：
  - `dotnet test tests/Mew.Host.Tests --no-build` → Failed 5 / Passed 175 / Skipped 0 / Total 180，Duration 6 s（wall 7.1 s）。5 条失败与基线完全相同（WSL 缺 `SHELL32.dll` 等 Windows 原生依赖）。
  - `dotnet test tests/Mew.Launcher.Tests --no-build` → Failed 2 / Passed 102 / Skipped 0 / Total 104，Duration 527 ms（wall 1.3 s），与基线 2 条相同。
- 版本：`src/Mew.Host/MewHost.cs:19` `private const string AppVersion = "v0.3.5";`，用于托盘悬停提示（`:98`）。仓库无 `--version` 命令行参数（`src/Mew.Host/Program.cs` 不解析 args），版本须真机看托盘提示。

## 6. 需要 owner 真机验的清单（Windows；详见 spec「Windows 真机走查清单」）

1. 按 `docs/run.md` 构建/启动主界面；侧栏右上角标题栏只剩 Options（⋯）与关闭（×），自动隐藏 pin 不可见、不占位、无点击残影。
2. 底部面板右上角标题栏同上。
3. 点侧栏 Options 菜单只有「浮动」「关闭」，无「自动隐藏」；两项操作生效。
4. 点底部面板 Options 菜单只有「浮动」「关闭」，无「自动隐藏」；两项操作生效。
5. 文档 tab 关闭 × 悬浮显示/隐藏、tab 右键菜单（含「在侧边栏定位」）行为不变。
6. 通过非文档 tab 右键或侧栏组头右键触发自动隐藏后：展开条标题栏仍见「停靠」pin 按钮、可点回停靠；其 Options 仍为「停靠/浮动/关闭」。
7. 底部组头右键菜单只留浮动/关闭全部（实际命令菜单项的自动隐藏/关闭已剪掉）。
8. 非文档 tab 右键菜单仍带「自动隐藏」且点击生效（能力入口未删）。
9. 浮动工具窗口标题栏（★1 范围确认）：自动隐藏按钮隐藏、Options 无自动隐藏；浮动/停靠/关闭正常。若 owner 不接受此范围请回退该子范围。
10. 新建窗格/切换布局/自动隐藏后再停靠等触发 `Tune()` 的路径：按钮仍隐藏、Options 仍无自动隐藏。
11. 托盘悬停提示/关于信息显示 `v0.3.5`。
12. `dotnet publish`（Windows AOT/JIT）产物可启动，布局持久化/重启恢复如旧（既有走查项回归）。

## 7. 关键假设 + ★ 项

- 关键假设：①「改动边界」按 `DockCaption.ForTool` 工具标题栏统一处理，浮动工具窗口一并生效；`ForBorder`/文档 tab/边缘条不碰。② Options 菜单无公开事件，选用 `MewDockShell` 内反射包装私有 `_buildMenu`（.NET 10 实测可写实例 readonly 委托字段）；不改 MewUI 包/版本。③ `docs/adr/README.md` 原缺失，新建最小全量索引；README 无对应说明不改。④ 任务「票 06 收口」按建议拆 3 张票，收口票为 03。⑤ 不自行勾票/不合 develop/不 push，验收勾选留给 owner。
- ★1（浮动工具窗口 tool caption 是否一起隐藏/剪 Options）：两条路 = 全部 `ForTool` 统一（已选，同控件一致、不耦合浮动窗口结构） vs 仅主窗口停靠组（需按视觉根窗口收窄）；推翻后果 = 改判定加根窗口限制 + 补例外测试，改动仍局限 `MewDockShell`。
- ★2（Options 菜单反射包装 `_buildMenu`）：两条路 = 不改包反射包委托（已选，符合 ADR-000205 与锁版） vs 等上游公开 API/改包（阻塞且改依赖）；推翻后果 = 下次升级 MewUI 时把该反射点列入核对（字段改名/签名变化测试会红），长期应换公开 API。

## 8. 账本一行

本单用 **v0.3.5** / **ADR 000305**，下一个真版本 **v0.3.6**。

## 度量（git 时间戳）

- 解冲突轮次：0（未合 develop；分支基线 `faf7a09` 与 develop 一致）。
- 端到端耗时：约 8–9 分钟（规划文档提交 `0c8345c` 15:06:51 → 收口提交约 15:15，+0800）；若含采访/核实约 23 分钟（工作区 14:52 建立 → 收口）。
- 规划→开工间隔：`0c8345c` 15:06:51 → 票 01 提交 `341db83` 15:08:22，约 1 分 31 秒。
- 收尾耗时：票 02 提交 `3c0a48a` 15:11:45 → 收口提交约 4 分钟。
