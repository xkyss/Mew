using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.MewDock;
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
        Assert.Equal(0, shell.HiddenAutoHideButtonCount);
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
        .GetType("Aprillz.MewUI.MewDock.Extended.DockCaption", throwOnError: true)!;

    // ---- 工具标题栏自动隐藏按钮隐藏（票据 01） ----

    [Fact]
    public void IsAutoHideButtonToolTip_按字符串表当前文案匹配_其它按钮不匹配()
    {
        MewDockShell.Localize();

        Assert.True(MewDockShell.IsAutoHideButtonToolTip("自动隐藏"));
        Assert.False(MewDockShell.IsAutoHideButtonToolTip("停靠"));
        Assert.False(MewDockShell.IsAutoHideButtonToolTip("关闭"));
        Assert.False(MewDockShell.IsAutoHideButtonToolTip("Options"));
        Assert.False(MewDockShell.IsAutoHideButtonToolTip(null));
    }

    [Fact]
    public void Tune_工具标题栏_隐藏自动隐藏按钮_保留Options与关闭_展开条停靠按钮不误伤()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        docking.AddDocumentPane("文档", new StackPanel(), "doc1");
        var shell = new MewDockShell(docking);

        shell.Tune();

        var captions = FindElements(docking, CaptionType);
        var toolCaptions = captions.Where(c => ParentTypeName(c) == "FlexTabSetView").ToList();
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
            Assert.Contains(buttons, b => ToolTipText(b) == MewUIDockString.ToolTipClose.Value && b.IsVisible);
        }

        foreach (var caption in borderCaptions)
        {
            var buttons = CaptionButtons(caption);
            var dockButtons = buttons
                .Where(b => ToolTipText(b) == MewUIDockString.ToolTipDock.Value)
                .ToList();
            Assert.NotEmpty(dockButtons);
            Assert.All(dockButtons, b => Assert.True(b.IsVisible));
        }

        Assert.True(shell.HiddenAutoHideButtonCount > 0);
    }

    [Fact]
    public void Tune_自动隐藏展开条_钉回停靠按钮仍可见()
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
        Assert.True(dockButton!.IsVisible);
    }

    [Fact]
    public void Tune_工具标题栏_连调两次_隐藏按钮计数稳定且按钮保持隐藏()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        var shell = new MewDockShell(docking);

        shell.Tune();
        var afterFirst = shell.HiddenAutoHideButtonCount;
        shell.Tune();

        Assert.True(afterFirst > 0);
        Assert.Equal(afterFirst, shell.HiddenAutoHideButtonCount);
        var toolCaption = FindElements(docking, CaptionType)
            .First(c => ParentTypeName(c) == "FlexTabSetView");
        var autoHide = CaptionButtons(toolCaption)
            .Where(b => ToolTipText(b) == MewUIDockString.ToolTipAutoHide.Value);
        Assert.All(autoHide, b => Assert.False(b.IsVisible));
    }

    // ---- Options 菜单剪枝（票据 02） ----

    [Fact]
    public void RedundantToolOptionsMenuTexts_仅当前自动隐藏文案_保留浮动与关闭()
    {
        MewDockShell.Localize();

        var redundant = MewDockShell.RedundantToolOptionsMenuTexts();

        Assert.Contains("自动隐藏", redundant);
        Assert.DoesNotContain("浮动", redundant);
        Assert.DoesNotContain("关闭", redundant);
    }

    [Fact]
    public void PruneMenuTexts_Options冗余_摘除自动隐藏保留浮动与关闭()
    {
        MewDockShell.Localize();

        var kept = MewDockShell.PruneMenuTexts(
            ["浮动", "自动隐藏", "关闭"],
            MewDockShell.RedundantToolOptionsMenuTexts());

        Assert.Equal(["浮动", "关闭"], kept);
    }

    [Fact]
    public void PruneToolOptionsMenu_真实菜单_仅摘除自动隐藏()
    {
        MewDockShell.Localize();
        var menu = new ContextMenu();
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
    public void Tune_已接线DockCaption_Options菜单构建后无自动隐藏_保留浮动与关闭()
    {
        MewDockShell.Localize();
        var docking = new DockingManager();
        docking.AddToolPane("侧栏", new StackPanel(), DockEdge.Left, "side");
        docking.AddToolPane("面板", new StackPanel(), DockEdge.Bottom, "panel");
        var shell = new MewDockShell(docking);

        shell.Tune();

        var toolCaptions = FindElements(docking, CaptionType)
            .Where(c => ParentTypeName(c) == "FlexTabSetView")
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
            Assert.Contains(MewUIDockString.MemuDock.Value, texts);
            Assert.Contains(MewUIDockString.MenuFloat.Value, texts);
            Assert.Contains(MewUIDockString.MenuClose.Value, texts);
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
            .First(c => ParentTypeName(c) == "FlexTabSetView");
        var texts = BuildCaptionMenuTexts(toolCaption);
        Assert.Equal(texts.Distinct().Count(), texts.Count);
        Assert.DoesNotContain(MewUIDockString.MenuAutoHide.Value, texts);
    }

    private static List<string> BuildCaptionMenuTexts(UIElement caption)
    {
        var buildMenuField = CaptionType.GetField("_buildMenu", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var buildMenu = (Action<ContextMenu, CommandScope>)buildMenuField.GetValue(caption)!;
        var menu = new ContextMenu();
        using var commands = new CommandScope();
        buildMenu(menu, commands);
        // 命令菜单项的显示文案经 MenuItem.ToString()/GetParsedText() 取得（Text 属性在绑定 Command 时为空）。
        return menu.Items.OfType<MenuItem>().Select(item => item.ToString()).ToList();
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
