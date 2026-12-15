# 02: Options 菜单剪掉自动隐藏项（统一纯函数 + 幂等接线）

**What to build:** 侧栏/底部面板（及同控件工具组）标题栏 `DockCaption` 的 Options 菜单不再出现「自动隐藏」，最终为「浮动 / 关闭」；底边组头右键菜单既有剪枝（自动隐藏/关闭）保持且与 Options 共用一套纯函数与字符串表当前值；其余菜单（文档 tab 右键含「在侧边栏定位」）不变。

**Blocked by:** 01: 隐藏侧栏/面板标题栏的自动隐藏按钮（含判定与幂等）

**Status:** done

- [x] 通用纯函数 `PruneMenuTexts(texts, redundant)` 与 `PruneMenu(menu, redundant)` 为唯一修剪实现；Options 冗余集合取 `{ MenuAutoHide.Value }`（保留浮动/关闭）；分组冗余集合维持 `{ MenuAutoHide.Value, MenuClose.Value }`（保留浮动/关闭全部）
- [x] `Tune()` 幂等包装 `DockCaption` 私有 `_buildMenu` 委托（`HashSet<object>` 去重 + 内部计数测试缝 `ConfiguredCaptionMenuCount`）；重复 `Tune()` 不重复包装
- [x] 真实无头 `DockingManager` 集成测试：已接线 `DockCaption` 构建的真实 Options 菜单包含浮动/关闭、不含自动隐藏；`ForBorder` 菜单保持停靠/浮动/关闭
- [x] 既有分组菜单纯函数与真实菜单测试继续通过；`WorkbenchView` 底部组菜单剪枝入口不改
- [x] 窄测全绿（`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`），且不新增基线失败
- [x] 构建零新错误/新警告（`dotnet build Mew.slnx`）

## Comments

- 2026-12-15（WSL 无头验证）已实施：`MewDockShell` 的菜单剪枝收敛为通用纯函数 `PruneMenuTexts` + `PruneMenu`；`PruneGroupMenu`（底边组头，冗余 `{MenuAutoHide, MenuClose}`）与新增 `PruneToolOptionsMenu`（标题栏 Options，冗余 `{MenuAutoHide}`）共用实现，冗余集合取 `MewUIDockString` 当前值；`PruneGroupMenuTexts` 保留为转发兼容入口。
- Options 菜单接入：`Tune()` 新增 `PruneToolCaptionMenus()`，反射包装 `DockCaption` 私有 `_buildMenu` 委托（原构建照跑后调 `PruneToolOptionsMenu`）；`_configuredCaptionMenus` 去重、内部计数 `ConfiguredCaptionMenuCount` 锁幂等；不依赖不存在的公开事件（MewDock 0.22.1 的 Options 菜单不走 `TabMenuOpening`/`GroupMenuOpening`）。
- **核实补充（0.22.1 命令菜单项）**：`MenuItem(Command)` 的 `Text` 属性为空，实际显示文案在 `Command.Presentation.DisplayText`；改用 `MenuItem.ToString()`（内部走 `GetParsedText()`）取有效文案，否则 Options 与真实分组菜单的命令项都会匹配不到。补了真实命令菜单项用例 `PruneGroupMenu_真实命令菜单项_按显示文案摘除自动隐藏与关闭`。
- 窄测命令与结果：`dotnet build Mew.slnx` 通过（0 Error，仅既有 NU1903 警告）；`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell` → Failed 0, Passed 19, Skipped 0, Total 19, Duration 124 ms。覆盖：Options 冗余集合、通用纯函数、真实 `ContextMenu`（文本项+命令项）、真实无头 `DockCaption` Options 菜单构建（工具组仅浮动/关闭；`ForBorder` 停靠/浮动/关闭）、`Tune` 连调计数稳定且菜单项不重复。
- 仅能真机验证：Windows 真实窗口点击 Options 弹出菜单、菜单项点击生效（浮动/关闭），见 spec「Windows 真机走查清单」；本票未自行勾选验收项。

> 协调者收口（2026-12-15，合并 `3e62a1c`）：可机器验的验收项已勾（窄测 19/19；全量 Host 5 失败/175 通过、Launcher 2 失败/102 通过 —— 失败项与 develop 基线完全相同，均为 WSL 缺 Windows 原生依赖；`dotnet build Mew.slnx` 0 error/2 既有 NU1903 警告）。Windows 真机走查清单见 `spec.md` 与票 03。
