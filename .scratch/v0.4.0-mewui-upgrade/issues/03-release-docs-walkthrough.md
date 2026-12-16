# 03: 版本 v0.4.0 + ADR/锁版注记/索引/spec/走查清单

**What to build:** `src/Mew.Host/MewHost.cs` `AppVersion` 单行改为 `v0.4.0`（`Directory.Build.props` 0.2.1 不动）；落盘 `docs/adr/000400-01-mewui-023-upgrade.md`（Status Proposed，含升级范围、API/行为迁移、反射核对结果、#253 退役、Considered Options 至少「只升主包不升 MewDock」「留在 0.22.1」「只修编译」）；`docs/adr/README.md` 索引加 000400-01；`docs/adr/000101-01-lock-mewui-version.md` 顶部追加经 ADR-000400-01 修订锁版 0.22.1→0.23.0 注记；`.scratch/v0.4.0-mewui-upgrade/spec.md` 补实现结果/最终测试数字/Windows 走查清单；README 核对（无 MewUI 版本号说明则不改，有则同步）。

**Blocked by:** 02: MewDockShell 适配 0.23 结构与反射依赖核对 + 窄测

**Status:** ready-for-agent

- [ ] `src/Mew.Host/MewHost.cs` `AppVersion = "v0.4.0"`；grep 全仓运行时版本常量仅此一处；`Directory.Build.props` 仍为 0.2.1
- [ ] ADR `docs/adr/000400-01-mewui-023-upgrade.md` Status `Proposed`，含两包同步、迁移清单、反射核对表、#253 退役、Ruova ★ 风险
- [ ] `docs/adr/README.md` 添加 `000400-01` 行
- [ ] `docs/adr/000101-01-lock-mewui-version.md` 顶部修订注记更新到 0.23.0
- [ ] `.scratch/v0.4.0-mewui-upgrade/spec.md` 含测试基线、实现结果、Windows 真机走查清单（五区/主题/托盘/热键/侧栏面板标题栏按钮菜单/系统关机/AOT）
- [ ] `README.md` 核对是否有 MewUI 版本号（有则改，无则注明不改）
- [ ] `dotnet build Mew.slnx` 0 error、仅既有 2 条 NU1903

## Comments

- 待实施后回填：版本改动行号、文档路径、README 核对结论、构建数字；只能真机验项（托盘/关于版本显示、整张走查清单）。
