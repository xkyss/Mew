# 04: 收口——全量回归证据 + 报告 + 交接清单

**What to build:** 票 01→03 完成后的收口验证与交接（不在票内自行勾选验收项，由协调者收口勾）：`dotnet build Mew.slnx` 0 error（仅既有 2 条 NU1903）；`dotnet test tests/Mew.Host.Tests --no-build` 与 `dotnet test tests/Mew.Launcher.Tests --no-build` **各跑 1 次**，记录 Total/Passed/Failed/耗时并与基线（Host 5 失败/176 通过、Launcher 2 失败/102 通过）diff 失败清单，确认无新增失败；回填 `.scratch/v0.4.0-mewui-upgrade/{spec.md,report.md}` 与各票 `## Comments`（命令、数字、只能真机验项）；汇总 0.23.0 破坏性变更清单、反射/workaround 核对结果、关键假设 + ★ 项（含 Ruova 0.22.1 风险评估）、Windows 真机走查清单、账本一行（本单 v0.4.0 / ADR 000400-01，下一个真版本 v0.4.1）。

**Blocked by:** 03: 版本 v0.4.0 + ADR/锁版注记/索引/spec/走查清单

**Status:** done

- [x] `dotnet build Mew.slnx` → 0 Error，仅既有 NU1903 ×2
- [x] `Mew.Host.Tests` 全量跑 1 次：记录 Total/Passed/Failed/耗时；与基线失败清单 diff 无新增失败
- [x] `Mew.Launcher.Tests` 全量跑 1 次：记录 Total/Passed/Failed/耗时；与基线失败清单 diff 无新增失败
- [x] 窄测 `--filter FullyQualifiedName~MewDockShell` 全绿并记录数字
- [x] 回填 spec 实现结果（含最终全量数字/耗时）、report.md（7 节：四阶段产出 / 0.23 破坏性清单与原始编译报错 / 每票改动+提交+测试数字 / 反射与 workaround 核对 / 关键假设+★含 Ruova / 真机走查清单 / 账本一行）
- [x] 各票 `## Comments` 写清验证命令、数字、只能真机验的项；**不自行勾票、不自行勾验收项**
- [x] 确认无 push、无碰 main、无自行合 develop、主工作区 `/home/xkyii/code/Mew` 保持干净未碰

## Comments

- 2026-12-16（WSL，收口）：`dotnet build Mew.slnx` → Build succeeded，0 Error / 2 Warning（仅既有 NU1903 `Microsoft.DotNet.ILCompiler` 10.0.11，restore 一条 + build 一条）。
- 全量（各跑 1 次，本分支）：
  - `dotnet test tests/Mew.Host.Tests --no-build` → **Failed 5 / Passed 178 / Skipped 0 / Total 183 / Duration 4 s（wall 5.58 s）**；失败逐条与基线相同（`HostCompositionTests.Configure_真实Launcher加假模块_Build成功_五区含各模块贡献`、`HostCompositionTests.组装_跨模块停靠ID冲突_Build拒绝`、`PluginDllLoaderTests.Load_真实Launcher_作为T2加载成功`、`PluginHostCompositionTests.PluginHost_未Build前_可重复注册模块`、`PluginHostCompositionTests.PluginHost_真实Launcher_Build成功_五区含贡献`，均缺 `SHELL32.dll`）；基线 176 通过/5 失败（总 181），本轮新增 2 项窄测（总 183/通过 178），**无新增失败**。
  - `dotnet test tests/Mew.Launcher.Tests --no-build` → **Failed 2 / Passed 102 / Skipped 0 / Total 104 / Duration 390 ms（wall 1.28 s）**；失败逐条与基线相同（`LauncherModuleTests.Configure_贡献五区与设置节_注册搜索源_Build通过`、`LauncherModuleTests.Configure_非SettingsService实现_仅按契约读写不崩溃`，缺 `SHELL32.dll`），**无新增失败**。
- 窄测最终：`dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell` → Failed 0 / Passed 22 / Total 22 / Duration 144 ms。
- 交付文档：`.scratch/v0.4.0-mewui-upgrade/spec.md` 已回填实现结果/全量数字/Windows 走查清单；`.scratch/v0.4.0-mewui-upgrade/report.md` 7 节交付报告（含 0.23 破坏性清单、每票提交、反射/workaround 核对、关键假设+★ 含 Ruova 风险、真机清单、账本一行）。
- 提交纪律核对：未 push、未碰 `main`、未自行建/删 worktree、未自行合回 develop、未自行勾票/勾验收项；主工作区 `/home/xkyii/code/Mew` 未触碰。提交：`docs(scratch): 票 04 收口回归证据与交付报告`（SHA 见 `git log --grep="票 04"`）。
- 只能真机验：见 spec/report 第 6 节 Windows 走查清单（AOT 发布、五区/主题/托盘/热键/标题栏/侧栏面板菜单/分隔条/tab 关闭悬浮/#253 单击/系统关机等）；交接给协调者收口勾票。

> 协调者收口（2026-12-16，合并 `9190d88`）：可用命令验的验收项已勾（窄测 22/22、Host 5 失败/178 通过、Launcher 2 失败/102 通过 均与基线失败清单逐条一致、`dotnet build Mew.slnx` 0 error / 2 既有 NU1903、`AppVersion = v0.4.0`）。Windows AOT 发布与真机走查清单在 `spec.md` 与票 03/04（待 owner）。
