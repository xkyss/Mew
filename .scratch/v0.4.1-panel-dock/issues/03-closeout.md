# 03: 收口——版本 v0.4.1 + 全量回归证据 + 文档/走查交接

**What to build:** 票 01/02 完成后的收口验证与交接：`src/Mew.Host/MewHost.cs:19` 的 `AppVersion` 单行提升为 `v0.4.1`（`Directory.Build.props` 的 0.2.1 不动）；`dotnet build Mew.slnx` 0 Error / 仅既有 2 条 NU1903；`dotnet test tests/Mew.Host.Tests --no-build` 与 `dotnet test tests/Mew.Launcher.Tests --no-build` **各跑 1 次**（在实现工作区 WSL 串行配置下，合并 develop 后如有冲突解决再跑 1 次），记录 Total/Passed/Failed/耗时并与 PRD 基线（Host 5 失败/179 通过/总 184；Launcher 2 失败/102 通过/总 104；失败均为 WSL 缺 Windows 原生依赖）逐条 diff，确认无新增失败；重跑窄测 `WorkbenchPanelDockLayout` 与 `MewDockShell` 并记录数字；回填 `.scratch/v0.4.1-panel-dock/PRD.md` 的「实现结果」、测试实际数字与 `issues/01`/`02` 的 `## Comments`（命令、数字、只能真机验项）；补齐 `PRD.md` Windows 真机走查清单状态；核对 ADR `docs/adr/000401-panel-dock-layout.md` 与索引 `docs/adr/README.md` 已落盘（ADR 先保持 Proposed，Windows 真机走查通过后由协调者/owner 转 Accepted）；**不自行勾票/不勾验收项**（交协调者收口）、不 push、不碰 `main`、不自行合回 develop。

**Blocked by:** 02: 持久化布局与动态显隐/自动隐藏回归（新口径持续生效）

**Status:** done

**验证命令:**
```sh
dotnet build Mew.slnx
dotnet test tests/Mew.Host.Tests --no-build
dotnet test tests/Mew.Launcher.Tests --no-build
dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~WorkbenchPanelDockLayout
dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell
```
（期望：build 0 Error / 仅既有 2 条 NU1903；Host 失败清单与基线 5 条逐条相同、Launcher 失败清单与基线 2 条逐条相同，无新增失败；窄测 Failed 0；`AppVersion` 单行为 `v0.4.1`）

**依赖/冲突面:**
- 会碰的文件：`src/Mew.Host/MewHost.cs`（版本单行）、`.scratch/v0.4.1-panel-dock/PRD.md`、`.scratch/v0.4.1-panel-dock/issues/01-panel-dock-order.md`、`issues/02-layout-persistence-dynamic.md`、`docs/adr/000401-panel-dock-layout.md`（仅记录实现结果/状态注记，不放宽决策）、`docs/adr/README.md`（如索引已由规划提交则无需再改）。
- 冲突面：依赖票 01、02 全部完成，必须排在最后；`src/Mew.Host/MewHost.cs` 的 `AppVersion` 是版本唯一来源，若并行有其它版本也会改同一行，收口票须串行。文档位于 `.scratch/v0.4.1-panel-dock/` 与 `docs/adr/000401-*`，与其它版本目录无重叠。
- 不新增/修改 `Mew.Workbench` 公开 API；不改包版本；不动 Ruova。
- Windows AOT 发布与真机走查为硬门槛（测试绿不免除），走查清单见 `PRD.md`。

- [x] `AppVersion` 单行改为 `v0.4.1`（`Directory.Build.props` 0.2.1 未动；提交 `8dd26fd`）
- [x] `dotnet build Mew.slnx` 0 Error / 仅既有 2 条 NU1903 警告（约 1.4 s）
- [x] 全量 `Mew.Host.Tests` 跑 1 次：Total 191 / Passed 186 / Failed 5 / Skipped 0，Duration 4 s；失败清单与基线 5 条逐条相同、无新增失败（新增 7 项全部通过）
- [x] 全量 `Mew.Launcher.Tests` 跑 1 次：Total 104 / Passed 102 / Failed 2 / Skipped 0，Duration 416 ms；失败清单与基线 2 条逐条相同、无新增失败
- [x] 窄测 `WorkbenchPanelDockLayout` Passed 7 / Failed 0 / Total 7（Duration 234 ms），`MewDockShell` Passed 22 / Failed 0 / Total 22（Duration 152 ms）
- [x] 回填 `PRD.md` 实现结果/测试数字，各票 `## Comments` 写清验证命令、数字与仅真机项
- [x] ADR `000401`（Proposed）与索引 `docs/adr/README.md` 已落盘；PRD/ticket 文档齐备；Windows 真机走查清单见 `PRD.md` 交 owner
- [x] 未 push、未碰 `main`、未自行合回 develop、未触碰主工作区；按协调者派单要求仅更新 `.scratch` 票文件 `Status`/验收项与 `## Comments`，未碰 Orca/Items 勾选（交协调者收口）

## Comments

## Comments

- 2026-12-17：收口完成，提交 `8dd26fd`（版本号单行提升 `v0.4.1`）与本收口文档提交。`Directory.Build.props` 0.2.1 未动；分支已包含 `develop`（ancestor）无冲突无需 merge。
- 构建：`dotnet build Mew.slnx` 0 Error / 2 Warning（仅既有 2 条 NU1903）。
- 全量：`Mew.Host.Tests` Total 191 / Passed 186 / Failed 5 / Skipped 0，Duration 4 s；失败 5 条与基线逐条相同（WSL 缺 Windows 原生依赖：`PluginHostCompositionTests.PluginHost_真实Launcher_Build成功_五区含贡献`、`PluginHostCompositionTests.PluginHost_未Build前_可重复注册模块`、`HostCompositionTests.Configure_真实Launcher加假模块_Build成功_五区含各模块贡献`、`HostCompositionTests.组装_跨模块停靠ID冲突_Build拒绝`、`PluginDllLoaderTests.Load_真实Launcher_作为T2加载成功`）；`Mew.Launcher.Tests` Total 104 / Passed 102 / Failed 2 / Skipped 0，Duration 416 ms；失败 2 条与基线逐条相同（`LauncherModuleTests.Configure_贡献五区与设置节_注册搜索源_Build通过`、`LauncherModuleTests.Configure_非SettingsService实现_仅按契约读写不崩溃`）。
- 窄测：`WorkbenchPanelDockLayout` Passed 7 / Failed 0；`MewDockShell` Passed 22 / Failed 0。
- 文档：`PRD.md` 已补「实现结果」段、实际测试数字、空边条 29 DIP 既有内缩口径 A 说明与 Windows 真机清单；`docs/adr/000401-panel-dock-layout.md` 追加实现记录（Status 保持 Proposed，真机走查通过后由协调者/owner 转 Accepted）；`docs/adr/README.md` 索引规划已落盘无需改。
- 仅真机项：Windows AOT/JIT 构建与真实窗口走查（初始布局像素、拖动分隔条、隐藏/显示、Unpin/Pin、浮动、旧布局携带启动、标题栏菜单/pin/关闭悬浮/样式、托盘关于 `v0.4.1`），以及空边缘条是否后续收掉由 owner 决定。
- 收口交接：未合并回 develop、未 push、未清理 worktree，待协调者收口（review 闸、合并、Orca Items 勾选、worktree 清理）。
- 2026-12-17：协调者已合并回 develop（`5927c1f`）并清 worktree;owner Windows 真机走查确认通过，ADR `000401` 转 Accepted，PRD 真机清单勾选。
