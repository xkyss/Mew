using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.MewDock;
using Aprillz.MewUI.MewDock.Controls;
using Mew.Workbench;
using System.Reflection;
using Xunit;

namespace Mew.Host.Tests;

/// <summary>
/// MewDockShell 适配层（ADR-000205 票据 01）：字符串表中文化、分组菜单去重（以字符串表当前值为准）、
/// Tune 幂等契约。Tune 用真实 DockingManager 无头驱动（组合测试先例：MewUI 控件可零窗口构建）。
/// </summary>
public class MewDockShellTests
{
    // ---- 字符串表迁移 ----

    [Fact]
    public void Localize_字符串表中文化生效_空标题留白()
    {
        MewDockShell.Localize();

        Assert.Equal("自动隐藏", MewUIDockString.MenuAutoHide.Value);
        Assert.Equal("关闭", MewUIDockString.MenuClose.Value);
        Assert.Equal("", MewUIDockString.TitleUnnamedTab.Value);
    }

    // ---- 菜单去重：以字符串表当前值为准 ----

    [Fact]
    public void RedundantGroupMenuTexts_Localize后取当前文案()
    {
        MewDockShell.Localize();

        var redundant = MewDockShell.RedundantGroupMenuTexts();

        Assert.Contains("自动隐藏", redundant);
        Assert.Contains("关闭", redundant);
    }

    [Fact]
    public void PruneGroupMenuTexts_纯函数_摘除冗余保留其余()
    {
        List<string> texts = ["浮动", "自动隐藏", "关闭", "关闭全部"];
        HashSet<string> redundant = new(StringComparer.Ordinal) { "自动隐藏", "关闭" };

        var kept = MewDockShell.PruneGroupMenuTexts(texts, redundant);

        Assert.Equal(["浮动", "关闭全部"], kept);
    }

    [Fact]
    public void PruneGroupMenu_真实菜单_同义项被摘除_独立项保留()
    {
        MewDockShell.Localize();
        var menu = new ContextMenu();
        menu.AddItem("浮动", true);
        menu.AddItem("自动隐藏", true);
        menu.AddItem("关闭", true);
        menu.AddItem("关闭全部", true);

        MewDockShell.PruneGroupMenu(menu);

        Assert.Equal(["浮动", "关闭全部"], menu.Items.OfType<MenuItem>().Select(i => i.Text).ToArray());
    }

    // ---- Tune 幂等契约 ----

    [Fact]
    public void Tune_真实DockingManager_连调两次_接线去重不重复()
    {
        var docking = new DockingManager();
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);

        shell.Tune();
        var afterFirst = shell.ConfiguredTabCloseCount;

        shell.Tune();

        Assert.True(afterFirst > 0, $"应有文档 tab 接线了关闭悬浮,实际 {afterFirst}");
        Assert.Equal(afterFirst, shell.ConfiguredTabCloseCount);
    }

    [Fact]
    public void Tune_空停靠_连调两次_不抛异常()
    {
        var shell = new MewDockShell(new DockingManager());

        shell.Tune();
        shell.Tune();

        Assert.Equal(0, shell.ConfiguredTabCloseCount);
        Assert.Equal(0, shell.HiddenCaptionPinButtonCount);
        Assert.Equal(0, shell.ConfiguredCaptionMenuCount);
        Assert.False(shell.ZoneStylesApplied); // 子树未就绪:注册未发生,守卫不置位
    }

    // ---- 0.20.2 触点语义核对（ADR-000300 票据 02）：名字存活 ≠ 行为不变,以下断言验证反射调参真实生效 ----

    [Fact]
    public void Tune_触点语义_模型级TabSetEnableMaximize与SplitterSize真实生效()
    {
        var docking = new DockingManager();
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);

        shell.Tune();

        var model = typeof(DockingManager)
            .GetField("_model", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.GetValue(docking);
        Assert.NotNull(model);
        Assert.False((bool)model!.GetType().GetProperty("TabSetEnableMaximize")!.GetValue(model)!);
        Assert.Equal(3.0, (double)model.GetType().GetProperty("SplitterSize")!.GetValue(model)!);
    }

    [Fact]
    public void Tune_触点语义_子树就绪后边框覆盖样式注册成功()
    {
        var docking = new DockingManager();
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);

        shell.Tune();

        Assert.True(shell.ZoneStylesApplied);
    }

    [Fact]
    public void Tune_触点语义_空停靠注册未发生_添加窗格后重试成功()
    {
        var docking = new DockingManager();
        var shell = new MewDockShell(docking);
        shell.Tune();
        Assert.False(shell.ZoneStylesApplied);

        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        shell.Tune();

        Assert.True(shell.ZoneStylesApplied); // 首个后续 Tune 补注册(守卫重试语义)
    }
}

/// <summary>v0.3.5 票据 01/02：工具标题栏 DockCaption 按钮隐藏与 Options 菜单剪枝（真实无头 DockingManager）。</summary>
public class MewDockShellCaptionTrimTests
{
    private static readonly Type CaptionType = typeof(DockingManager).Assembly
        .GetType("Aprillz.MewUI.MewDock.Controls.DockCaption", throwOnError: true)!;

    // ---- 标题栏 pin 按钮隐藏（autoHide / dock 两种） ----

    [Fact]
    public void IsCaptionPinButtonToolTip_两种pin文案都算_其它按钮不匹配()
    {
        MewDockShell.Localize();

        Assert.True(MewDockShell.IsCaptionPinButtonToolTip("自动隐藏")); // ForTool 的 pin
        Assert.True(MewDockShell.IsCaptionPinButtonToolTip("停靠"));   // ForBorder 的 pin
        Assert.False(MewDockShell.IsCaptionPinButtonToolTip("关闭"));
        Assert.False(MewDockShell.IsCaptionPinButtonToolTip("Options"));
        Assert.False(MewDockShell.IsCaptionPinButtonToolTip(null));
    }

    [Fact]
    public void Tune_标题栏_两种pin都隐藏_只留Options_关闭按边区分()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);

        shell.Tune();

        var captions = FindElements(docking, CaptionType);
        var toolCaptions = captions.Where(c => ParentTypeName(c) == "DockGroupView").ToList();
        var borderCaptions = captions.Where(c => ParentTypeName(c) == "ExtendedBorderBar").ToList();
        Assert.NotEmpty(toolCaptions);
        Assert.NotEmpty(borderCaptions);

        foreach (var caption in toolCaptions)
        {
            var buttons = CaptionButtons(caption);
            var autoHideButtons = buttons
                .Where(b => ToolTipText(b) == MewUIDockString.ToolTipAutoHide.Value)
                .ToList();
            Assert.NotEmpty(autoHideButtons);
            Assert.All(autoHideButtons, b => Assert.False(b.IsVisible));
            Assert.Contains(buttons, b => ToolTipText(b) == MewUIDockString.ToolTipOptions.Value && b.IsVisible);
            // 侧边栏（左）无关闭按钮；底部面板保留
            var closeVisible = buttons.Any(b => ToolTipText(b) == MewUIDockString.ToolTipClose.Value && b.IsVisible);
            Assert.Equal(CaptionTitle(caption) != "侧栏", closeVisible);
        }

        foreach (var caption in borderCaptions)
        {
            var buttons = CaptionButtons(caption);
            var dockButtons = buttons
                .Where(b => ToolTipText(b) == MewUIDockString.ToolTipDock.Value)
                .ToList();
            Assert.NotEmpty(dockButtons);
            Assert.All(dockButtons, b => Assert.False(b.IsVisible));
            Assert.Contains(buttons, b => ToolTipText(b) == MewUIDockString.ToolTipOptions.Value && b.IsVisible);
            // 左侧（自动隐藏的侧边栏）同样无关闭按钮；其它边保留
            var closeVisible = buttons.Any(b => ToolTipText(b) == MewUIDockString.ToolTipClose.Value && b.IsVisible);
            var edge = caption.Parent?.GetType().GetProperty("Edge")?.GetValue(caption.Parent)?.ToString();
            Assert.Equal(edge != "Left", closeVisible);
        }

        Assert.True(shell.HiddenCaptionPinButtonCount > 0);
    }

    [Fact]
    public void Tune_自动隐藏展开条_钉回停靠按钮一并隐藏_菜单只剩浮动与关闭()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        var shell = new MewDockShell(docking);
        shell.Tune();

        docking.Groups.First(g => !g.IsDocument).Unpin();
        shell.Tune();

        var borderCaption = FindElements(docking, CaptionType)
            .FirstOrDefault(c => ParentTypeName(c) == "ExtendedBorderBar");
        Assert.NotNull(borderCaption);
        var dockButton = CaptionButtons(borderCaption!)
            .FirstOrDefault(b => ToolTipText(b) == MewUIDockString.ToolTipDock.Value);
        Assert.NotNull(dockButton);
        Assert.False(dockButton!.IsVisible);
        // pin 按钮与菜单里的「停靠」都收起；停靠能力本身仍在（自动隐藏边缘条按钮右键菜单 / DockPane.Pin()）。
        var texts = BuildCaptionMenuTexts(borderCaption);
        Assert.DoesNotContain(MewUIDockString.MemuDock.Value, texts);
        Assert.Contains(MewUIDockString.MenuFloat.Value, texts);
        Assert.Contains(MewUIDockString.MenuClose.Value, texts);
    }

    [Fact]
    public void Tune_标题栏_连调两次_隐藏按钮计数稳定且按钮保持隐藏()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        var shell = new MewDockShell(docking);

        shell.Tune();
        var afterFirst = shell.HiddenCaptionPinButtonCount;
        shell.Tune();

        Assert.True(afterFirst > 0);
        Assert.Equal(afterFirst, shell.HiddenCaptionPinButtonCount);
        var toolCaption = FindElements(docking, CaptionType)
            .First(c => ParentTypeName(c) == "DockGroupView");
        var autoHide = CaptionButtons(toolCaption)
            .Where(b => ToolTipText(b) == MewUIDockString.ToolTipAutoHide.Value);
        Assert.All(autoHide, b => Assert.False(b.IsVisible));
    }

    [Fact]
    public void Tune_展开条标题栏_连调两次_隐藏按钮计数稳定且停靠按住隐藏()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        var shell = new MewDockShell(docking);
        shell.Tune();

        docking.Groups.First(g => !g.IsDocument).Unpin();
        shell.Tune();
        var afterFirst = shell.HiddenCaptionPinButtonCount;
        shell.Tune();

        Assert.True(afterFirst > 0);
        Assert.Equal(afterFirst, shell.HiddenCaptionPinButtonCount);
        var borderCaption = FindElements(docking, CaptionType)
            .First(c => ParentTypeName(c) == "ExtendedBorderBar");
        var dockButtons = CaptionButtons(borderCaption)
            .Where(b => ToolTipText(b) == MewUIDockString.ToolTipDock.Value);
        Assert.All(dockButtons, b => Assert.False(b.IsVisible));
    }

    // ---- Options 菜单剪枝（票据 02） ----

    [Fact]
    public void RedundantToolOptionsMenuTexts_含自动隐藏与停靠_保留浮动与关闭()
    {
        MewDockShell.Localize();

        var redundant = MewDockShell.RedundantToolOptionsMenuTexts();

        Assert.Contains(MewUIDockString.MenuAutoHide.Value, redundant);
        Assert.Contains(MewUIDockString.MemuDock.Value, redundant);
        Assert.DoesNotContain(MewUIDockString.MenuFloat.Value, redundant);
        Assert.DoesNotContain(MewUIDockString.MenuClose.Value, redundant);
    }

    [Fact]
    public void PruneMenuTexts_Options冗余_摘除自动隐藏与停靠保留浮动与关闭()
    {
        MewDockShell.Localize();

        var kept = MewDockShell.PruneMenuTexts(
            ["浮动", "自动隐藏", "停靠", "关闭"],
            MewDockShell.RedundantToolOptionsMenuTexts());

        Assert.Equal(["浮动", "关闭"], kept);
    }

    [Fact]
    public void PruneToolOptionsMenu_真实菜单_摘除自动隐藏与停靠()
    {
        MewDockShell.Localize();
        var menu = new ContextMenu();
        menu.AddItem("停靠", true);
        menu.AddItem("浮动", true);
        menu.AddItem("自动隐藏", true);
        menu.AddItem("关闭", true);

        MewDockShell.PruneToolOptionsMenu(menu);

        Assert.Equal(["浮动", "关闭"], menu.Items.OfType<MenuItem>().Select(i => i.Text).ToArray());
    }

    [Fact]
    public void PruneGroupMenu_真实命令菜单项_按显示文案摘除自动隐藏与关闭()
    {
        MewDockShell.Localize();
        var menu = new ContextMenu();
        var scope = new CommandScope();
        menu.AddItem(MewCommands.Register(scope, "test.float", "浮动", () => { }));
        menu.AddItem(MewCommands.Register(scope, "test.autoHide", "自动隐藏", () => { }));
        menu.AddSeparator();
        menu.AddItem(MewCommands.Register(scope, "test.close", "关闭", () => { }));
        menu.AddItem(MewCommands.Register(scope, "test.closeAll", "关闭全部", () => { }));

        MewDockShell.PruneGroupMenu(menu);

        var texts = menu.Items.OfType<MenuItem>().Select(item => item.ToString()).ToList();
        Assert.Contains("浮动", texts);
        Assert.Contains("关闭全部", texts);
        Assert.DoesNotContain("自动隐藏", texts);
        Assert.DoesNotContain("关闭", texts);
    }

    [Fact]
    public void Tune_已接线DockCaption_Options菜单无自动隐藏与停靠_保留浮动与关闭()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        var shell = new MewDockShell(docking);

        shell.Tune();

        var toolCaptions = FindElements(docking, CaptionType)
            .Where(c => ParentTypeName(c) == "DockGroupView")
            .ToList();
        var borderCaptions = FindElements(docking, CaptionType)
            .Where(c => ParentTypeName(c) == "ExtendedBorderBar")
            .ToList();
        Assert.NotEmpty(toolCaptions);
        Assert.NotEmpty(borderCaptions);

        foreach (var caption in toolCaptions)
        {
            var texts = BuildCaptionMenuTexts(caption);
            Assert.Contains(MewUIDockString.MenuFloat.Value, texts);
            Assert.Contains(MewUIDockString.MenuClose.Value, texts);
            Assert.DoesNotContain(MewUIDockString.MenuAutoHide.Value, texts);
        }

        foreach (var caption in borderCaptions)
        {
            var texts = BuildCaptionMenuTexts(caption);
            Assert.Contains(MewUIDockString.MenuFloat.Value, texts);
            Assert.Contains(MewUIDockString.MenuClose.Value, texts);
            Assert.DoesNotContain(MewUIDockString.MemuDock.Value, texts);
            Assert.DoesNotContain(MewUIDockString.MenuAutoHide.Value, texts);
        }
    }

    [Fact]
    public void Tune_标题栏菜单接线_连调两次_计数稳定且菜单项不重复()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        var shell = new MewDockShell(docking);

        shell.Tune();
        var afterFirst = shell.ConfiguredCaptionMenuCount;
        shell.Tune();

        Assert.True(afterFirst > 0);
        Assert.Equal(afterFirst, shell.ConfiguredCaptionMenuCount);
        var toolCaption = FindElements(docking, CaptionType)
            .First(c => ParentTypeName(c) == "DockGroupView");
        var texts = BuildCaptionMenuTexts(toolCaption);
        Assert.Equal(texts.Distinct().Count(), texts.Count);
        Assert.DoesNotContain(MewUIDockString.MenuAutoHide.Value, texts);
    }

    // ---- 0.23.0 结构重写后的样式覆盖与关闭按钮接线（票据 02 新增） ----

    [Fact]
    public void Tune_0_23样式覆盖_新类型控件无边框且分隔条去grip()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);
        shell.Tune();

        var groupViews = FindElements(docking, typeof(DockGroupView)).Cast<DockGroupView>().ToList();
        Assert.NotEmpty(groupViews);
        Assert.All(groupViews, view =>
        {
            Assert.Equal(0.0, view.BorderThickness);
            Assert.Equal(0.0, view.CornerRadius);
            Assert.Equal(0, view.BorderBrush.A);
        });

        var tabButtons = FindElements(docking, typeof(DockTabButton)).Cast<DockTabButton>().ToList();
        Assert.NotEmpty(tabButtons);
        Assert.All(tabButtons, tab =>
        {
            Assert.Equal(0.0, tab.BorderThickness);
            Assert.Equal(0, tab.BorderBrush.A);
            Assert.Equal(20.0, tab.MinHeight);
        });

        var splitters = FindElements(docking, typeof(DockSplitter)).Cast<DockSplitter>().ToList();
        Assert.NotEmpty(splitters);
        Assert.All(splitters, splitter => Assert.Equal(0, splitter.BorderBrush.A));

        var borderBarType = typeof(DockingManager).Assembly.GetType(
            "Aprillz.MewUI.MewDock.Extended.ExtendedBorderBar", throwOnError: true)!;
        var borderBars = FindElements(docking, borderBarType).Cast<Control>().ToList();
        Assert.NotEmpty(borderBars);
        Assert.All(borderBars, bar =>
        {
            Assert.Equal(0, bar.BorderBrush.A);
            Assert.NotEqual(0, bar.Background.A); // 保留默认样式背景（ContainerBackground）
        });
    }

    [Fact]
    public void Tune_0_23文档tab关闭按钮接线_默认glyph隐藏并关闭命中测试()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);
        shell.Tune();

        var tabs = FindElements(docking, typeof(DockTabButton)).Cast<DockTabButton>().ToList();
        var docTab = tabs.FirstOrDefault(t => t.IsDocument);
        Assert.NotNull(docTab);
        var ownLayout = typeof(DockTabButton)
            .GetField("_ownLayout", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(docTab) as Panel;
        Assert.NotNull(ownLayout);
        var closeButton = ownLayout!.Children.OfType<Button>().FirstOrDefault();
        Assert.NotNull(closeButton);
        var glyph = Assert.IsAssignableFrom<UIElement>(closeButton!.Content);
        Assert.False(glyph.IsVisible);
        Assert.False(closeButton.IsHitTestVisible);
        Assert.True(shell.ConfiguredTabCloseCount > 0);

        var toolTab = tabs.FirstOrDefault(t => !t.IsDocument);
        Assert.NotNull(toolTab);
        var toolOwnLayout = typeof(DockTabButton)
            .GetField("_ownLayout", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(toolTab);
        Assert.Null(toolOwnLayout);
    }

    // ---- 侧边栏标题栏关闭按钮移除 ----

    [Fact]
    public void Tune_侧边栏标题栏_关闭按钮隐藏_Options保留_底部面板保留关闭()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        var shell = new MewDockShell(docking);
        shell.Tune();

        var captions = FindElements(docking, CaptionType)
            .Where(c => ParentTypeName(c) == "DockGroupView")
            .ToList();
        var sideCaption = captions.FirstOrDefault(c => CaptionTitle(c) == "侧栏");
        var panelCaption = captions.FirstOrDefault(c => CaptionTitle(c) == "面板");
        Assert.NotNull(sideCaption);
        Assert.NotNull(panelCaption);

        var sideButtons = CaptionButtons(sideCaption!);
        Assert.DoesNotContain(sideButtons, b => ToolTipText(b) == MewUIDockString.ToolTipClose.Value && b.IsVisible);
        Assert.Contains(sideButtons, b => ToolTipText(b) == MewUIDockString.ToolTipOptions.Value && b.IsVisible);

        Assert.Contains(CaptionButtons(panelCaption!), b => ToolTipText(b) == MewUIDockString.ToolTipClose.Value && b.IsVisible);
    }

    [Fact]
    public void Tune_左侧自动隐藏展开条_关闭按钮也隐藏()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        var shell = new MewDockShell(docking);
        shell.Tune();

        docking.Groups.First(g => !g.IsDocument).Unpin();
        shell.Tune();

        var borderCaption = FindElements(docking, CaptionType)
            .First(c => ParentTypeName(c) == "ExtendedBorderBar");
        var buttons = CaptionButtons(borderCaption);
        Assert.DoesNotContain(buttons, b => ToolTipText(b) == MewUIDockString.ToolTipClose.Value && b.IsVisible);
        Assert.Contains(buttons, b => ToolTipText(b) == MewUIDockString.ToolTipOptions.Value && b.IsVisible);
    }

    [Fact]
    public void Tune_侧边栏Options菜单_无边框_底部面板保留边框()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        var shell = new MewDockShell(docking);
        shell.Tune();

        var captions = FindElements(docking, CaptionType)
            .Where(c => ParentTypeName(c) == "DockGroupView")
            .ToList();
        var sideMenu = BuildCaptionMenu(captions.First(c => CaptionTitle(c) == "侧栏"), initialBorderThickness: 1);
        var panelMenu = BuildCaptionMenu(captions.First(c => CaptionTitle(c) == "面板"), initialBorderThickness: 1);

        Assert.Equal(0.0, sideMenu.BorderThickness);
        Assert.Equal(1.0, panelMenu.BorderThickness);
    }

    private static string? CaptionTitle(UIElement caption) =>
        (string?)CaptionType.GetProperty("Title")?.GetValue(caption);

    private static List<string> BuildCaptionMenuTexts(UIElement caption) =>
        BuildCaptionMenu(caption).Items.OfType<MenuItem>().Select(item => item.ToString()).ToList();

    private static ContextMenu BuildCaptionMenu(UIElement caption, double initialBorderThickness = 0)
    {
        var buildMenuField = CaptionType.GetField("_buildMenu", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var buildMenu = (Action<ContextMenu, CommandScope>)buildMenuField.GetValue(caption)!;
        // 预置边框厚度：无头环境菜单未挂样式（默认 0），预置后才能区分「本地被改成 0」与「本就没里」
        var menu = new ContextMenu { BorderThickness = initialBorderThickness };
        using var commands = new CommandScope();
        buildMenu(menu, commands);
        return menu;
    }

    // ---- 测试助手 ----

    private static string? ParentTypeName(UIElement element) => element.Parent?.GetType().Name;

    private static List<Button> CaptionButtons(UIElement caption) =>
        caption is ContentControl { Content: Panel panel }
            ? panel.Children.OfType<Button>().ToList()
            : [];

    private static string? ToolTipText(FrameworkElement element) =>
        element.ToolTip is TextBlock textBlock ? textBlock.Text : null;

    private static List<UIElement> FindElements(Element root, Type type)
    {
        var result = new List<UIElement>();
        Visit(root, element =>
        {
            if (type.IsInstanceOfType(element))
            {
                result.Add(element);
            }
        });
        return result;
    }

    private static void Visit(Element element, Action<UIElement> visit)
    {
        if (element is UIElement uiElement)
        {
            visit(uiElement);
        }

        if (element is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                Visit(child, visit);
            }
        }
        else if (element is IVisualTreeHost host)
        {
            host.VisitChildren(child =>
            {
                Visit(child, visit);
                return true;
            });
        }
    }
}
