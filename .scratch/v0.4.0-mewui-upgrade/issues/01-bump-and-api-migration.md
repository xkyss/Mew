# 01: 两包升 0.23.0 + 破坏性 API/行为迁移（编译绿）

**What to build:** 四个工程（Host/Workbench/Launcher/PluginHost）的 `Aprillz.MewUI` 与 `Aprillz.MewUI.MewDock` 同步精确升到 `0.23.0`；按 0.23.0 编译器实测迁移源码断点与弃用 API——`NativeChromeWindow.AlphaTextPanel` 的 `RenderSubtree` 改为 `OnRender`/`OnRenderOverlay` 包裹 `EnableAlphaTextHint`；`MouseEnter`/`MouseLeave` 的 `Action`→`Action<MouseEventArgs>`（`LauncherModule.cs` 4 处、`MewDockShell.cs` 2 处）改 `_ =>`；`TitleBarBuilder.cs:64` 弃用 `MenuItem.Menu(...)` 改 `.SubMenu(...)`；并把 0.23 `window.Closing` 新语义下 `PluginHostApp` 的系统注销/关机拦截改为放行（`Application.ShutdownRequested` 置标记）。`dotnet build Mew.slnx` 0 error 且除既有 2 条 NU1903 外无新增警告（零 CS0618/CS1593/CS0115）。

**Blocked by:** None (can start immediately)

**Status:** done

- [x] 四工程 `Aprillz.MewUI` / `Aprillz.MewUI.MewDock` 均精确 `0.23.0`；`dotnet restore Mew.slnx` 成功
- [x] `NativeChromeWindow.AlphaTextPanel` 不再 override `RenderSubtree`；改为 `OnRender` 后置 `EnableAlphaTextHint=true`、`OnRenderOverlay` 置 false
- [x] `LauncherModule.cs` 4 处 + `MewDockShell.cs` 2 处 `MouseEnter/MouseLeave` lambda 适配 `Action<MouseEventArgs>`
- [x] `TitleBarBuilder.cs` `Item.Menu(subMenu)` → `.SubMenu(subMenu)`，无 CS0618
- [x] `PluginHostApp`：系统注销/关机（`Application.ShutdownRequested` 触发）时 `window.Closing` 不取消、允许关闭；用户关窗仍 `e.Cancel=true; HideToTray()`
- [x] `dotnet build Mew.slnx`：0 Error；仅既有 2 条 NU1903 警告，无代码警告
- [x] 未修改 `Directory.Build.props`（0.2.1 保留）、未动 Ruova

## Comments

- 2026-12-16（WSL）：四工程 csproj 两包由 `0.22.1` → `0.23.0`（`src/Mew.Host/Mew.Host.csproj:25-26`、`src/Mew.Workbench/Mew.Workbench.csproj:15-16`、`src/Mew.Launcher/Mew.Launcher.csproj:26-27`、`src/Mew.PluginHost/Mew.PluginHost.csproj:24-25`），`dotnet restore Mew.slnx` 成功（网络拉取 0.23.0）。
- 以编译器为准的原始报错（按出现顺序）：
  1. `src/Mew.Workbench/NativeChromeWindow.cs(367,33): error CS0115: 'NativeChromeWindow.AlphaTextPanel.RenderSubtree(IGraphicsContext)': no suitable method found to override`。修：`NativeChromeWindow.cs:365-379` 改为 `OnRender` 末尾 `context.EnableAlphaTextHint = true`（先调 base）＋ `OnRenderOverlay` 开头置 false 后调 base（子元素在两者间绘制；0.23 `UIElement.Render` 为 sealed，不能覆盖）。
  2. `src/Mew.Workbench/MewDockShell.cs(525,9)/(533,9): error CS1593: Delegate 'Action<MouseEventArgs>' does not take 0 arguments`；`src/Mew.Launcher/LauncherModule.cs:677-680` 四处同类。修：lambda 改 `_ =>`（`LauncherModule.cs:677-680`、`MewDockShell.cs:525/533`）。
  3. `src/Mew.Workbench/TitleBarBuilder.cs(64,67): warning CS0618: 'MenuExtensions.Menu(MenuItem, Menu?)' is obsolete: 'Use SubMenu(menu)...'`。修：`.Menu(subMenu)` → `.SubMenu(subMenu)`（`TitleBarBuilder.cs:64`）。
- 行为迁移：0.23.0 起系统注销/关机走窗口 `Closing`，取消会拒绝关机；`src/Mew.PluginHost/PluginHostApp.cs:146-158` 加局部 `systemShutdown`，`window.Loaded` 订阅 `Application.Current.ShutdownRequested += _ => systemShutdown = true`（`:167`），`window.Closing` 在 `systemShutdown` 时直接放行，否则仍 `e.Cancel = true; window.HideToTray()`。用户关窗语义不变。
- 验证：`dotnet build Mew.slnx` → Build succeeded，**0 Error / 2 Warning（均为既有 NU1903 `Microsoft.DotNet.ILCompiler` 10.0.11：restore 一条 + build 一条）**，无 CS0115/CS1593/CS0618 等代码警告。
- 仅真机可验：Windows 注销/关机不阻塞扩展主机退出；用户点 ×/Alt+F4 仍隐藏到托盘；标题栏 alpha 文本观感（`EnableAlphaTextHint` 语义）与菜单条点击正常。本票未自行勾选验收项。
- 提交：`build(mewui): 票 01 两包升 0.23.0 并迁移破坏性 API/行为`（SHA 见 `git log --grep="票 01"`）。

> 协调者收口（2026-12-16，合并 `9190d88`）：可用命令验的验收项已勾（窄测 22/22、Host 5 失败/178 通过、Launcher 2 失败/102 通过 均与基线失败清单逐条一致、`dotnet build Mew.slnx` 0 error / 2 既有 NU1903、`AppVersion = v0.4.0`）。Windows AOT 发布与真机走查清单在 `spec.md` 与票 03/04（待 owner）。
