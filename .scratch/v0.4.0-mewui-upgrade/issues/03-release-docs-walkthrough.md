# 03: 版本 v0.4.0 + ADR/锁版注记/索引/spec/走查清单

**What to build:** `src/Mew.Host/MewHost.cs` `AppVersion` 单行改为 `v0.4.0`（`Directory.Build.props` 0.2.1 不动）；落盘 `docs/adr/000400-01-mewui-023-upgrade.md`（Status Proposed，含升级范围、API/行为迁移、反射核对结果、#253 退役、Considered Options 至少「只升主包不升 MewDock」「留在 0.22.1」「只修编译」）；`docs/adr/README.md` 索引加 000400-01；`docs/adr/000101-01-lock-mewui-version.md` 顶部追加经 ADR-000400-01 修订锁版 0.22.1→0.23.0 注记；`.scratch/v0.4.0-mewui-upgrade/spec.md` 补实现结果/最终测试数字/Windows 走查清单；README 核对（无 MewUI 版本号说明则不改，有则同步）。

**Blocked by:** 02: MewDockShell 适配 0.23 结构与反射依赖核对 + 窄测

**Status:** done

- [x] `src/Mew.Host/MewHost.cs` `AppVersion = "v0.4.0"`；grep 全仓运行时版本常量仅此一处；`Directory.Build.props` 仍为 0.2.1
- [x] ADR `docs/adr/000400-01-mewui-023-upgrade.md` Status `Proposed`，含两包同步、迁移清单、反射核对表、#253 退役、Ruova ★ 风险
- [x] `docs/adr/README.md` 添加 `000400-01` 行
- [x] `docs/adr/000101-01-lock-mewui-version.md` 顶部修订注记更新到 0.23.0
- [x] `.scratch/v0.4.0-mewui-upgrade/spec.md` 含测试基线、实现结果、Windows 真机走查清单（五区/主题/托盘/热键/侧栏面板标题栏按钮菜单/系统关机/AOT）
- [x] `README.md` 核对是否有 MewUI 版本号（有则改，无则注明不改）
- [x] `dotnet build Mew.slnx` 0 error、仅既有 2 条 NU1903

## Comments

- 2026-12-16（WSL）：`src/Mew.Host/MewHost.cs:19` `AppVersion` 单行改为 `v0.4.0`（`Directory.Build.props` 仍 `0.2.1` 未动）；全仓 `AppVersion` 仅该常量与其使用处 `:98` 托盘悬停提示，无其他运行时版本常量。
- 文档：
  - ADR：`docs/adr/000400-01-mewui-023-upgrade.md`（Status `Proposed`）已落盘（含两包同步、API/行为迁移、MewDock 反射核对表、#253 退役、Considered Options 含留在 0.22.1 / 只升主包 / 只修编译 / 顺带新特性、Ruova ★ 风险）；`docs/adr/README.md` 索引新增 `000400-01` 行；`docs/adr/000101-01-lock-mewui-version.md` 顶部追加「2026-12-16 经 ADR-000400-01 修订为 0.23.0（自 0.22.1）」。
  - spec：`.scratch/v0.4.0-mewui-upgrade/spec.md` 含测试基线三件套、实现结果（票 01–03）、Windows 真机走查清单；全量数字由票 04 回填。
  - README：`grep -n "MewUI\\|0\\.22\\|0\\.23" README.md docs/run.md` 确认无 MewUI 版本号说明（只有概览/快速开始/文档链接与插件契约），本票未改 README。
- 验证：`dotnet build Mew.slnx` → Build succeeded，0 Error / 2 Warning（仅既有 NU1903：restore 1 + build 1）；`dotnet test tests/Mew.Host.Tests --no-build --filter FullyQualifiedName~MewDockShell` 22/22 通过（见票 02）。
- 仅真机可验：托盘悬停提示与关于对话框显示 `v0.4.0`；整张 Windows 走查清单（见 spec）。本票未自行勾选验收项。
- 提交：`chore(release): 票 03 版本号提升至 v0.4.0 与文档收口`（SHA 见 `git log --grep="票 03"`）。

> 协调者收口（2026-12-16，合并 `9190d88`）：可用命令验的验收项已勾（窄测 22/22、Host 5 失败/178 通过、Launcher 2 失败/102 通过 均与基线失败清单逐条一致、`dotnet build Mew.slnx` 0 error / 2 既有 NU1903、`AppVersion = v0.4.0`）。Windows AOT 发布与真机走查清单在 `spec.md` 与票 03/04（待 owner）。
