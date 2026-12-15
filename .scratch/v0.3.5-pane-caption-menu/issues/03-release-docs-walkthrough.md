# 03: 版本与文档收口（v0.3.5 / ADR 000305 / 真机清单）

**What to build:** 版本号唯一来源提升为 `v0.3.5`；ADR 000305 与 ADR 索引落盘（Status Proposed）；spec 补实现结果、测试数字与 Windows 真机走查清单；各票填写验证记录；README 无对应说明则记录不改；全量回归一次并对照基线失败清单。

**Blocked by:** 02: Options 菜单剪掉自动隐藏项（统一纯函数 + 幂等接线）

**Status:** done

- [x] `src/Mew.Host/MewHost.cs` 的 `AppVersion` 单行改为 `v0.3.5`（`Directory.Build.props` 的 0.2.1 不动）
- [x] `docs/adr/000305-pane-caption-menu-trim.md` Status Proposed 落盘；`docs/adr/README.md` 索引列入 000305
- [x] `.scratch/v0.3.5-pane-caption-menu/spec.md` 补实现结果与真机清单；各票 `## Comments` 记录验证命令/数字与仅真机项（不自行勾票）
- [x] README 无对应说明无需补；如有遗漏按实际补记
- [x] 全量测试跑 1 次（Host/Launcher），对照基线失败清单无新增失败
- [x] `dotnet build Mew.slnx` 通过（零新错误/新警告）

## Comments

- 2026-12-15（WSL 无头验证）已完成收口：
  - 版本：`src/Mew.Host/MewHost.cs` 的 `AppVersion` 单行 `v0.3.4` → `v0.3.5`；`Directory.Build.props` 的 0.2.1 未动；仓库无 `--version` CLI，版本经托盘悬停提示（真机核对）。
  - 文档：`docs/adr/000305-pane-caption-menu-trim.md`（Status Proposed）已落盘，`docs/adr/README.md` 新建最小全量索引并列入 000305-01；`spec.md` 补实现结果与 Windows 真机走查清单；README 无对应说明未改；各票 Comments 记录命令/数字（不自行勾票）。
  - 构建：`dotnet build Mew.slnx` → 0 Error / 2 Warning（NU1903 既有，与基线一致）。
  - 全量测试（本分支跑 1 次）：Host `Failed 5 / Passed 175 / Total 180`（约 6s，失败清单与基线 5 条完全相同：WSL 缺 SHELL32.dll 等）；Launcher `Failed 2 / Passed 102 / Total 104`（约 0.5s，与基线 2 条相同）。无新增失败。
  - 窄测：`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell` → Failed 0 / Passed 19 / Total 19。
  - 仅真机验证项：Windows 真实窗口的按钮显隐/占位/点击、Options 菜单实际弹出与操作、浮动工具窗口范围确认、托盘版本提示，清单见 `spec.md`「Windows 真机走查清单」。

> 协调者收口（2026-12-15，合并 `3e62a1c`）：可机器验的验收项已勾（窄测 19/19；全量 Host 5 失败/175 通过、Launcher 2 失败/102 通过 —— 失败项与 develop 基线完全相同，均为 WSL 缺 Windows 原生依赖；`dotnet build Mew.slnx` 0 error/2 既有 NU1903 警告）。Windows 真机走查清单见 `spec.md` 与票 03。
