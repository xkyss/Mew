# 01: 隐藏侧栏/面板标题栏的自动隐藏按钮（含判定与幂等）

**What to build:** 侧栏与底部面板工具标题栏（MewDock `DockCaption`，`ForTool`）不再显示自动隐藏（pin）按钮图标，Options 与关闭按钮保留；自动隐藏展开条（`ForBorder`）的停靠 pin、文档 tab（`FlexTabButton`）与边缘条按钮（`FlexBorderButton`/`ExtendedBorderButton`）不被误伤。判定收敛为纯函数，`Tune()` 幂等可反复调用。

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] 按钮判定为纯函数：仅匹配 `MewUIDockString.ToolTipAutoHide.Value` 当前文案；「停靠」「关闭」「Options」/null 不匹配
- [ ] `MewDockShell.Tune()` 隐藏所有工具 `DockCaption` 中的自动隐藏按钮（`IsVisible=false`），保留 Options/关闭
- [ ] 自动隐藏展开条 `ForBorder` 的「停靠」按钮保持可见；文档 tab 与边缘条按钮不受影响
- [ ] `Tune()` 连调两次幂等：新增内部计数测试缝（`HiddenAutoHideButtonCount`）稳定；空停靠连调不抛且计数 0
- [ ] 窄测全绿（`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`），且不新增基线失败
- [ ] 构建零新错误/新警告（`dotnet build Mew.slnx`）

## Comments

- 待实施。
