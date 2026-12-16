# 01: 两包升 0.23.0 + 破坏性 API/行为迁移（编译绿）

**What to build:** 四个工程（Host/Workbench/Launcher/PluginHost）的 `Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock` 同步精确升到 `0.23.0`；按 0.23.0 编译器实测迁移源码断点与弃用 API——`NativeChromeWindow.AlphaTextPanel` 的 `RenderSubtree` 改为 `OnRender`/`OnRenderOverlay` 包裹 `EnableAlphaTextHint`；`MouseEnter`/`MouseLeave` 的 `Action`→`Action<MouseEventArgs>`（`LauncherModule.cs` 4 处、`MewDockShell.cs` 2 处）改 `_ =>`；`TitleBarBuilder.cs:64` 弃用 `MenuItem.Menu(...)` 改 `.SubMenu(...)`；并把 0.23 `window.Closing` 新语义下 `PluginHostApp` 的系统注销/关机拦截改为放行（`Application.ShutdownRequested` 置标记）。`dotnet build Mew.slnx` 0 error 且除既有 2 条 NU1903 外无新增警告（零 CS0618/CS1593/CS0115）。

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] 四工程 `Aprillz.MewUI` / `Aprillz.MewUI.MewDock` 均精确 `0.23.0`；`dotnet restore Mew.slnx` 成功
- [ ] `NativeChromeWindow.AlphaTextPanel` 不再 override `RenderSubtree`；改为 `OnRender` 后置 `EnableAlphaTextHint=true`、`OnRenderOverlay` 置 false
- [ ] `LauncherModule.cs` 4 处 + `MewDockShell.cs` 2 处 `MouseEnter/MouseLeave` lambda 适配 `Action<MouseEventArgs>`
- [ ] `TitleBarBuilder.cs` `Item.Menu(subMenu)` → `.SubMenu(subMenu)`，无 CS0618
- [ ] `PluginHostApp`：系统注销/关机（`Application.ShutdownRequested` 触发）时 `window.Closing` 不取消、允许关闭；用户关窗仍 `e.Cancel=true; HideToTray()`
- [ ] `dotnet build Mew.slnx`：0 Error；仅既有 2 条 NU1903 警告，无代码警告
- [ ] 未修改 `Directory.Build.props`（0.2.1 保留）、未动 Ruova

## Comments

- 待实施后回填：原始编译报错摘要（首轮 CS0115 RenderSubtree；次轮 CS1593 MouseEnter 0 参数 ×2[MewDockShell]+×4[LauncherModule]、CS0618 MenuExtensions.Menu）、修复文件:行号、`dotnet build Mew.slnx` 数字。仅真机可验：系统关机/注销不阻塞（Windows）。
