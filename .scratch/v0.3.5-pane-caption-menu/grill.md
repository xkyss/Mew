# v0.3.5 侧栏/面板标题栏菜单收敛——采访记录（grill.md）

> 模式：全完成（规划四阶段后直接实现）
> 版本：v0.3.5　ADR：`docs/adr/000305-pane-caption-menu-trim.md`
> 输入（owner 原话，逐字）:
>
> > 项目: Ruava
> > 版本:  0.1.9
> > 任务: 调整`SiderBar`和`Panel`的右上角菜单
> > 模式: 全完成
> > 需求:
> > 1. 隐藏或移除"自动隐藏"按钮图标
> > 2. 检查"Options"是否可以自定义菜单内容, 通知我让我确认具体内容

## 已由 owner 拍板的事实（不再问）

1. 项目是 Mew（`Ruava` 为笔误；SideBar/Panel 右上角是 MewDock 的 `DockCaption`），版本 **v0.3.5**，ADR 用 **000305**。
2. Options 菜单内容要改：owner 原话「**菜单里的「自动隐藏」也一起删掉**」。
3. 工具组标题栏、默认菜单、Mew 已在用的两个事件等背景由 owner 提供；本文件下方「当场核实的现有事实」对其中一处做了纠正。

## 当场核实的现有事实（一条命令/代码位置可证）

- MewDock 版本 = `0.22.1`（`src/Mew.Workbench/Mew.Workbench.csproj` 两包均精确锁 `0.22.1`；`dotnet build Mew.slnx` 通过）。
- `DockCaption` 是 `Aprillz.MewUI.MewDock.Extended` 的 internal `ContentControl`（`ilspycmd -p ~/.nuget/packages/aprillz.mewui.mewdock/0.22.1/lib/net10.0/Aprillz.MewUI.MewDock.dll` 还原到 /tmp 后核对）：
  - 只有一个私有构造；内容为 `DockPanel`，直接子元素依次为 **关闭按钮（GlyphKind.Cross，tooltip `ToolTipClose`="关闭"）、pin 按钮、Options 按钮（私有字段 `_menuButton`，GlyphKind.ChevronDown，tooltip `ToolTipOptions`="Options"）、标题 `TextBlock`**（`DockCaption.cs` 构造与 `ForTool`/`ForBorder` 工厂）。
  - `ForTool`（`DockCaption.cs:114` 起）：pin 按钮 GlyphKind (int)5、tooltip `MewUIDockString.ToolTipAutoHide`（Localize 后"自动隐藏"）、点击 `UnpinTool`；菜单构建委托 `_buildMenu` 加入 **浮动 / 自动隐藏 / 关闭**。
  - `ForBorder`（`DockCaption.cs:143` 起）：pin 按钮 GlyphKind (int)4、tooltip `MewUIDockString.ToolTipDock`（"停靠"）、点击 `PinTool`；菜单构建委托加入 **停靠 / 浮动 / 关闭**（本来就没有自动隐藏项）。
  - `ForTool` 用于 `FlexTabSetView` 的非文档组（侧栏、底部面板、以及**浮动工具窗口**；`ExtendedDock.cs:18` 注入 `context.ToolHeader`）；`ForBorder` 用于 `ExtendedBorderBar`（自动隐藏展开条；`ExtendedBorderBar.cs:35`）。
- **纠正 owner「Options 菜单由 `TabMenuOpening`/`GroupMenuOpening` 填充」的前提**：MewDock 0.22.1 中 `DockCaption.ShowMenu()` 自己 `new ContextMenu()`，只调用构造时传入的私有 `_buildMenu(menu, commands)`，**不经过** `DockingManager` 的两个事件。`TabMenuOpening`/`GroupMenuOpening` 只服务 `FlexTabButton`（tab 右键）与 `FlexTabSetView`（组头右键）的菜单；`DockingManager.cs:447-455` 只在这两处调用 `ConfigureTabMenuForNode`/`ConfigureGroupMenuForNode`。因此 Options 菜单要剪项，只能从 adapter 侧接 `DockCaption`（见 Q3）。
- 其它按钮均不是 `DockCaption`：文档/工具栏 tab 按钮是 `FlexTabButton`（`FlexTabButton.cs`，内部 `_closeButton` 为 Cross）；自动隐藏边缘条按钮是 `FlexBorderButton`/`ExtendedBorderButton`（`FlexBorderButton.cs`/`ExtendedBorderButton.cs`）；组头右键菜单来自 `FlexTabSetView.BuildGroupMenu`（非文档组为 **浮动 / 自动隐藏 / 分隔线 / 关闭全部**）。
- Mew 现状（`src/Mew.Workbench/MewDockShell.cs`）：
  - `Tune()`（`:32-45`）每次布局变更全量重跑，已有 `HideMaximizeButtons()`（`:287` 起，反射遍历视觉树置 `IsVisible=false`）作为隐藏控件先例。
  - `Localize()`（`:49-70`）统一写 `MewUIDockString` 字符串表；`MenuAutoHide`、`ToolTipAutoHide`、`ToolTipDock`、`ToolTipOptions` 都在表里。
  - `PruneGroupMenu()`（`:73-84`）+ `RedundantGroupMenuTexts()`（`:87-92`，当前值取 `MenuAutoHide`/`MenuClose`）+ 纯函数 `PruneGroupMenuTexts()`（`:95-96`）。
- `src/Mew.Workbench/WorkbenchView.cs:79-95`：`TabMenuOpening` 追加「在侧边栏定位」；`GroupMenuOpening` 仅对 `DockEdge.Bottom` 调 `PruneGroupMenu(args.Menu)`。
- 探针（临时测试驱动真实无头 `DockingManager`：左工具窗格 + 底部工具窗格 + 文档窗格；已删除探针文件）实测：`FlexTabSetView` 下每个 `DockCaption` 子按钮 tooltip 文本为 关闭/自动隐藏/Options；`ExtendedBorderBar` 下为 关闭/停靠/Options；tooltip 文本在无窗口构建后即可读取（`BindText` 已生效）。
- 测试基线（本工作区 `dotnet build` 后）：
  - `dotnet test tests/Mew.Host.Tests --no-build`：Total 170，Passed 165，Failed 5，约 7s（xUnit 并行）。已知失败（WSL 无 `SHELL32.dll` 等 Windows 原生依赖，与本次改动无关）：
    - `HostCompositionTests.Configure_真实Launcher加假模块_Build成功_五区含各模块贡献`
    - `HostCompositionTests.组装_跨模块停靠ID冲突_Build拒绝`
    - `PluginDllLoaderTests.Load_真实Launcher_作为T2加载成功`
    - `PluginHostCompositionTests.PluginHost_未Build前_可重复注册模块`
    - `PluginHostCompositionTests.PluginHost_真实Launcher_Build成功_五区含贡献`
  - `dotnet test tests/Mew.Launcher.Tests --no-build`：Total 104，Passed 102，Failed 2，约 0.5–1.5s。已知失败：
    - `LauncherModuleTests.Configure_贡献五区与设置节_注册搜索源_Build通过`
    - `LauncherModuleTests.Configure_非SettingsService实现_仅按契约读写不崩溃`
  - 两工程串行跑合计约 9–10s；窄测入口 `dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`（先用 `dotnet build Mew.slnx`）。
- `docs/adr/README.md` 当前不存在（`find docs/adr -maxdepth 1` 无 README）；`docs/agents/domain.md` 要求缺失时静默继续，但本单交付清单明确要求「ADR 000305 + 索引」，故新建一个最小索引文件列出全部 ADR（含 000305），不伪造「待补的 ADR」旧节。
- 运行时版本唯一来源 `src/Mew.Host/MewHost.cs:19` 现为 `v0.3.4`；`Directory.Build.props` 的 `<Version>0.2.1</Version>` 是历史漂移，按 owner 约束不动。
- README 无侧栏/面板菜单的对应说明（只有概览、快速开始、文档链接），无需补 UI 说明；真机走查清单落在本版 spec。

## 自问自答（每问：选它 / 走另一条路会怎样）

### Q1 按钮隐藏的判定方式：tooltip 文本 vs 字形 kind vs 结构位置？

**选它：只在 `DockCaption` 类型内，匹配按钮 `ToolTip` 的 `TextBlock.Text` == `MewUIDockString.ToolTipAutoHide.Value`（当前字符串表值），命中即 `IsVisible = false`。**
理由：`ForTool` 的自动隐藏按钮 tooltip 是「自动隐藏」，`ForBorder` 的钉回按钮是「停靠」，Options/关闭分别是「Options」「关闭」；语义、唯一、跟随 `Localize()` 单一来源。探针已证实无窗口时 tooltip 文本已可读；按钮仍留在 `DockCaption` 私有字段/子元素结构中，不依赖 glyph 数值。
**走另一条路（按 GlyphKind 或结构位置硬编码第 N 个按钮）会怎样**：GlyphKind 是 `Aprillz.MewUI` 枚举，当前 MewDock 用字面量 `(GlyphKind)5`/`4`，升级换字形即静默失配；按第 N 个子元素会随上游增删按钮错位；tooltip 文本失败还可由测试立刻发现。

### Q2 改动边界：会不会影响浮动窗口里的 tool caption、自动隐藏展开条、文档 tab？

**选它：规则限定在 `DockCaption` 实例；`ForTool`（侧栏、底面板，以及同控件的浮动工具窗口）隐藏自动隐藏按钮并剪 Options；`ForBorder`（自动隐藏展开条）tooltip 是「停靠」不命中，保持不动；文档 tab 是 `FlexTabButton`、边缘条是 `FlexBorderButton`/`ExtendedBorderButton`，都不在 `DockCaption` 判定内，零误伤。**
**走另一条路（按父类型区分主窗口停靠组 vs 浮动窗口，只动主窗口）会怎样**：需在 `Tune()` 里识别视觉根窗口/弹窗归属，增加对 MewDock 浮动窗口结构的耦合；而浮动工具窗口的标题栏就是同一个工具组 `DockCaption`，一并收敛观感一致。若 owner 后续只想保留浮动窗口按钮，改判定条件即可回退。

### Q3 Options 菜单剪枝放哪、怎么接？（事件不存在）

**选它：放 `MewDockShell` adapter，`Tune()` 遍历 `DockCaption`，对每个实例用反射把私有 `_buildMenu` 委托包一层（原委托照调，再对菜单调用共用纯函数剪枝）；用 `HashSet<object>` 去重，保证幂等（探针已验证 .NET 10 允许 `FieldInfo.SetValue` 写实例 readonly 委托字段）。**
理由：符合 ADR-000205「触碰 MewDock internal/私有成员全部收进 adapter」；Options 菜单每次点击重建，包委托是唯一无需改包的入口。
**走另一条路（等上游公开开关/改 MewUI 包）会怎样**：违反锁版与本次不改包的硬约束，且阻塞交付；**走另一条路（把 `MenuAutoHide.Value` 设为空串）**：仍留下空白菜单项与可点击动作，不满足「删掉」。

### Q4 菜单冗余集合怎么收敛？和底边分组菜单 `PruneGroupMenu` 会不会重复/冲突？

**选它：一个通用纯函数 `PruneMenuTexts(texts, redundant)` 与一个通用菜单应用 `PruneMenu(menu, redundant)`；两处调用各自给集合——Options 用 `{ MenuAutoHide.Value }`（保留浮动/关闭），底边分组菜单沿用 `{ MenuAutoHide.Value, MenuClose.Value }`（保留浮动/关闭全部）。集合都取 `MewUIDockString` 当前值。WorkbenchView 的 `GroupMenuOpening` 底部剪枝保持原行为，不重复订阅。**
**走另一条路（把底边集合 `{自动隐藏, 关闭}` 原样用于 Options）会怎样**：会把 Options 里的「关闭」也删掉，违反「别把关闭删了」；**走另一条路（两套平行实现）**：文案/逻辑两处同步易漂移。最终清单：Options = 浮动、关闭；底边组头右键 = 浮动、关闭全部（分隔线保留）。

### Q5 隐藏按钮/删菜单项后，「自动隐藏」功能还能否用别的方式触发？

**选它：能。模型动作 `UnpinTool` 保留；`DockPane.Unpin()`/`DockGroup.Unpin()` 公开 API 可用；非文档 tab 右键菜单仍含「自动隐藏」（`FlexTabButton.BuildDefaultMenu`），侧栏组头右键菜单仍含「自动隐藏」（底边组头菜单按现状已剪）；拖拽标题栏到边缘也仍按模型语义走。本单只移除两个请求的视觉入口（标题栏按钮 + Options 项），不删除能力入口。**
**走另一条路（把 tab/组右键的自动隐藏也全局删掉）会怎样**：超出 owner 需求且让功能失去所有可见入口；若之后要彻底下架自动隐藏能力，应另立版本改模型，不在本单范围。

### Q6 为什么不改 MewUI 包/版本？为什么不用 `WithHeaderFactory` 整条换或样式覆盖？

**选它：沿用 ADR-000101-01 锁版 `0.22.1` 与 ADR-000205 的单 adapter 边界，不新增包；只在 `MewDockShell` 里反射适配。**
**走另一条路 A（`WithHeaderFactory` 整条换）会怎样**：`HeaderFactory` 只替换 tab 按钮内的标题 header（`ResolveHeader` 被 `FlexTabButton`/`FlexBorderButton` 调），并不替换 `DockCaption` 的按钮与 Options 菜单；整条自造还丢掉 MewDock 的标题刷新/拖拽/关闭语义。**走另一条路 B（StyleSheet 样式覆盖）会怎样**：类型规则按控件类型匹配，`DockCaption` 三个按钮同为 `Button`，没有名字/父级选择器可只藏自动隐藏按钮，也覆盖不到动态生成的 Options 菜单项。**走另一条路 C（调包/升级）**：违背「不改 MewUI 包与版本」。

### Q7 版本号、ADR 索引缺失怎么处理？

**选它：`AppVersion` 单行 `v0.3.4` → `v0.3.5`；不动 `Directory.Build.props` 0.2.1；ADR 用 `000305-pane-caption-menu-trim.md`（Status Proposed）；新建 `docs/adr/README.md` 最小全量索引（含 000305），不编造「待补 ADR」三行。**
**走另一条路（不建索引/只放 000305）会怎样**：交付清单要求的索引落空；只列一条会让读者以为仓库只有一份 ADR。**走另一条路（改 `Directory.Build.props`）**：触发历史漂移范围外的改动。

### Q8 验收接缝与测试纪律？

**选它：复用既有测试工程 `tests/Mew.Host.Tests/MewDockShellTests.cs` 与真实无头 `DockingManager` 先例；新增窄测覆盖纯函数（tooltip 判定、菜单文本修剪与两个冗余集合）+ 真实 `DockCaption` 集成（隐藏按钮/保留 Options 与关闭/ForBorder 不误伤/Options 菜单构建后只剩浮动与关闭/`Tune` 连调幂等计数不增）。不写死内容数量；不做固定 sleep；窄测命令 `dotnet test tests/Mew.Host.Tests --filter FullyQualifiedName~MewDockShellTests`。视觉与真实点击效果只能在 Windows 真机验，写入 spec 真机清单。**
**走另一条路（只写纯函数测试不碰真实控件）会怎样**：反射字段名/视觉树路径断裂不会红；**走另一条路（截图/像素断言）**：WSL 无窗口能力，且违背仓库无像素断言先例。

## 默认假设（owner 可复核）

1. 浮动工具窗口的 `DockCaption` 与侧栏/底部面板共用 `ForTool` 规则，一并隐藏按钮与剪 Options（★ 见下）。
2. Options 菜单无公开事件，采用 `MewDockShell` 内反射包装私有 `_buildMenu` 委托实现（★ 见下）。
3. `docs/adr/README.md` 缺失 → 新建最小全量索引；README 无对应说明 → 不改 README，真机清单写进 spec。
4. 本单拆 3 张票（任务文字「票 06 收口」按上下文取「收口票」之意，建议的 3 张切片）：01 按钮隐藏、02 菜单剪枝、03 版本/文档/真机清单收口。
5. 不自己勾票、不 push、不合回 develop；票 `## Comments` 写清验证命令/数字与仅真机项，勾票留给 owner 收口。

## ★ 需要 owner 复核的项（不阻塞，已按推荐实现）

### ★1 浮动工具窗口的 tool caption 是否一起隐藏/剪菜单

- 两条路：A. 所有 `DockCaption.ForTool`（含浮动工具窗口）统一隐藏自动隐藏按钮、剪 Options 自动隐藏；B. 只改主窗口停靠的侧栏/底面板，浮动窗口保留按钮。
- 我的推荐：**A**（同一控件、同一语义，观感一致；不额外耦合浮动窗口视觉根）。
- 推翻后的后果：把隐藏判定从「DockCaption + tooltip」收窄为「视觉根为主窗口的 DockCaption」即可，测试补一条浮动窗口例外；改动局限 `MewDockShell`。

### ★2 Options 菜单用反射包装私有 `_buildMenu` 委托

- 两条路：A. 继续遵守不改 MewUI 包，adapter 反射包委托（`Tune()` 幂等）；B. 等待/推动 MewUI 上游给 `DockCaption` 公开菜单自定义开关（或 fork/改包）。
- 我的推荐：**A**（不阻塞、符合 ADR-000205 单 adapter 边界与锁版约束）。
- 推翻后的后果：长期应换成上游公开 API；升级 MewUI 时本反射点进入既有升级核对清单（若 `_buildMenu` 改名/签名变化，测试会红）。

## 度量占位（实施后回填）

- 解冲突轮次：0（未合 develop）
- 端到端耗时 / 规划→开工间隔：见最终报告
