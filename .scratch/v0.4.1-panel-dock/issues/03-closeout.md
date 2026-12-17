# 03: 收口——版本 v0.4.1 + 全量回归证据 + 文档/走查交接

**What to build:** 票 01/02 完成后的收口验证与交接：`src/Mew.Host/MewHost.cs:19` 的 `AppVersion` 单行提升为 `v0.4.1`（`Directory.Build.props` 的 0.2.1 不动）；`dotnet build Mew.slnx` 0 Error / 仅既有 2 条 NU1903；`dotnet test tests/Mew.Host.Tests --no-build` 与 `dotnet test tests/Mew.Launcher.Tests --no-build` **各跑 1 次**（在实现工作区 WSL 串行配置下，合并 develop 后如有冲突解决再跑 1 次），记录 Total/Passed/Failed/耗时并与 PRD 基线（Host 5 失败/179 通过/总 184；Launcher 2 失败/102 通过/总 104；失败均为 WSL 缺 Windows 原生依赖）逐条 diff，确认无新增失败；重跑窄测 `WorkbenchPanelDockLayout` 与 `MewDockShell` 并记录数字；回填 `.scratch/v0.4.1-panel-dock/PRD.md` 的「实现结果」、测试实际数字与 `issues/01`/`02` 的 `## Comments`（命令、数字、只能真机验项）；补齐 `PRD.md` Windows 真机走查清单状态；核对 ADR `docs/adr/000401-panel-dock-layout.md` 与索引 `docs/adr/README.md` 已落盘（ADR 先保持 Proposed，Windows 真机走查通过后由协调者/owner 转 Accepted）；**不自行勾票/不勾验收项**（交协调者收口）、不 push、不碰 `main`、不自行合回 develop。

**Blocked by:** 02: 持久化布局与动态显隐/自动隐藏回归（新口径持续生效）

**Status:** ready-for-agent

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

- [ ] `AppVersion` 单行改为 `v0.4.1`（`Directory.Build.props` 0.2.1 未动）
- [ ] `dotnet build Mew.slnx` 0 Error / 仅既有 2 条 NU1903 警告
- [ ] 全量 `Mew.Host.Tests` 跑 1 次并记录 Total/Passed/Failed/耗时；失败清单与基线 5 条逐条相同、无新增失败
- [ ] 全量 `Mew.Launcher.Tests` 跑 1 次并记录 Total/Passed/Failed/耗时；失败清单与基线 2 条逐条相同、无新增失败
- [ ] 窄测 `WorkbenchPanelDockLayout` 与 `MewDockShell` 全绿并记录数字
- [ ] 回填 `PRD.md` 实现结果/测试数字，各票 `## Comments` 写清验证命令、数字与仅真机项
- [ ] ADR `000401`（Proposed）与索引已落盘；PRD/ticket 文档齐备；Windows 真机走查清单交 owner
- [ ] 未 push、未碰 `main`、未自行合回 develop、未自行勾票/勾验收项、主工作区未触碰

## Comments
