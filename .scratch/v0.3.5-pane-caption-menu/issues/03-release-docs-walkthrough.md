# 03: 版本与文档收口（v0.3.5 / ADR 000305 / 真机清单）

**What to build:** 版本号唯一来源提升为 `v0.3.5`；ADR 000305 与 ADR 索引落盘（Status Proposed）；spec 补实现结果、测试数字与 Windows 真机走查清单；各票填写验证记录；README 无对应说明则记录不改；全量回归一次并对照基线失败清单。

**Blocked by:** 02: Options 菜单剪掉自动隐藏项（统一纯函数 + 幂等接线）

**Status:** ready-for-agent

- [ ] `src/Mew.Host/MewHost.cs` 的 `AppVersion` 单行改为 `v0.3.5`（`Directory.Build.props` 的 0.2.1 不动）
- [ ] `docs/adr/000305-pane-caption-menu-trim.md` Status Proposed 落盘；`docs/adr/README.md` 索引列入 000305
- [ ] `.scratch/v0.3.5-pane-caption-menu/spec.md` 补实现结果与真机清单；各票 `## Comments` 记录验证命令/数字与仅真机项（不自行勾票）
- [ ] README 无对应说明无需补；如有遗漏按实际补记
- [ ] 全量测试跑 1 次（Host/Launcher），对照基线失败清单无新增失败
- [ ] `dotnet build Mew.slnx` 通过（零新错误/新警告）

## Comments

- 待实施。
