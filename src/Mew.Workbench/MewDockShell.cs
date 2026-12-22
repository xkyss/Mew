using System.Reflection;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.MewDock;

namespace Mew.Workbench;

/// <summary>
/// MewDock 适配层（ADR-000205）：对 MewDock internal/私有成员与字符串表的全部触碰集中于此，
/// 使 MewUI 升级评审的排查面收缩为一个文件。边界判定线：触碰 MewDock 内部的进本类；
/// 协调 Workbench 模型（布局恢复/区域显隐/内容实例缓存）的留 WorkbenchView。
/// </summary>
public sealed class MewDockShell
{
    private readonly DockingManager _docking;
    // 已接线「悬浮显示关闭按钮」的 tab 实例:布局变更重扫时去重,避免重复订阅鼠标事件。
    private readonly HashSet<object> _configuredTabClose = [];
    // 已隐藏标题栏 pin 按钮（自动隐藏 / 停靠）的实例(测试缝：断言 Tune 幂等、不重复计入)。
    private readonly HashSet<object> _hiddenCaptionPinButtons = [];
    // 已包装 Options 菜单构建委托的 DockCaption 实例:布局变更重扫时去重,避免重复包装。
    private readonly HashSet<object> _configuredCaptionMenus = [];
    // 停靠区边框覆盖样式按 StyleSheet.Define 追加注册(GetByType 从后往前匹配),只允许注册一次。
    private bool _zoneStylesApplied;

    /// <summary>已接线关闭悬浮的 tab 数（测试缝：断言 Tune 幂等不重复接线）。</summary>
    internal int ConfiguredTabCloseCount => _configuredTabClose.Count;

    /// <summary>已隐藏标题栏 pin 按钮数（测试缝：断言 Tune 幂等、扩大范围不重复计入）。</summary>
    internal int HiddenCaptionPinButtonCount => _hiddenCaptionPinButtons.Count;

    /// <summary>已接线标题栏 Options 菜单剪枝的 DockCaption 数（测试缝：断言 Tune 幂等不重复包装）。</summary>
    internal int ConfiguredCaptionMenuCount => _configuredCaptionMenus.Count;

    /// <summary>边框覆盖样式是否已成功注册（测试缝：子树未就绪时应为 false 并在后续 Tune 重试）。</summary>
    internal bool ZoneStylesApplied => _zoneStylesApplied;

    public MewDockShell(DockingManager docking) => _docking = docking;

    /// <summary>
    /// 重申 MewDock 行为调参。幂等契约（ADR-000205）：可安全反复调用——每次 docking.Changed
    /// 或构建完成后调用,重复调用不重复接线、不重复注册样式。覆盖：停靠区边框覆盖样式（仅首次）、
    /// TabSet 最大化禁用、细分隔条尺寸、底部面板 dock 排序归一化（Panel 左缘靠活动栏）、
    /// 最大化按钮视图层隐藏、标题栏 pin 按钮（自动隐藏/停靠）全隐藏、
    /// 侧边栏标题栏关闭按钮隐藏、标题栏 Options 菜单剪枝、
    /// tab 关闭按钮悬浮接线、分隔条光标。
    /// </summary>
    public void Tune()
    {
        // 子树未就绪(空布局/全关)时注册不了,守卫不置位,首个 Changed 重试——与票据承诺一致
        if (!_zoneStylesApplied && DisableDockZoneBorders())
        {
            _zoneStylesApplied = true;
        }
        DisableTabSetMaximize();
        ThinDockSplitters();
        NormalizeBottomDockOrder();
        HideMaximizeButtons();
        HideCaptionPinButtons();
        HideSideBarCaptionCloseButton();
        PruneToolCaptionMenus();
        ConfigureTabCloseHover();
        WireSplitterCursors();
    }

    /// <summary>MewDock 界面文案中文化 + 空标题真正留白（空标题 tab 不显示 [Unnamed Tab]）。须在首个 DockingManager 构造前调用。</summary>
    public static void Localize()
    {
        MewUIDockString.TitleUnnamedTab.Value = "";
        MewUIDockString.MenuFloat.Value = "浮动";
        MewUIDockString.MenuAutoHide.Value = "自动隐藏";
        MewUIDockString.MenuClose.Value = "关闭";
        MewUIDockString.MenuCloseOthers.Value = "关闭其他";
        MewUIDockString.MenuCloseAll.Value = "关闭全部";
        MewUIDockString.MenuNewVerticalTabGroup.Value = "新建垂直选项卡组";
        MewUIDockString.MenuNewHorizontalTabGroup.Value = "新建水平选项卡组";
        MewUIDockString.MenuMoveToNextTabGroup.Value = "移到下一个选项卡组";
        MewUIDockString.MenuMoveToPreviousTabGroup.Value = "移到上一个选项卡组";
        MewUIDockString.MenuMaximize.Value = "最大化";
        MewUIDockString.MenuRestore.Value = "还原";
        MewUIDockString.MemuDock.Value = "停靠";
        MewUIDockString.ToolTipClose.Value = "关闭";
        MewUIDockString.ToolTipAutoHide.Value = "自动隐藏";
        MewUIDockString.ToolTipDock.Value = "停靠";
        MewUIDockString.ToolTipMaximize.Value = "最大化";
        MewUIDockString.ToolTipRestore.Value = "还原";
        MewUIDockString.ToolTipHiddenTabs.Value = "隐藏的选项卡";
    }

    /// <summary>去掉底边组头菜单里与标题栏独立按钮同义的项（自动隐藏/关闭），保留浮动/关闭全部等入口。</summary>
    public static void PruneGroupMenu(ContextMenu menu) => PruneMenu(menu, RedundantGroupMenuTexts());

    /// <summary>标题栏 Options 菜单剪枝入口：去掉「自动隐藏」与「停靠」，保留浮动/关闭。</summary>
    public static void PruneToolOptionsMenu(ContextMenu menu) => PruneMenu(menu, RedundantToolOptionsMenuTexts());

    /// <summary>分组菜单冗余文案的当前集合：取字符串表现值而非硬编码（单一事实来源，本地化改动不再两处同步）。</summary>
    public static IReadOnlySet<string> RedundantGroupMenuTexts() => TextSet(
        MewUIDockString.MenuAutoHide.Value,
        MewUIDockString.MenuClose.Value);

    /// <summary>
    /// 标题栏 Options 菜单冗余文案的当前集合：「自动隐藏」（ForTool 菜单）与「停靠」（ForBorder 菜单）；
    /// 与 pin 按钮全藏同口径（两种 pin 都已隐藏，菜单里的对应项一并剪掉），保留浮动/关闭。
    /// </summary>
    public static IReadOnlySet<string> RedundantToolOptionsMenuTexts() => TextSet(
        MewUIDockString.MenuAutoHide.Value,
        MewUIDockString.MemuDock.Value);

    /// <summary>
    /// 剪掉菜单中文本命中冗余集合的 MenuItem（保留分隔线与其它项）；唯一菜单应用实现。
    /// 0.20+ 命令菜单项（MenuItem(Command)）的 Text 属性为空，实际显示文案在 Command 展示文本里；
    /// MenuItem.ToString() 走 GetParsedText()，兼容显式文本与命令默认展示文本，两处剪枝都靠它命中。
    /// </summary>
    public static void PruneMenu(ContextMenu menu, IReadOnlySet<string> redundant)
    {
        var kept = PruneMenuTexts(
            menu.Items.OfType<MenuItem>().Select(item => item.ToString()).ToList(),
            redundant);
        foreach (var entry in menu.Items.ToList())
        {
            if (entry is MenuItem item && !kept.Contains(item.ToString()))
            {
                menu.Items.Remove(entry);
            }
        }
    }

    /// <summary>修剪纯函数：给定菜单项文本与冗余集合，返回应保留的文本（唯一修剪实现/测试缝）。</summary>
    public static IReadOnlyList<string> PruneMenuTexts(IReadOnlyList<string> texts, IReadOnlySet<string> redundant)
        => texts.Where(text => !redundant.Contains(text)).ToList();

    /// <summary>既有分组菜单纯函数入口：转发到通用修剪纯函数。</summary>
    public static IReadOnlyList<string> PruneGroupMenuTexts(IReadOnlyList<string> texts, IReadOnlySet<string> redundant)
        => PruneMenuTexts(texts, redundant);

    private static IReadOnlySet<string> TextSet(params string[] texts) => new HashSet<string>(texts, StringComparer.Ordinal);

    /// <summary>
    /// 判断标题栏按钮 tooltip 是否为 pin（取消停靠/停靠）文案：两种 DockCaption 的 pin 同属一类，
    /// ForTool 的 tooltip 为 ToolTipAutoHide（自动隐藏），ForBorder 的为 ToolTipDock（停靠）。
    /// 取字符串表当前值，不硬编码中文（测试缝）。
    /// </summary>
    internal static bool IsCaptionPinButtonToolTip(string? toolTipText)
        => string.Equals(toolTipText, MewUIDockString.ToolTipAutoHide.Value, StringComparison.Ordinal)
            || string.Equals(toolTipText, MewUIDockString.ToolTipDock.Value, StringComparison.Ordinal);

    private static readonly MethodInfo DefineStyleRule = typeof(StyleSheet)
        .GetMethods()
        .FirstOrDefault(m => m.Name == nameof(StyleSheet.Define)
            && m.IsGenericMethodDefinition
            && m.GetParameters() is [{ ParameterType: var p }] && p == typeof(Style))
        ?? throw new MissingMethodException(nameof(StyleSheet), nameof(StyleSheet.Define));

    /// <summary>DockingManager 不公开模型引用,按私有字段 _model 反射获取(首次布局前为 null)。</summary>
    private object? TryGetModel() => typeof(DockingManager)
        .GetField("_model", BindingFlags.NonPublic | BindingFlags.Instance)
        ?.GetValue(_docking);

    private UIElement? TryGetRoot() => _docking.Children.FirstOrDefault() as UIElement;

    /// <summary>
    /// 0.23.0 起 MewDock 把默认样式注册进 DefaultStyles，FlexLayoutView 不再自带 StyleSheet（改为向上取最近祖先的
    /// 样式表，popout 复制该表）；这里在根视图上确保一个自有 StyleSheet 并按新类型注册覆盖 rule。
    /// 样式仍集中在本 adapter（按名解析类型），目标控件类型即使已 public 也不在调用方静态引用。
    /// 五个工作台区按设计不显示边框：DockGroupView/ExtendedBorderBar/DockTabButton/DockSplitter 四条覆盖 rule。
    /// 子树未就绪（尚无根视图）时返回 false，守卫不置位、下次 Tune 重试。
    /// </summary>
    private bool DisableDockZoneBorders()
    {
        if (TryGetRoot() is not FrameworkElement root)
        {
            return false;
        }

        var sheet = root.StyleSheet;
        var reuse = sheet is { IsFrozen: false };
        if (!reuse)
        {
            sheet = new StyleSheet();
        }

        var assembly = typeof(DockingManager).Assembly;
        OverrideStyle(assembly, sheet!, "Aprillz.MewUI.MewDock.Controls.DockGroupView", CreateBorderlessTabSetStyle);
        OverrideStyle(assembly, sheet!, "Aprillz.MewUI.MewDock.Extended.ExtendedBorderBar", CreateBorderlessBorderBarStyle);
        OverrideStyle(assembly, sheet!, "Aprillz.MewUI.MewDock.Controls.DockTabButton", CreateBorderlessTabButtonStyle);
        OverrideStyle(assembly, sheet!, "Aprillz.MewUI.MewDock.Controls.DockSplitter", CreateThinSplitterStyle);

        // Define 之后再赋值/重置 StyleSheet：setter 的 InvalidateDescendantStyles 才会带着新规则重解析已有子树；
        // 若先赋值再 Define，已解析成默认样式的控件不会自动重算（0.23 的 Define 不通知控件）。
        if (!reuse)
        {
            root.StyleSheet = sheet;
        }
        else
        {
            root.StyleSheet = null;
            root.StyleSheet = sheet;
        }
        return true;
    }

    /// <summary>
    /// 拖动分隔条(DockSplitter)做到最细:常驻 grip 线去掉(平时不可见),悬停/拖动时仅显示
    /// 细的 accent 高亮;与 SplitterSize=3 配合,避免细尺寸下 grip 线(长度按宽度-8 计算)溢出。
    /// 0.23 默认样式把 grip 画在 BorderBrush 并带 Hot/Pressed trigger，用 OverridesDefaultStyle 完整复刻旧覆盖。
    /// </summary>
    private static Style CreateThinSplitterStyle(Type type) => new(type)
    {
        OverridesDefaultStyle = true,
        Transitions = [Transition.Create(Control.BackgroundProperty, 200, t => t)],
        Setters =
        [
            Setter.Create(Control.BackgroundProperty, Color.Transparent),
            Setter.Create(Control.BorderBrushProperty, Color.Transparent),
        ],
        Triggers =
        [
            new StateTrigger
            {
                Match = VisualStateFlags.Hot,
                Setters = [Setter.Create(Control.BackgroundProperty, t => t.Palette.Accent.WithAlpha(26))],
            },
            new StateTrigger
            {
                Match = VisualStateFlags.Pressed,
                Setters = [Setter.Create(Control.BackgroundProperty, t => t.Palette.Accent.WithAlpha(48))],
            },
        ],
    };

    /// <summary>
    /// 编辑器区/侧边栏/底部面板的 tabset(DockGroupView):无边框。0.23 默认样式有 Active 状态 BorderBrush
    /// trigger（应用 setter 不再压掉默认 trigger），用 OverridesDefaultStyle 复刻旧覆盖：只画背景不画边框，
    /// 圆角清零避免 body 背景与相邻区之间出现缺角。
    /// </summary>
    private static Style CreateBorderlessTabSetStyle(Type type) => new(type)
    {
        OverridesDefaultStyle = true,
        Setters =
        [
            Setter.Create(Control.BackgroundProperty, t => t.Palette.ContainerBackground),
            Setter.Create(Control.BorderBrushProperty, Color.Transparent),
            Setter.Create(Control.CornerRadiusProperty, 0.0),
            Setter.Create(Control.BorderThicknessProperty, 0.0),
        ],
    };

    /// <summary>
    /// 自动隐藏边缘条(ExtendedBorderBar)的折叠面板:其边框在 OnRender 里硬编码取
    /// Theme.Metrics.ControlBorderThickness,无法用 BorderThickness 关闭——把 BorderBrush 设为
    /// 透明即可让 DrawBackgroundAndBorder 跳过边框绘制(背景仍按原样填充)。
    /// 0.23 样式层叠下默认 DockEdgeBar 样式的 Active trigger 仍会写 BorderBrush，故保留默认样式
    /// （背景 ContainerBackground 由默认提供）并用一条无条件应用 trigger 固定 BorderBrush 透明。
    /// </summary>
    private static Style CreateBorderlessBorderBarStyle(Type type) => new(type)
    {
        Setters = [Setter.Create(Control.BorderBrushProperty, Color.Transparent)],
        Triggers =
        [
            new StateTrigger
            {
                Match = VisualStateFlags.None,
                Setters = [Setter.Create(Control.BorderBrushProperty, Color.Transparent)],
            },
        ],
    };

    /// <summary>
    /// Tab 按钮(DockTabButton):不显示边框。未选中项背景与 tab 栏一致(ContainerBackground),
    /// 仅选中项用编辑器区背景(WindowBackground)区分,并与下方编辑内容连成一体。
    /// 0.23 把旧 FlexTabButton 构造器里的 MinHeight=20 移进了默认样式，这里用 OverridesDefaultStyle
    /// 复刻旧覆盖时补回；默认样式的 Hot/Pressed/Selected/Active 边框 trigger 一并被覆盖掉。
    /// </summary>
    private static Style CreateBorderlessTabButtonStyle(Type type) => new(type)
    {
        OverridesDefaultStyle = true,
        Transitions = [Transition.Create(Control.BackgroundProperty, 200, t => t)],
        Setters =
        [
            Setter.Create(Control.BackgroundProperty, t => t.Palette.ContainerBackground),
            Setter.Create(Control.BorderBrushProperty, Color.Transparent),
            Setter.Create(TextElement.ForegroundProperty, t => t.Palette.WindowText),
            Setter.Create(Control.PaddingProperty, new Thickness(8.0, 2.0, 8.0, 2.0)),
            Setter.Create(FrameworkElement.MinHeightProperty, 20.0),
            Setter.Create(Control.CornerRadiusProperty, t => t.Metrics.ControlCornerRadius),
            Setter.Create(Control.BorderThicknessProperty, 0.0),
        ],
        Triggers =
        [
            new StateTrigger
            {
                Match = VisualStateFlags.Hot,
                Setters = [Setter.Create(Control.BackgroundProperty, t => t.Palette.ButtonHoverBackground)],
            },
            new StateTrigger
            {
                Match = VisualStateFlags.Selected,
                Setters = [Setter.Create(Control.BackgroundProperty, t => t.Palette.WindowBackground)],
            },
        ],
    };

    private static void OverrideStyle(Assembly assembly, StyleSheet sheet, string typeName, Func<Type, Style> factory)
    {
        if (assembly.GetType(typeName) is not { } type)
        {
            return;
        }

        DefineStyleRule.MakeGenericMethod(type).Invoke(sheet, [factory(type)]);
    }

    /// <summary>
    /// 标签栏「最大化/恢复」按钮无实际效果(MewDock 最大化未完整接线),关闭模型级 TabSetEnableMaximize
    /// 使 TabSetNode.IsEnableMaximize / CanMaximize 为假,按钮不再渲染。DockingManager 不公开模型引用,
    /// 故按私有字段 _model 反射获取;模型在首次布局时才创建,故每次 Tune 重申。
    /// </summary>
    private void DisableTabSetMaximize()
    {
        if (TryGetModel() is not { } model) return;
        model.GetType()
            .GetProperty("TabSetEnableMaximize")
            ?.SetValue(model, false);
    }

    /// <summary>
    /// 侧边栏/编辑器区、编辑器区/底部面板之间的拖动分隔条做到最细:把 MewDock 模型的
    /// SplitterSize 设为 3(分隔条仅 3px,平时透明不可见,悬停/拖动时显示细高亮)。
    /// 模型经 DockingManager._model 反射获取,首次布局后的 arrange 即按新值收窄;
    /// 布局持久化会保存新值,后续启动直接生效。
    /// </summary>
    private void ThinDockSplitters()
    {
        if (TryGetModel() is not { } model) return;
        model.GetType()
            .GetProperty("SplitterSize")
            ?.SetValue(model, 3.0);
    }

    /// <summary>
    /// 底部面板 dock 排序归一化（ADR-000401）：MewDock 的 ReserveDocks 按 DockLayout.DockRank 升序切分，
    /// 默认 Left 先于 Bottom 会把 Panel 限制在侧栏右侧。这里在 Left 与 Bottom 同时存在且
    /// Left.DockRank &lt; Bottom.DockRank 时交换两者 rank，使 Bottom 先切走 docking 全宽
    /// （Panel 左缘 = 活动栏右侧、右缘贴窗口右缘），Left 只占 Panel 上方剩余区域。
    /// 每次 Tune 幂等重申：已满足不变量（或仅一侧存在）时 no-op；旧 layout.json 恢复、关闭重开、
    /// 自动隐藏后重新停靠都会在下一次 Tune 归位。反射成员缺失（升级改名等）时安全跳过，不抛异常。
    /// </summary>
    private void NormalizeBottomDockOrder()
    {
        if (TryGetModel() is not { } model)
        {
            return;
        }

        if (FindProperty(model.GetType(), "Layouts")?.GetValue(model) is not System.Collections.IEnumerable layouts)
        {
            return;
        }

        object? leftDock = null;
        object? bottomDock = null;
        foreach (var entry in layouts)
        {
            var layout = entry?.GetType().GetProperty("Value")?.GetValue(entry);
            if (layout is null)
            {
                continue;
            }

            var type = layout.GetType();
            var edge = FindProperty(type, "Edge")?.GetValue(layout)?.ToString();
            if (edge == "Left")
            {
                leftDock = layout;
            }
            else if (edge == "Bottom")
            {
                bottomDock = layout;
            }
        }

        if (leftDock is null || bottomDock is null)
        {
            return;
        }

        var leftRankProperty = FindProperty(leftDock.GetType(), "DockRank");
        var bottomRankProperty = FindProperty(bottomDock.GetType(), "DockRank");
        if (leftRankProperty?.GetValue(leftDock) is not double leftRank
            || bottomRankProperty?.GetValue(bottomDock) is not double bottomRank)
        {
            return;
        }

        // 不变量：Bottom 排在 Left 之外（rank 更小先切分）；已满足或相等时 no-op。
        if (leftRank >= bottomRank)
        {
            return;
        }

        leftRankProperty.SetValue(leftDock, bottomRank);
        bottomRankProperty.SetValue(bottomDock, leftRank);
    }

    /// <summary>按继承链查找属性（internal 成员声明在非公开基类时，单层 GetProperty 可能取不到）。</summary>
    private static PropertyInfo? FindProperty(Type type, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.GetProperty(name, flags) is { } property)
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>
    /// 拖动分隔条时鼠标样式按方向变为缩放指针(仿 VS Code):垂直分隔条(侧边栏/编辑器)→
    /// 左右缩放(SizeWE),水平分隔条(编辑器/底部面板)→ 上下缩放(SizeNS)。设置 UIElement.Cursor
    /// 后悬浮该分隔条即自动生效;新分隔条在布局变更重扫时按 IsColumnAxis 重新接线。
    /// </summary>
    private void WireSplitterCursors()
    {
        var assembly = typeof(DockingManager).Assembly;
        if (assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockSplitter") is not { } splitterType)
        {
            return;
        }

        // 0.23 DockSplitter.IsColumnAxis 为 internal（init 自身也按同一值设 Cursor，这里重申保持一致）
        var columnAxisProp = splitterType.GetProperty("IsColumnAxis", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (columnAxisProp is null || TryGetRoot() is not { } root)
        {
            return;
        }

        VisitDockElements(root, element =>
        {
            if (splitterType.IsInstanceOfType(element) && element is Control splitter)
            {
                splitter.Cursor = columnAxisProp.GetValue(element) is true
                    ? CursorType.SizeNS
                    : CursorType.SizeWE;
            }
        });
    }

    /// <summary>
    /// 视图层隐藏所有 tabset 的「最大化/恢复」按钮。按钮在 DockGroupView 构造时按模型 flag 创建,
    /// 而模型在首次布局(AddDocumentPane 路径)时才就绪,flag 时序不可控;直接隐藏视图的
    /// _maximizeButton 字段在所有场景下都可靠。
    /// </summary>
    private void HideMaximizeButtons()
    {
        var assembly = typeof(DockingManager).Assembly;
        if (assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockGroupView") is not { } viewType)
        {
            return;
        }

        var buttonField = viewType.GetField("_maximizeButton", BindingFlags.NonPublic | BindingFlags.Instance);
        if (buttonField is null || TryGetRoot() is not Panel root)
        {
            return;
        }

        var stack = new Stack<Panel>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var panel = stack.Pop();
            foreach (var child in panel.Children)
            {
                if (viewType.IsInstanceOfType(child))
                {
                    if (buttonField.GetValue(child) is FrameworkElement { IsVisible: true } button)
                    {
                        button.IsVisible = false;
                    }
                }
                else if (child is Panel nested)
                {
                    stack.Push(nested);
                }
            }
        }
    }

    /// <summary>
    /// 标题栏（DockCaption）隐藏 pin 按钮图标：只剩 Options/关闭。ForTool（侧栏/面板/浮动工具窗）的 pin
    /// tooltip 是 ToolTipAutoHide（自动隐藏），ForBorder（自动隐藏展开条）的 pin tooltip 是 ToolTipDock（停靠），
    /// 两者都算 pin 一并隐藏；停靠能力未删（仍可经自动隐藏边缘条按钮 DockEdgeTabButton 的右键菜单、
    /// DockPane.Pin() 等既有入口触发）；不触碰文档 tab（DockTabButton）与边缘条按钮（DockEdgeTabButton/ExtendedBorderButton）。
    /// </summary>
    private void HideCaptionPinButtons()
    {
        var captionType = typeof(DockingManager).Assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockCaption");
        if (captionType is null || TryGetRoot() is not { } root)
        {
            return;
        }

        VisitDockElements(root, element =>
        {
            if (!captionType.IsInstanceOfType(element) || element is not ContentControl { Content: Panel panel })
            {
                return;
            }

            foreach (var child in panel.Children)
            {
                if (child is Button button && IsCaptionPinButtonToolTip(ToolTipText(button)))
                {
                    if (button.IsVisible)
                    {
                        button.IsVisible = false;
                    }
                    _hiddenCaptionPinButtons.Add(button);
                }
            }
        });
    }

    private static string? ToolTipText(FrameworkElement element)
        => element.ToolTip is TextBlock textBlock ? textBlock.Text : null;

    /// <summary>
    /// 侧边栏（左停靠组 / 左自动隐藏展开条）标题栏隐藏关闭按钮：侧边栏显隐统一由活动栏与「视图」菜单管，
    /// 标题栏 × 是误触入口（点一下打散活动栏上下文）。底部面板、浮动工具窗与文档 tab 保留 ×。
    /// 停靠边按 caption 的父视图判定：停靠工具组读 DockGroupView 的 TabSetNode 经 DockingManager.EdgeOfGroup，
    /// 自动隐藏展开条读 DockEdgeBar.Edge（公开 DockEdge）。不碰菜单与模型能力（Options/分组菜单的「关闭」仍可用）。
    /// </summary>
    private void HideSideBarCaptionCloseButton()
    {
        var captionType = typeof(DockingManager).Assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockCaption");
        if (captionType is null || TryGetRoot() is not { } root)
        {
            return;
        }

        VisitDockElements(root, element =>
        {
            if (!captionType.IsInstanceOfType(element)
                || element is not ContentControl { Content: Panel panel }
                || !IsSideBarCaption((UIElement)element))
            {
                return;
            }

            foreach (var button in panel.Children.OfType<Button>())
            {
                if (ToolTipText(button) == MewUIDockString.ToolTipClose.Value && button.IsVisible)
                {
                    button.IsVisible = false;
                }
            }
        });
    }

    /// <summary>caption 所属停靠区是否在左边（侧边栏）；判不了边（浮动窗、未就绪）返回 false。</summary>
    private static bool IsSideBarCaption(UIElement caption)
    {
        var parent = caption.Parent;
        if (parent is null)
        {
            return false;
        }

        // 停靠工具组：DockGroupView 持有 TabSetNode，停靠边取模型布局
        if (typeof(DockingManager).Assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockGroupView") is { } groupViewType
            && groupViewType.IsInstanceOfType(parent))
        {
            var tabSetField = groupViewType.GetField("_tabSet", BindingFlags.NonPublic | BindingFlags.Instance);
            var edgeOfGroup = typeof(DockingManager).GetMethod("EdgeOfGroup", BindingFlags.NonPublic | BindingFlags.Static);
            return tabSetField is not null && edgeOfGroup is not null
                && tabSetField.GetValue(parent) is { } tabSet
                && Equals(edgeOfGroup.Invoke(null, [tabSet]), DockEdge.Left);
        }

        // 自动隐藏展开条（DockEdgeBar 子类，含 ExtendedBorderBar）：公开的 Edge 属性直接给出停靠边
        if (parent.GetType().GetProperty("Edge")?.GetValue(parent) is DockEdge edge)
        {
            return edge == DockEdge.Left;
        }

        return false;
    }

    /// <summary>
    /// 标题栏（DockCaption）的 Options 菜单在 MewDock 内由私有委托动态构建，不经过 DockingManager
    /// 的 TabMenuOpening/GroupMenuOpening（那两个事件只覆盖 tab/组头右键菜单）。这里在 adapter 内反射
    /// 包装该委托：原构建照跑后按当前字符串表剪掉「自动隐藏」与「停靠」；每实例仅包装一次保证 Tune 幂等。
    /// </summary>
    private void PruneToolCaptionMenus()
    {
        var assembly = typeof(DockingManager).Assembly;
        var captionType = assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockCaption");
        var buildMenuField = captionType?.GetField("_buildMenu", BindingFlags.NonPublic | BindingFlags.Instance);
        if (captionType is null || buildMenuField is null || TryGetRoot() is not { } root)
        {
            return;
        }

        VisitDockElements(root, element =>
        {
            if (captionType.IsInstanceOfType(element))
            {
                WireCaptionMenu(element, buildMenuField);
            }
        });
    }

    private void WireCaptionMenu(UIElement caption, FieldInfo buildMenuField)
    {
        if (!_configuredCaptionMenus.Add(caption))
        {
            return;
        }

        if (buildMenuField.GetValue(caption) is not Action<ContextMenu, CommandScope> buildMenu)
        {
            _configuredCaptionMenus.Remove(caption);
            return;
        }

        buildMenuField.SetValue(caption, (Action<ContextMenu, CommandScope>)((menu, commands) =>
        {
            buildMenu(menu, commands);
            PruneToolOptionsMenu(menu);
            // 侧边栏的 Options 弹出菜单不画边框（背景照旧）：仅侧边栏，底部面板/浮动窗仍带边框
            if (IsSideBarCaption(caption))
            {
                menu.BorderThickness = 0.0;
            }
        }));
    }

    /// <summary>
    /// 编辑器 tab 的「×」关闭按钮仅鼠标悬浮时显示,且 tab 宽度不随悬浮/按钮显隐变化。
    /// 关闭按钮始终占据布局空间(IsVisible 保持 true),未悬浮时置透明并关闭命中测试;
    /// 悬浮 tab 时恢复显示。0.23 的 DockTabButton 没有 _closeButton 字段:模板路径关在 _closePart,
    /// 默认路径关闭按钮（DockGlyphButton Kind=TabClose）是私有 _ownLayout(DockPanel) 的第一个 Button,
    /// 均经反射按新结构取;运行时新建 tab 时 Tune 会重新执行,已接线实例用 _configuredTabClose 去重。
    /// 仅文档 tab 有关闭按钮,工具 tab(_ownLayout/_closePart 皆 null)自动跳过。
    /// </summary>
    private void ConfigureTabCloseHover()
    {
        var assembly = typeof(DockingManager).Assembly;
        if (assembly.GetType("Aprillz.MewUI.MewDock.Controls.DockTabButton") is not { } tabType)
        {
            return;
        }

        var ownLayoutField = tabType.GetField("_ownLayout", BindingFlags.NonPublic | BindingFlags.Instance);
        var closePartField = tabType.GetField("_closePart", BindingFlags.NonPublic | BindingFlags.Instance);
        if (ownLayoutField is null || TryGetRoot() is not { } root)
        {
            return;
        }

        VisitDockElements(root, element =>
        {
            if (tabType.IsInstanceOfType(element))
            {
                WireTabCloseHover(element, ownLayoutField, closePartField);
            }
        });
    }

    /// <summary>深度优先遍历停靠区视图树(tabset 等 Control 仅实现 IVisualTreeHost,不属 Panel)。</summary>
    private static void VisitDockElements(Element element, Action<UIElement> visit)
    {
        if (element is UIElement uiElement)
        {
            visit(uiElement);
        }

        if (element is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                VisitDockElements(child, visit);
            }
        }
        else if (element is IVisualTreeHost host)
        {
            host.VisitChildren(child =>
            {
                VisitDockElements(child, visit);
                return true;
            });
        }
    }

    private void WireTabCloseHover(UIElement tab, FieldInfo ownLayoutField, FieldInfo? closePartField)
    {
        if (!_configuredTabClose.Add(tab))
        {
            return;
        }

        Button? closeButton = closePartField?.GetValue(tab) as Button;
        if (closeButton is null && ownLayoutField.GetValue(tab) is Panel ownLayout)
        {
            closeButton = ownLayout.Children.OfType<Button>().FirstOrDefault();
        }
        if (closeButton is null)
        {
            return;
        }

        // 关闭按钮(16px)始终占据布局空间,保证 tab 宽度不随悬浮/按钮显隐变化;
        // 未悬浮时隐藏「×」内容并关闭命中测试,悬浮 tab 时恢复。
        var glyph = closeButton.Content as UIElement;
        if (glyph is not null)
        {
            glyph.IsVisible = false;
        }
        closeButton.IsHitTestVisible = false;
        tab.MouseEnter += _ =>
        {
            if (glyph is not null)
            {
                glyph.IsVisible = true;
            }
            closeButton.IsHitTestVisible = true;
        };
        tab.MouseLeave += _ =>
        {
            if (glyph is not null)
            {
                glyph.IsVisible = false;
            }
            closeButton.IsHitTestVisible = false;
        };
    }
}
