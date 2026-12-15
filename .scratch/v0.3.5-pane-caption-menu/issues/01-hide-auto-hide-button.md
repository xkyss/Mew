# 01: 隐藏侧栏/面板标题栏的自动隐藏按钮（含判定与幂等）

**What to build:** 侧栏与底部面板工具标题栏（MewDock `DockCaption`，`ForTool`）不再显示自动隐藏（pin）按钮图标，Options 与关闭按钮保留；自动隐藏展开条（`ForBorder`）的停靠 pin、文档 tab（`FlexTabButton`）与边缘条按钮（`FlexBorderButton`/`ExtendedBorderButton`）不被误伤。判定收敛为纯函数，`Tune()` 幂等可反复调用。

**Blocked by:** None (can start immediately)

**Status:** done

- [x] 按钮判定为纯函数：仅匹配 `MewUIDockString.ToolTipAutoHide.Value` 当前文案；「停靠」「关闭」「Options」/null 不匹配
- [x] `MewDockShell.Tune()` 隐藏所有工具 `DockCaption` 中的自动隐藏按钮（`IsVisible=false`），保留 Options/关闭
- [x] 自动隐藏展开条 `ForBorder` 的「停靠」按钮保持可见；文档 tab 与边缘条按钮不受影响
- [x] `Tune()` 连调两次幂等：新增内部计数测试缝（`HiddenAutoHideButtonCount`）稳定；空停靠连调不抛且计数 0
- [x] 窄测全绿（`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`），且不新增基线失败
- [x] 构建零新错误/新警告（`dotnet build Mew.slnx`）

## Comments

- 2026-12-15（WSL 无头验证）已实施：`MewDockShell.Tune()` 新增 `HideAutoHideButtons()`，只处理 `Aprillz.MewUI.MewDock.Extended.DockCaption` 的 `DockPanel` 子按钮，判定纯函数 `IsAutoHideButtonToolTip(string?)` 比对当前 `MewUIDockString.ToolTipAutoHide.Value`，命中后 `IsVisible=false` 并以 `HashSet<object>` 记数（内部测试缝 `HiddenAutoHideButtonCount`）。文档 tab 是 `FlexTabButton`、边缘条是 `FlexBorderButton`/`ExtendedBorderButton`，均不在 `DockCaption` 判定内；`ForBorder` 展开条的按钮 tooltip 为 `ToolTipDock`（停靠）不匹配，保持可见。
- 窄测命令与结果：`dotnet build Mew.slnx` 通过（0 Error；仅既有 NU1903 警告）；`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell` → Failed 0, Passed 13, Skipped 0, Total 13, Duration 143 ms。覆盖：纯函数判定（自动隐藏 vs 停靠/关闭/Options/null）、真实无头 `DockingManager` 下侧栏+面板工具标题栏自动隐藏按钮隐藏且 Options/关闭可见、`ForBorder` 展开条停靠按钮保持可见、`Tune` 连调两次计数稳定且按钮保持隐藏、空停靠计数 0。
- 仅能真机验证：按钮在 Windows 真实窗口的像素显隐/占位与点击区域（见 spec「Windows 真机走查清单」）；本票未自行勾选验收项。

> 协调者收口（2026-12-15，合并 `3e62a1c`）：可机器验的验收项已勾（窄测 19/19；全量 Host 5 失败/175 通过、Launcher 2 失败/102 通过 —— 失败项与 develop 基线完全相同，均为 WSL 缺 Windows 原生依赖；`dotnet build Mew.slnx` 0 error/2 既有 NU1903 警告）。Windows 真机走查清单见 `spec.md` 与票 03。
