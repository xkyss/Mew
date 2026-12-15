# 02: Options 菜单剪掉自动隐藏项（统一纯函数 + 幂等接线）

**What to build:** 侧栏/底部面板（及同控件工具组）标题栏 `DockCaption` 的 Options 菜单不再出现「自动隐藏」，最终为「浮动 / 关闭」；底边组头右键菜单既有剪枝（自动隐藏/关闭）保持且与 Options 共用一套纯函数与字符串表当前值；其余菜单（文档 tab 右键含「在侧边栏定位」）不变。

**Blocked by:** 01: 隐藏侧栏/面板标题栏的自动隐藏按钮（含判定与幂等）

**Status:** ready-for-agent

- [ ] 通用纯函数 `PruneMenuTexts(texts, redundant)` 与 `PruneMenu(menu, redundant)` 为唯一修剪实现；Options 冗余集合取 `{ MenuAutoHide.Value }`（保留浮动/关闭）；分组冗余集合维持 `{ MenuAutoHide.Value, MenuClose.Value }`（保留浮动/关闭全部）
- [ ] `Tune()` 幂等包装 `DockCaption` 私有 `_buildMenu` 委托（`HashSet<object>` 去重 + 内部计数测试缝 `ConfiguredCaptionMenuCount`）；重复 `Tune()` 不重复包装
- [ ] 真实无头 `DockingManager` 集成测试：已接线 `DockCaption` 构建的真实 Options 菜单包含浮动/关闭、不含自动隐藏；`ForBorder` 菜单保持停靠/浮动/关闭
- [ ] 既有分组菜单纯函数与真实菜单测试继续通过；`WorkbenchView` 底部组菜单剪枝入口不改
- [ ] 窄测全绿（`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`），且不新增基线失败
- [ ] 构建零新错误/新警告（`dotnet build Mew.slnx`）

## Comments

- 待实施。
