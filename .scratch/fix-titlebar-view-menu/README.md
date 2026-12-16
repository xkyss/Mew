# 标题栏 View 菜单「隐藏底部面板后再开 View，子项全部点不动」诊断与修复报告

分支：`xkyii/fix-titlebar-view-menu`，提交：`5996be5`（基于 develop `36341f2`）。

## 1. 根因

**定性：MewUI 0.23.0 的 `MenuBar` 上游回归（不是 Mew 业务代码问题，也不是 `ViewToggleItem.UpdateText` / `MewDockShell.Tune` 造成）；MewDock 隐藏底部面板后的焦点转移只是触发器。**

### 机制（文件:行号 + 原文）

1. **触发焦点转移**：`WorkbenchView.ApplyChromeVisibility`（`src/Mew.Workbench/WorkbenchView.cs:118-142`）对底部面板调用 `ApplyToolPane(..., DockEdge.Bottom, ..., _workbench.IsPanelVisible)` → `pane?.Close()`（`:204-223`）。初始构建时 `ApplyChromeVisibility` 先激活侧栏再激活底部面板，底部面板所在 tabset 是当前聚焦 tabset；关闭底部面板会令 MewDock 的 `DockingManager.OnModelChanged` 切换 active pane 并 `FocusContent`（`extensions/MewUI.MewDock/DockingManager.cs:216-227`、`:398-404`），把键盘焦点交给新 active pane 里第一个可聚焦控件（真实应用里是侧栏/设置页的可聚焦控件）。
2. **焦点离开菜单弹出层**：此时菜单正打开，`WorkbenchView` 的 `PresentationChanged` 在 `ContextMenu.OnMouseUp -> InvokeItem` 同步调用栈内执行；焦点从 `ContextMenu` 变为侧栏控件会走 `Window.OnFocusChanged` → `PopupManager.RequestClosePopups(PopupCloseRequest.FocusChanged(...))`，提前关闭该弹出层。
3. **MewUI 0.23 MenuBar 回归**（对照 0.22.1 反编译）：
   - 0.22.1 `MenuBar.OnMouseDown` 原文：`_preMenuTarget = window.CommandRouter.CaptureTarget();`（取当前焦点，即 MenuBar 自身，能解析到 `menuBar.Commands`）。
   - 0.23.0 `src/MewUI/Controls/MenuBar.cs:606-614` 新增 `OnGotFocus` → `EnterMenuMode(window.FocusManager.PreviousFocusedElement)`；`MenuBar.cs:554-562` 把它存为 `_focusReturn`。
   - 0.23.0 `MenuBar.cs:451-490` `OnMouseDown` 改为 `_preMenuTarget = CaptureMenuTarget(window);`；`MenuBar.cs:569-572` 原文：
     ```csharp
     private CommandTarget CaptureMenuTarget(Window window)
         => _focusReturn != null && ReferenceEquals(_focusReturn.FindVisualRoot(), window)
             ? CommandTarget.From(_focusReturn)
             : window.CommandRouter.CaptureTarget();
     ```
   - 再次点击 View 时，`WindowInputRouter` 先把焦点放到 `MenuBar`，触发 `OnGotFocus`：`PreviousFocusedElement` = 侧栏按钮 → `_focusReturn` = 按钮；`CaptureMenuTarget` 因此把**按钮**（上一个焦点元素，而非当前 MenuBar）作为 `ContextMenu.SetCommandTarget(...)` 的命令目标。
4. **命令全部失效**：`TitleBarBuilder.BuildTitleBar` 原先把菜单命令注册在 `menuBar.Commands`（`src/Mew.Workbench/TitleBarBuilder.cs:35`）。`ContextMenu.OnRootPopupOpening` 用错误目标 `Button` 调 `UpdateCommandPresentation` → `CommandRouter.TryResolve` 从 `Button` 的 context chain 找 scope（找不到 MenuBar 的 scope；窗口 scope 为空）→ 四个命令 `CanExecute=false` → `MenuItem._commandCanExecute=false` → `IsEffectivelyEnabled=false`。`ContextMenu.OnMouseUp` 第一道判断 `if (!IsEffectivelyEnabled || e.Handled || e.Button != MouseButton.Left) return;` 直接返回：菜单保持展开但点不动；如果 `MenuItem` 被画成 disabled 色，在深色主题下也不明显。

### 为什么是「偶尔 / 特定隐藏底部面板」

- 任何让 owner 窗口的键盘焦点停在某个内容控件上的操作，再点 View 都会触发（不是每次必现）。
- 该流程里：初始启动后底部面板是最后一个被 `ApplyChromeVisibility` 激活的 tabset，隐藏它必然换 active pane → MewDock 把焦点交给新 pane 的可聚焦控件，所以「隐藏底部面板 → 再开 View」稳定暴露；只隐藏活动栏/状态栏只改 `IsVisible`，不触发焦点转移；隐藏侧边栏不改变当前激活 tabset 时通常也不触发。
- `TitleBarBuilder.ViewToggleItem` 在 `PresentationChanged` 改 `item.Text`（`TitleBarBuilder.cs:74-85`）、`MewDockShell.Tune()`、`docking.Changed` 都**不是**根因：无头复现里文字更新正常、第一份菜单命令可执行，失效只与 `ContextMenu._capturedCommandTarget` 变成 `Button` 相关。

## 2. 证据

### 2.1 无头复现（/tmp/probe，真实 Workbench + WorkbenchView/MewDock + TitleBarBuilder.BuildViewMenu + Window 输入；不改仓库包）

场景：活动栏+侧栏（内含一个 `Button`，模拟真实侧栏可聚焦控件）+ 底部面板（无焦点子项）+ 编辑器文档；`menuBar.Commands` 注册（修复前）。

关键输出：
```
click View at Point(21, 15)
  ContextMenu bounds=Rect(5, 28, 98, 114) ... capturedTargetOrigin=MenuBar
    [0] text='隐藏侧边栏' enabled=True commandCanExecute=True
    [1] text='隐藏底部面板' enabled=True commandCanExecute=True
    [2] text='隐藏活动栏' enabled=True commandCanExecute=True
    [3] text='隐藏状态栏' enabled=True commandCanExecute=True
after View1 focus=ContextMenu activeDoc=
click item1 at Point(54, 72)
after item1 click: panelVisible=False focus=Button
click View again at Point(21, 15)
  ContextMenu ... capturedTargetOrigin=Button
    [0] text='隐藏侧边栏' enabled=False commandCanExecute=False
    [1] text='显示底部面板' enabled=False commandCanExecute=False
    [2] text='隐藏活动栏' enabled=False commandCanExecute=False
    [3] text='隐藏状态栏' enabled=False commandCanExecute=False
click item0 at Point(54, 46) sidebarWas=True
after item0 click: sidebarVisible=True   # 没反应，菜单仍开着（popupCount=1）
```
（修复前：第二次 `_capturedCommandTarget` 的 `_origin` 类型确实是 `Button`，4 项全部 disabled，点击无效。）

验证 `/tmp/probe` 中把命令 scope 改为 `window.Commands`（对应本修复）：第二次打开 `enabled=True`，点击 item0 后 `sidebarVisible=False`，故障消失。

### 2.2 反编译/源码对照（0.22.1 vs 0.23.0）

- `MenuBar.cs` 0.23.0：`OnMouseDown:467` / `OpenMenu:505-511` / `EnterMenuMode:554-562` / `CaptureMenuTarget:569-572` / `OnGotFocus:606-614`（上述原文）；0.22.1 对应处只有 `window.CommandRouter.CaptureTarget()`，无 `_focusReturn` 逻辑。
- `MewDock` 0.23.0 `DockingManager.OnModelChanged:216-227` 的 `FocusContent` 在 0.22.1 已存在（不是 0.23 新增），因此回归点在 `MenuBar`。
- `ContextMenu` 0.23 `OnRootPopupOpening` 捕获 preset target、`OnMouseUp:1406-1432` 先判 `!IsEffectivelyEnabled` 即返回，解释了「菜单开着但点不动」。

### 2.3 仓库新增窄测

新增 `tests/Mew.Host.Tests/TitleBarBuilderTests.cs`：`TitleBar_命令挂窗口作用域_错误焦点目标下View菜单项仍可执行`，断言标题栏作用域是 `window.Commands`，并模拟 `CommandTarget.From(button)`（复刻 `_focusReturn` 错误目标）下 `CommandRouter.CanExecute`/`ExecuteAsync` 仍解析并切换底部面板。

## 3. 修法

**上游回归 + 最小 workaround（未改 MewUI 包版本）**，建议报给 `aprillz/MewUI`（0.23.0 `MenuBar.CaptureMenuTarget` 不应把 `_focusReturn` 作为 `ContextMenu` 命令目标，或应在解析命令时回退到 MenuBar/window scope）。

改动（`git show 5996be5`）：
- `src/Mew.Workbench/TitleBarBuilder.cs:35-38`：`var scope = menuBar.Commands;` → `var scope = TitleBarCommandScope(window);`，注释写明 0.23 回归与窗口作用域回退原理。
- `src/Mew.Workbench/TitleBarBuilder.cs:66-67`：内部测试缝 `TitleBarCommandScope(Window window) => window.Commands;`。
- `tests/Mew.Host.Tests/TitleBarBuilderTests.cs`：新增 1 项窄测。

为什么有效：`CommandRouter.TryResolve`（0.23 CommandRouter）解析顺序为「目标 context chain → FallbackTarget → window scope → application scope」。命令注册到 `window.Commands` 后，即使 ContextMenu 被错误地传了 `Button` 目标，也能在 window scope 命中，`CanExecute=true`、点击正常执行。未改 MewUI 包、未动 `MewDockShell`/MewDock 结构、未顺手重构其他菜单（`LauncherModule` 的 `categoryMenu.Commands`/`menu.Commands` 仍可能在同类焦点转移下命中同一上游 bug，可作为后续观察项，不在本单范围）。
更小修法：单行 `var scope = window.Commands;` 即可；本次多出的 `TitleBarCommandScope` 仅为可测试接缝。

## 4. 测试数字

- 构建：`dotnet build Mew.slnx` → Build succeeded，**0 Error / 2 Warning（均为既有 NU1903）**。
- 窄测：`dotnet test tests/Mew.Host.Tests --no-build --filter "FullyQualifiedName~TitleBarBuilderTests|FullyQualifiedName~MewDockShell"` → **Failed 0 / Passed 23 / Total 23 / 169 ms**（既有 MewDockShell 22 + 新增 1）。
- 关联测试：`tests/Mew.Launcher.Tests --filter WorkbenchConfiguration` → **Failed 0 / Passed 12 / Total 12**。
- 全量对照基线（WSL 既有基线：Host 5 失败 / 178 通过 / 183 总；Launcher 2 失败 / 102 通过 / 104 总）：
  - `Mew.Host.Tests`：**Failed 5 / Passed 179 / Total 184 / 5 s**（失败清单与基线逐条一致：HostCompositionTests×2、PluginDllLoaderTests×1、PluginHostCompositionTests×2，均缺 `SHELL32.dll`；通过数 179 = 基线 178 + 新增 1）。
  - `Mew.Launcher.Tests`：**Failed 2 / Passed 102 / Total 104 / 409 ms**（失败清单与基线一致：LauncherModuleTests×2，缺 `SHELL32.dll`）。
  - **无新增基线失败**。

真机待验清单（owner Windows）：
1. 打开 Mew 主界面五区（确保侧栏/设置页有可聚焦控件，底部面板有内容），点 View → 隐藏底部面板；再点 View，确认四个子项均可点击且点击后菜单关闭、区显隐切换/文案反转（显示底部面板）。
2. 先点侧栏任意可聚焦控件（如列表/输入框）再点 View，确认第一次打开菜单子项也可点击（本回归核心：焦点在内容上时 `_focusReturn` 非空）。
3. View 菜单依次切换侧边栏/底部面板/活动栏/状态栏，确认都能切换；点菜单后焦点是否落到对应内容控件（MewDock 原有行为），不应再出现菜单滞留/点不动。
4. 标题栏 File/View/Help 其他子项（设置/退出/关于）在焦点位于内容时同样可点击。

## 5. 账本一行

不动版本号：仍为 **Mew v0.4.0 / ADR 000400-01**；下一个真版本 **v0.4.1**。
