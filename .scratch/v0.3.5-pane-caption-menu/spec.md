# v0.3.5 侧栏/面板标题栏菜单收敛规格

Status: ready-for-agent

> 版本: v0.3.5
> 对应 ADR: `docs/adr/000305-pane-caption-menu-trim.md`（延续 ADR-000205 单 adapter 边界，不改 ADR-000101-01 锁版号）
> 输入: owner 原话「调整 SideBar 和 Panel 的右上角菜单：1. 隐藏或移除"自动隐藏"按钮图标；2. 检查"Options"是否可以自定义菜单内容」；已拍板：项目是 Mew、版本 v0.3.5、ADR 000305、**Options 菜单里的「自动隐藏」也一起删掉**。

## Problem Statement

Workbench 侧栏与底部面板的右上角工具标题栏（MewDock 的 `DockCaption`，`ForTool` 形态）右侧有三个按钮：Options（⋯）、自动隐藏（pin）、关闭（×）；点 Options 弹出自带菜单「浮动 / 自动隐藏 / 关闭」。其中「自动隐藏」按钮与菜单项占位且与用户期望的简洁标题栏不符，owner 要求把两者从这个标题栏入口去掉，同时保留 Options 与关闭，并保持文档 tab 的关闭/右键行为、自动隐藏展开条的钉回按钮不受影响。

同时需要确认「Options 菜单是否可以自定义」。核实结论：MewDock 0.22.1 的 Options 菜单由 `DockCaption` 私有构建委托生成，**没有**公开事件/属性可自定义；只有 tab 右键与组头右键菜单走 `DockingManager.TabMenuOpening` / `GroupMenuOpening`。因此本版通过 MewDock 适配层（`MewDockShell`）在既有幂等 `Tune()` 里做反射适配，不改 MewUI 包与版本。

## Solution

- 侧栏/底部面板（以及同控件的浮动工具窗口）的 `DockCaption`：隐藏 tooltip 为当前 `MewUIDockString.ToolTipAutoHide.Value` 的自动隐藏按钮（`IsVisible=false`），保留 Options 与关闭按钮；`ForBorder` 展开条的「停靠」按钮不受影响。
- Options 菜单：在 adapter 中包装 `DockCaption` 私有菜单构建委托，用统一纯函数剪掉文案等于当前 `MewUIDockString.MenuAutoHide.Value` 的项，菜单收敛为 **浮动 / 关闭**。
- 底边组头右键菜单沿用既有剪枝（自动隐藏 / 关闭 → 保留浮动 / 关闭全部），与 Options 共用一套纯函数与字符串表当前值，不重复/冲突。
- 能力入口不删除：`UnpinTool` / `DockPane.Unpin()` / `DockGroup.Unpin()`、非文档 tab 右键菜单、侧栏组头右键菜单仍可触发自动隐藏。
- 版本收口：`AppVersion` 提升为 `v0.3.5`，补齐 ADR 000305 与索引、spec 实现记录与 Windows 真机清单。

## User Stories

1. As 用户, I want 侧栏和底部面板标题栏不再显示「自动隐藏」按钮图标, so that 标题栏只保留 Options 与关闭，视觉更简洁。
2. As 用户, I want 点 Options 弹出的菜单不再有「自动隐藏」, so that 菜单只剩真正需要的浮动/关闭操作。
3. As 用户, I want Options 菜单仍保留「浮动」与「关闭」, so that 原有窗口/面板操作不丢失。
4. As 用户, I want 标题栏的 Options（⋯）按钮与关闭（×）按钮照常显示可用, so that 隐藏自动隐藏按钮不会连带破坏其它按钮。
5. As 用户, I want 文档 tab 的按钮和右键菜单（含「在侧边栏定位」）保持原样, so that 编辑器区交互不被误伤。
6. As 用户, I want 自动隐藏展开条上的钉回按钮（停靠）保持原样, so that 自动隐藏工具的恢复路径不受影响。
7. As 用户, I want 底边组头右键菜单继续只留浮动/关闭全部（不重复出现自动隐藏/关闭）, so that v0.2.5 起的菜单去重行为不回归。
8. As 用户, I want 自动隐藏功能仍可通过其它既有入口（如非文档 tab 右键、侧栏组头右键、模型 API）触发, so that 视觉收敛不等于能力被删。
9. As 框架主人, I want 所有 MewDock internal/私有触碰仍集中在 `MewDockShell` 且 `Tune()` 保持幂等, so that MewUI 升级排查面不扩散（ADR-000205）。
10. As 框架主人, I want 不改 MewUI 包与版本、不引入新包, so that 锁版决策（ADR-000101-01）与依赖稳定性不被破坏。
11. As 开发者, I want 按钮判定与菜单剪枝收敛成可无头测试的纯函数并有真实 `DockingManager` 窄测, so that 反射字段/视觉树/文案漂移会立刻变红。
12. As 文档读者, I want ADR 000305、ADR 索引与本版真机走查清单齐备, so that 决策与验收可追溯。
13. As 用户, I want 托盘悬停提示与关于信息使用 v0.3.5, so that 版本号唯一来源与历史先例一致。
14. As 框架主人, I want 每个 ticket 独立提交并记录验证命令/数字, so that 收口可逐票核对。

## Implementation Decisions

- **按钮隐藏**：在 `MewDockShell.Tune()` 中遍历视觉树，仅对运行时类型名为 `Aprillz.MewUI.MewDock.Extended.DockCaption` 的元素，检查其内容 `DockPanel` 直接子按钮：`ToolTip` 为 `TextBlock` 且其 `Text` 等于 `MewUIDockString.ToolTipAutoHide.Value`（当前字符串表值）时置 `IsVisible = false`。判定逻辑提取为纯函数（传入 tooltip 文本与当前自动隐藏文案），不按 GlyphKind 数值或按钮序号硬编码。
- **菜单剪枝**：`Tune()` 对每个 `DockCaption` 用反射读取/包装私有 `_buildMenu` 委托（调用原委托后对菜单应用共用修剪）；已配置实例用 `HashSet<object>` 去重，提供内部计数测试缝。Options 冗余集合取 `{ MenuAutoHide.Value }`；底边组头冗余集合沿用 `{ MenuAutoHide.Value, MenuClose.Value }`。
- **一处纯函数**：通用 `PruneMenuTexts(texts, redundant)` 与 `PruneMenu(menu, redundant)` 为唯一实现；`PruneGroupMenu` 与 Options 剪枝共用；冗余集合从 `MewUIDockString` 当前值构造；保留既有 `PruneGroupMenuTexts` 兼容入口指向通用纯函数。菜单项有效显示文案取 `MenuItem.ToString()`（0.20+ `MenuItem(Command)` 的 `Text` 属性为空，命令默认展示文本在 `Command.Presentation.DisplayText`；`ToString()` 走 `GetParsedText()`，显式文本与命令项均能命中）。
- **共享逻辑边界**：按钮按 tooltip（`ToolTipAutoHide`）识别，菜单项按菜单文案（`MenuAutoHide`）识别，两者同源字符串表但入口不同；不建立跨语义的硬编码清单。
- **不改动**：`Localize()` 文案表（`MenuAutoHide` 仍服务其它菜单与 `ForTool` 原菜单文本）；`WorkbenchView` 的事件订阅与底部组头剪枝条件；文档 tab / `FlexBorderButton` / `ExtendedBorderButton` / `ExtendedBorderBar` 行为；`Panel` 内「插件日志」视图内容；`Directory.Build.props` 的 0.2.1；MewUI 两包版本与引用；`Mew.Host` 以外的版本号。
- **范围解释（★1）**：`DockCaption.ForTool` 同时服务侧栏、底面板与浮动工具窗口，故浮动工具窗口的 tool caption 一并生效；`ForBorder` 以其 tooltip 为「停靠」被排除。
- **版本与文档**：`src/Mew.Host/MewHost.cs` 的 `AppVersion` 单行改为 `v0.3.5`；ADR `000305-pane-caption-menu-trim.md`（Status Proposed）；新建 `docs/adr/README.md` 最小全量索引；本 spec 补实现结果与 Windows 真机清单；README 无对应说明不改。

## Testing Decisions

- **测试基线（实施前，本工作区）**：
  - `dotnet test tests/Mew.Host.Tests --no-build`（xUnit 并行）：Total 170 / Passed 165 / Failed 5，约 7s；失败均为 WSL 缺 `SHELL32.dll` 等 Windows 原生依赖（`HostCompositionTests` 2、`PluginDllLoaderTests` 1、`PluginHostCompositionTests` 2），与本版无关。
  - `dotnet test tests/Mew.Launcher.Tests --no-build`：Total 104 / Passed 102 / Failed 2，约 0.5–1.5s；失败均为 `LauncherModuleTests` 2 条（同上原生依赖）。
  - 两工程串行合计约 9–10s；全量只跑 1 次（见票 03）。
- **窄测入口**：先 `dotnet build Mew.slnx`，再 `dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`。
- **接缝（沿用最高/既有缝）**：`tests/Mew.Host.Tests/MewDockShellTests.cs`，真实无头 `DockingManager`（先例：v0.2.5 `Tune` 幂等测试、无窗口组装控件树）驱动 `DockCaption`，不模拟点击、不做像素断言。
- **纯函数测试**：自动隐藏按钮 tooltip 判定（匹配当前文案为真；停靠/关闭/Options/null 为假）；Options 与分组冗余集合取字符串表当前值；通用菜单修剪纯函数保留/摘除行为；保留 `PruneGroupMenu` 真实 `ContextMenu` 测试。
- **适配层集成测试**：
  - 建左工具窗格 + 底工具窗格 + 文档窗格，`Localize()` 后 `shell.Tune()`：所有 `FlexTabSetView` 下的 `DockCaption` 的自动隐藏按钮已隐藏，Options/关闭按钮仍可见；自动隐藏展开条（`ExtendedBorderBar` 下 `ForBorder` caption）的「停靠」按钮仍可见（不误伤）。
  - 读取已接线 `DockCaption` 的构建委托生成真实 `ContextMenu`：菜单文本包含浮动/关闭、不包含自动隐藏；底边组头菜单仍按老行为剪枝。
  - `Tune()` 连调两次：`ConfiguredCaptionMenuCount` 与 `HiddenAutoHideButtonCount` 不增、按钮仍隐藏、菜单构建结果不重复项；空停靠连调不抛且计数为 0。
- **断言纪律**：不写死内容/控件总数；用「遍历到的每个目标都满足」「计数在重复调用前后稳定」「NotEqual/NotContains 当前字符串表文案」等自洽口径。
- **真机边界（Windows）**：WSL 只能编译与无头测试，真实窗口的像素显隐、点击 Options 菜单、拖动/浮动等必须真机走查，见 Further Notes 清单。

## Out of Scope

- 不改 MewUI/MewDock 包版本、不 fork/改包、不新增 NuGet 包。
- 不动文档 tab（`FlexTabButton`）按钮/右键菜单、`FlexBorderButton`/`ExtendedBorderButton` 边缘条、自动隐藏展开条 `ForBorder` caption 的行为。
- 不删除自动隐藏能力与其它入口（非文档 tab 右键、侧栏组头右键、模型动作/公开 API）。
- 不顺手做其它界面调整（标题栏、状态栏、活动栏、主题按钮、插件日志视图内容等）。
- 不改 `Directory.Build.props` 的历史版本 0.2.1；不改 `.scratch/` 与 `docs/adr/` 中旧版本号/旧归档。
- 不 push、不碰 `main`、不自行合回 develop、不自行勾票。

## Further Notes

- 版本号常量 `AppVersion` 唯一来源：`src/Mew.Host/MewHost.cs`，本版提升为 `v0.3.5`（单行，先例 `c04d2e8`）。
- ADR 索引：仓库原先没有 `docs/adr/README.md`，本版新建最小全量索引并列入 000305-01；README 无对应 UI 说明故不改。
- 已知 WSL 基线失败只为对照，不是本版引入；验收比较的是失败清单不新增。
- 实现结果（2026-12-15，WSL 无头验证）：
  - 票 01 提交 `341db83`：`MewDockShell` 增 `HideAutoHideButtons` + 纯函数 `IsAutoHideButtonToolTip` + 测试缝 `HiddenAutoHideButtonCount`；只处理 `DockCaption` 子按钮，按当前 `ToolTipAutoHide` 文案隐藏。
  - 票 02 提交 `3c0a48a`：菜单剪枝收敛为通用 `PruneMenuTexts`/`PruneMenu`；Options 冗余 `{自动隐藏}`、底边组头 `{自动隐藏, 关闭}`；`Tune()` 幂等包装 `_buildMenu` + 测试缝 `ConfiguredCaptionMenuCount`；有效文案改用 `MenuItem.ToString()`（0.21 命令菜单项 `Text` 为空，否则真实菜单剪不到）。
  - 票 03 提交（本提交，`chore(release)`）：`AppVersion` → `v0.3.5`；ADR 000305 + `docs/adr/README.md` 索引落盘；spec/票据记录补齐；README 无对应说明未改；`Directory.Build.props` 0.2.1 未动。
  - 构建：`dotnet build Mew.slnx` → 0 Error，仅既有 NU1903 警告 ×2（与基线一致）。
  - 窄测：`dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShell` → Failed 0 / Passed 19 / Total 19（新增 10 条，覆盖纯函数、真实无头 `DockCaption` 按钮/菜单/`ForBorder` 不误伤/`Tune` 幂等）。
  - 全量（本分支跑 1 次）：`dotnet test tests/Mew.Host.Tests --no-build` → Total 180 / Passed 175 / Failed 5（约 6s，失败清单与基线 5 条完全相同，均为 WSL 缺 Windows 原生依赖）；`dotnet test tests/Mew.Launcher.Tests --no-build` → Total 104 / Passed 102 / Failed 2（约 0.5s，与基线相同）。
  - `AppVersion` 唯一来源 `src/Mew.Host/MewHost.cs` 为 `v0.3.5`；仓库无 `--version` 命令行参数（`Program.cs` 不解析参数，版本用于托盘悬停提示），真机可核对托盘提示。
  - 只真机可验的项：见下方清单；自动化测试不替代真机走查。

### Windows 真机走查清单（v0.3.5）

- [ ] AOT/JIT 构建产物启动主界面（按 `docs/run.md` 发布/运行）
- [ ] 侧栏右上角标题栏：只剩 Options（⋯）与关闭（×），原自动隐藏 pin 按钮不可见、不占位、可点击区域无残影
- [ ] 底部面板右上角标题栏：同上，剩余 Options 与关闭
- [ ] 点侧栏 Options：菜单只有「浮动」「关闭」，无「自动隐藏」；点「关闭」/「浮动」仍生效
- [ ] 点底部面板 Options：菜单只有「浮动」「关闭」，无「自动隐藏」；操作生效
- [ ] 文档标签栏：标签关闭 × 悬浮显示/隐藏、tab 右键菜单（含「在侧边栏定位」）行为不变
- [ ] 触发某工具自动隐藏（通过非文档 tab 右键/侧栏组头右键）：展开条标题栏的「停靠」pin 按钮仍在、可点回停靠；Options 菜单仍为「停靠 / 浮动 / 关闭」
- [ ] 底部组头右键菜单：无「自动隐藏」「关闭」（只留浮动/关闭全部等）
- [ ] 非文档 tab 右键菜单仍带「自动隐藏」，点击生效（能力入口未删）
- [ ] 浮动工具窗口标题栏（★1 范围确认）：自动隐藏按钮隐藏、Options 无自动隐藏；浮动/停靠/关闭流程正常，若 owner 不接受该范围在此记录
- [ ] 自动隐藏/重新停靠/面板显隐切换/布局重启恢复后，重复触发 `Tune()` 路径（新建窗格、切换布局）按钮仍隐藏、Options 仍无自动隐藏
- [ ] 托盘悬停提示/关于信息版本为 `v0.3.5`
