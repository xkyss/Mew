# 04: 收口——全量回归证据 + 报告 + 交接清单

**What to build:** 票 01→03 完成后的收口验证与交接（不在票内自行勾选验收项，由协调者收口勾）：`dotnet build Mew.slnx` 0 error（仅既有 2 条 NU1903）；`dotnet test tests/Mew.Host.Tests --no-build` 与 `dotnet test tests/Mew.Launcher.Tests --no-build` **各跑 1 次**，记录 Total/Passed/Failed/耗时并与基线（Host 5 失败/176 通过、Launcher 2 失败/102 通过）diff 失败清单，确认无新增失败；回填 `.scratch/v0.4.0-mewui-upgrade/{spec.md,report.md}` 与各票 `## Comments`（命令、数字、只能真机验项）；汇总 0.23.0 破坏性变更清单、反射/workaround 核对结果、关键假设 + ★ 项（含 Ruova 0.22.1 风险评估）、Windows 真机走查清单、账本一行（本单 v0.4.0 / ADR 000400-01，下一个真版本 v0.4.1）。

**Blocked by:** 03: 版本 v0.4.0 + ADR/锁版注记/索引/spec/走查清单

**Status:** ready-for-agent

- [ ] `dotnet build Mew.slnx` → 0 Error，仅既有 NU1903 ×2
- [ ] `Mew.Host.Tests` 全量跑 1 次：记录 Total/Passed/Failed/耗时；与基线失败清单 diff 无新增失败
- [ ] `Mew.Launcher.Tests` 全量跑 1 次：记录 Total/Passed/Failed/耗时；与基线失败清单 diff 无新增失败
- [ ] 窄测 `--filter FullyQualifiedName~MewDockShell` 全绿并记录数字
- [ ] 回填 spec 实现结果（含最终全量数字/耗时）、report.md（7 节：四阶段产出 / 0.23 破坏性清单与原始编译报错 / 每票改动+提交+测试数字 / 反射与 workaround 核对 / 关键假设+★含 Ruova / 真机走查清单 / 账本一行）
- [ ] 各票 `## Comments` 写清验证命令、数字、只能真机验的项；**不自行勾票、不自行勾验收项**
- [ ] 确认无 push、无碰 main、无自行合 develop、主工作区 `/home/xkyii/code/Mew` 保持干净未碰

## Comments

- 待实施后回填：全量两工程数字/耗时/失败差异、构建与窄测最终数字、报告路径、交接说明（协调者勾票）。
