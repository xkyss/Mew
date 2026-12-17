using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.MewDock;
using Aprillz.MewUI.MewDock.Controls;
using Mew.Workbench;
using Xunit;
using WorkbenchType = Mew.Workbench.Workbench;

namespace Mew.Host.Tests;

/// <summary>
/// v0.4.1 票据 01/02：底部面板停靠位置几何不变量（真实 Workbench.Build + 无头 Measure/Arrange）。
/// 断言只钉相对几何：Panel 左缘靠内容区左缘（= 侧栏左缘）、右缘贴 docking 右缘、
/// 侧栏与编辑器区止于 Panel 上沿；活动栏（48 DIP）与状态栏位置尺寸不变。
/// docking 内容区因既有空自动隐藏边条内缩（v0.4.0 起存在，本版不改）按已确认口径 A 验收。
/// </summary>
public class WorkbenchPanelDockLayoutTests
{
    private const double CanvasWidth = 1000;
    private const double CanvasHeight = 700;
    private const double ActivityBarWidth = 48;
    private const double Tolerance = 0.01;

    [Fact]
    public void Build_默认布局_Panel左缘靠侧栏左缘_侧栏与编辑器止于Panel上沿()
    {
        using var _ = IsolateUserLayoutFiles();

        var (_, root, docking) = BuildWorkbench();
        Layout(root);
        var geometry = MeasureGeometry(root, docking);
        AssertPanelDockLayout(geometry);
    }

    [Fact]
    public void Tune_连续两次_几何稳定且不抛异常()
    {
        using var _ = IsolateUserLayoutFiles();

        var (_, root, docking) = BuildWorkbench();
        Layout(root);
        var shell = new MewDockShell(docking);
        shell.Tune();
        Layout(root);
        var before = MeasureGeometry(root, docking);

        var exception = Record.Exception(() =>
        {
            shell.Tune();
            Layout(root);
        });

        Assert.Null(exception);
        var after = MeasureGeometry(root, docking);
        Assert.Equal(before.Panel, after.Panel);
        Assert.Equal(before.SideBar, after.SideBar);
        Assert.Equal(before.Editor, after.Editor);
        AssertPanelDockLayout(after);
    }

    /// <summary>
    /// 新布局不变量（口径见 PRD/ADR-000401）：docking 内容区因既有空自动隐藏边缘条内缩（v0.4.0 起存在，本版不改），
    /// 因而 Panel 左缘与侧栏左缘、内容区左缘对齐，右缘仍贴 docking/窗口右边；侧栏与编辑器底边止于 Panel 上沿。
    /// </summary>
    private static void AssertPanelDockLayout(DockLayoutGeometry geometry)
    {
        var panel = geometry.Panel;
        var sideBar = geometry.SideBar;
        var editor = geometry.Editor;
        var activityBar = geometry.ActivityBar;
        var statusBar = geometry.StatusBar;
        var dock = geometry.Dock;
        var root = geometry.Root;

        // Panel 左缘靠活动栏（与侧栏同处 docking 内容区左缘），右缘贴 docking/窗口右边
        AssertClose(sideBar.X, panel.X);
        Assert.True(panel.X >= dock.X - Tolerance,
            $"面板左缘({panel.X})应在 docking 左缘({dock.X})或之后。");
        AssertClose(dock.Right, panel.Right);

        // 活动栏（48 DIP 竖栏）位置尺寸与旧布局一致，docking 紧贴其右侧
        AssertClose(ActivityBarWidth, activityBar.Width);
        AssertClose(0, activityBar.X);
        AssertClose(0, activityBar.Y);
        AssertClose(activityBar.Right, dock.X);

        // 状态栏占满底边整宽且保持在最下方
        AssertClose(0, statusBar.X);
        AssertClose(root.Width, statusBar.Width);
        AssertClose(root.Bottom, statusBar.Bottom);

        // 侧栏左缘仍在 docking 内容区左缘（≥ docking 左缘，容许既有空边缘条内缩），底边止于 Panel 上沿
        Assert.True(sideBar.X >= dock.X - Tolerance,
            $"侧栏左缘({sideBar.X})应在 docking 左缘({dock.X})或之后。");
        Assert.True(sideBar.Bottom <= panel.Top + Tolerance,
            $"侧栏底边({sideBar.Bottom})应止于面板上沿({panel.Top})之上。");

        // 编辑器区仍在侧栏右侧，底边同样止于 Panel 上沿
        Assert.True(editor.X >= sideBar.Right - Tolerance,
            $"编辑器区左缘({editor.X})应在侧栏右缘({sideBar.Right})或之后。");
        Assert.True(editor.Bottom <= panel.Top + Tolerance,
            $"编辑器底边({editor.Bottom})应止于面板上沿({panel.Top})之上。");
    }

    private readonly record struct DockLayoutGeometry(
        Rect Root,
        Rect Dock,
        Rect Panel,
        Rect SideBar,
        Rect Editor,
        Rect ActivityBar,
        Rect StatusBar);

    private static DockLayoutGeometry MeasureGeometry(UIElement root, DockingManager docking) => new(
        root.Bounds,
        docking.Bounds,
        FindGroup(root, DockEdge.Bottom).Bounds,
        FindGroup(root, DockEdge.Left).Bounds,
        FindEditorGroup(root).Bounds,
        FindActivityBar(root, docking).Bounds,
        FindStatusBar(root, docking).Bounds);

    [Fact]
    public void 旧布局文件_启动后几何符合新口径_触发写盘重载后仍符合()
    {
        using var _ = IsolateUserLayoutFiles();
        var legacyLayout = CreateLegacyLayoutJson();
        WriteLayoutFile(legacyLayout);

        var (_, root, docking) = BuildWorkbench();
        Layout(root);
        AssertPanelDockLayout(MeasureGeometry(root, docking));

        // 触发一次布局 Changed 让新顺序写盘，再用同一份 layout.json 重建，几何仍为新口径
        var (workbench, _, _) = BuildWorkbench();
        workbench.TogglePanel();
        workbench.TogglePanel();
        Layout(root);
        var savedLayout = ReadLayoutFile();
        WriteLayoutFile(savedLayout);

        var (_, rebuiltRoot, rebuiltDocking) = BuildWorkbench();
        Layout(rebuiltRoot);
        AssertPanelDockLayout(MeasureGeometry(rebuiltRoot, rebuiltDocking));
    }

    [Fact]
    public void 关闭再显示底部面板_侧栏自然铺满_恢复后几何符合新口径()
    {
        using var _ = IsolateUserLayoutFiles();
        var (workbench, root, docking) = BuildWorkbench();
        Layout(root);
        var baseline = MeasureGeometry(root, docking);

        workbench.TogglePanel();
        Layout(root);

        Assert.Null(FindGroupOrNull(root, DockEdge.Bottom));
        var sideBar = FindGroup(root, DockEdge.Left).Bounds;
        var editor = FindEditorGroup(root).Bounds;
        Assert.True(sideBar.Bottom > baseline.Panel.Top + Tolerance,
            $"面板隐藏后侧栏底边({sideBar.Bottom})应铺满到原面板上沿({baseline.Panel.Top})之下。");
        AssertClose(sideBar.Bottom, editor.Bottom);

        workbench.TogglePanel();
        Layout(root);
        AssertPanelDockLayout(MeasureGeometry(root, docking));
    }

    [Fact]
    public void 关闭再显示侧边栏_面板仍从内容区左缘横贯_恢复后几何符合新口径()
    {
        using var _ = IsolateUserLayoutFiles();
        var (workbench, root, docking) = BuildWorkbench();
        Layout(root);
        var baseline = MeasureGeometry(root, docking);

        workbench.ToggleSideBar();
        Layout(root);

        Assert.Null(FindGroupOrNull(root, DockEdge.Left));
        var panel = FindGroup(root, DockEdge.Bottom).Bounds;
        var editor = FindEditorGroup(root).Bounds;
        AssertClose(baseline.Panel.X, panel.X);
        AssertClose(docking.Bounds.Right, panel.Right);
        Assert.True(editor.X < baseline.Editor.X - Tolerance,
            $"侧边栏隐藏后编辑器左缘({editor.X})应左移到原侧栏位置({baseline.Editor.X})之前。");

        workbench.ToggleSideBar();
        Layout(root);
        AssertPanelDockLayout(MeasureGeometry(root, docking));
    }

    [Fact]
    public void 侧边栏自动隐藏后Pin回停靠_几何仍符合新口径()
    {
        using var _ = IsolateUserLayoutFiles();
        var (_, root, docking) = BuildWorkbench();
        Layout(root);
        var baseline = MeasureGeometry(root, docking);
        var sidePane = docking.Panes.Single(pane => pane.Component == "launch");

        sidePane.Unpin();
        Layout(root);
        Assert.Null(FindGroupOrNull(root, DockEdge.Left));
        var panelWhileUnpinned = FindGroup(root, DockEdge.Bottom).Bounds;
        AssertClose(baseline.Panel.X, panelWhileUnpinned.X);
        AssertClose(docking.Bounds.Right, panelWhileUnpinned.Right);

        sidePane.Pin();
        Layout(root);
        AssertPanelDockLayout(MeasureGeometry(root, docking));
    }

    [Fact]
    public void 面板自动隐藏后Pin回停靠_几何仍符合新口径()
    {
        using var _ = IsolateUserLayoutFiles();
        var (_, root, docking) = BuildWorkbench();
        Layout(root);
        var baseline = MeasureGeometry(root, docking);
        var panelPane = docking.Panes.Single(pane => pane.Component == "output");

        panelPane.Unpin();
        Layout(root);
        Assert.Null(FindGroupOrNull(root, DockEdge.Bottom));
        var sideBarWhileUnpinned = FindGroup(root, DockEdge.Left).Bounds;
        var editorWhileUnpinned = FindEditorGroup(root).Bounds;
        Assert.True(sideBarWhileUnpinned.Bottom > baseline.Panel.Top + Tolerance,
            $"面板自动隐藏后侧栏底边({sideBarWhileUnpinned.Bottom})应铺满到原面板上沿({baseline.Panel.Top})之下。");
        AssertClose(sideBarWhileUnpinned.Bottom, editorWhileUnpinned.Bottom);

        panelPane.Pin();
        Layout(root);
        AssertPanelDockLayout(MeasureGeometry(root, docking));
    }

    private static string CreateLegacyLayoutJson()
    {
        // 等价旧版本的停靠顺序：先 Left（rank 0）、后 Bottom（rank 1），且不经过 MewDockShell.Tune。
        var legacy = new DockingManager();
        legacy.AddToolPane("启动", new StackPanel(), DockEdge.Left, "launch");
        legacy.AddDocumentPane("启动项", new StackPanel(), "items");
        legacy.AddToolPane("输出", new StackPanel(), DockEdge.Bottom, "output");
        return legacy.SaveLayout();
    }

    private static void WriteLayoutFile(string json)
    {
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mew");
        Directory.CreateDirectory(appData);
        File.WriteAllText(Path.Combine(appData, "layout.json"), json);
    }

    private static string ReadLayoutFile()
    {
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mew");
        return File.ReadAllText(Path.Combine(appData, "layout.json"));
    }

    private static (WorkbenchType workbench, UIElement root, DockingManager docking) BuildWorkbench()
    {
        var workbench = new WorkbenchType()
            .ActivityBar(bar => bar.Item("launch", "启动", GlyphKind.Hamburger))
            .SideBar(side => side.View("launch", "启动", new StackPanel()))
            .EditorArea(editor => editor.Document("items", "启动项", new StackPanel()))
            .Panel(panel => panel.View("output", "输出", new StackPanel()))
            .StatusBar(status => status.Item("launch", "就绪"));

        var root = workbench.Build();
        var docking = FindByType(root, typeof(DockingManager)) as DockingManager
            ?? throw new InvalidOperationException("未找到 DockingManager。");
        return (workbench, root, docking);
    }

    private static readonly object GraphicsBackendGate = new();
    private static bool _graphicsBackendRegistered;

    /// <summary>
    /// 无头 Measure/Arrange 需要文本测量用的图形后端（不建窗口、不渲染）：
    /// Windows 注册 GDI 后端，类 Unix 注册 MewVG X11 后端（仅文本度量路径，不触碰显示连接）。
    /// 进程内只允许注册一次，静态守卫避免二次 Register 抛异常。
    /// </summary>
    private static void EnsureGraphicsBackend()
    {
        lock (GraphicsBackendGate)
        {
            if (_graphicsBackendRegistered)
            {
                return;
            }

            if (OperatingSystem.IsWindows())
            {
                GdiBackend.Register();
            }
            else
            {
                MewVGX11Backend.Register();
            }

            _graphicsBackendRegistered = true;
        }
    }

    private static void Layout(UIElement root)
    {
        EnsureGraphicsBackend();
        root.Measure(new Size(CanvasWidth, CanvasHeight));
        root.Arrange(new Rect(0, 0, CanvasWidth, CanvasHeight));
    }

    private static DockGroupView FindGroup(UIElement root, DockEdge edge)
    {
        var group = FindAllByType(root, typeof(DockGroupView))
            .Cast<DockGroupView>()
            .FirstOrDefault(view => !view.IsDocument && view.Group.Edge == edge);
        return group ?? throw new InvalidOperationException($"未找到停靠边缘为 {edge} 的工具组视图。");
    }

    private static DockGroupView? FindGroupOrNull(UIElement root, DockEdge edge) =>
        FindAllByType(root, typeof(DockGroupView))
            .Cast<DockGroupView>()
            .FirstOrDefault(view => !view.IsDocument && view.Group.Edge == edge);

    private static DockGroupView FindEditorGroup(UIElement root)
    {
        var group = FindAllByType(root, typeof(DockGroupView))
            .Cast<DockGroupView>()
            .FirstOrDefault(view => view.IsDocument);
        return group ?? throw new InvalidOperationException("未找到编辑器文档组视图。");
    }

    private static UIElement FindActivityBar(UIElement root, DockingManager docking)
    {
        var children = DirectChildren(root);
        return children.FirstOrDefault(child => !ReferenceEquals(child, docking)
            && child.Bounds.X == 0 && child.Bounds.Y == 0 && child.Bounds.Right <= docking.Bounds.X)
            ?? throw new InvalidOperationException($"未找到活动栏。root={root.GetType().Name} {root.Bounds} docking={docking.Bounds} children=[{string.Join("; ", children.Select(c => $"{c.GetType().Name}:{c.Bounds}"))}]");
    }

    private static UIElement FindStatusBar(UIElement root, DockingManager docking)
    {
        var children = DirectChildren(root);
        return children.FirstOrDefault(child => !ReferenceEquals(child, docking)
            && Math.Abs(child.Bounds.X) <= Tolerance
            && Math.Abs(child.Bounds.Width - root.Bounds.Width) <= Tolerance
            && Math.Abs(child.Bounds.Bottom - root.Bounds.Bottom) <= Tolerance)
            ?? throw new InvalidOperationException($"未找到状态栏。root={root.Bounds} children=[{string.Join("; ", children.Select(c => $"{c.GetType().Name}:{c.Bounds}"))}]");
    }

    private static List<UIElement> DirectChildren(UIElement root)
    {
        var children = new List<UIElement>();
        if (root is IVisualTreeHost host)
        {
            host.VisitChildren(child =>
            {
                if (child is UIElement uiElement)
                {
                    children.Add(uiElement);
                }
                return true;
            });
        }

        return children;
    }

    private static List<UIElement> FindAllByType(UIElement root, Type type)
    {
        var found = new List<UIElement>();
        Visit(root, element =>
        {
            if (type.IsInstanceOfType(element))
            {
                found.Add(element);
            }
        });
        return found;
    }

    private static UIElement? FindByType(UIElement root, Type type)
    {
        UIElement? found = null;
        Visit(root, element =>
        {
            if (found is null && type.IsInstanceOfType(element))
            {
                found = element;
            }
        });
        return found;
    }

    private static void Visit(UIElement element, Action<UIElement> visit)
    {
        visit(element);
        if (element is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                if (child is UIElement uiElement)
                {
                    Visit(uiElement, visit);
                }
            }
        }
        else if (element is IVisualTreeHost host)
        {
            host.VisitChildren(child =>
            {
                if (child is UIElement uiElement)
                {
                    Visit(uiElement, visit);
                }
                return true;
            });
        }
    }

    private static void AssertClose(double expected, double actual, double tolerance = Tolerance)
    {
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"期望 {expected}，实际 {actual}（容差 {tolerance}）。");
    }

    /// <summary>临时移走用户真实布局/呈现文件,保证用例在任意本机状态下可复现且不污染用户数据。</summary>
    private static IDisposable IsolateUserLayoutFiles()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mew");
        var layoutPath = Path.Combine(appData, "layout.json");
        var presentationPath = Path.Combine(appData, "presentation.json");
        var savedLayout = File.Exists(layoutPath) ? File.ReadAllBytes(layoutPath) : null;
        var savedPresentation = File.Exists(presentationPath) ? File.ReadAllBytes(presentationPath) : null;
        File.Delete(layoutPath);
        File.Delete(presentationPath);

        return new Disposable(() =>
        {
            if (savedLayout is not null)
            {
                Directory.CreateDirectory(appData);
                File.WriteAllBytes(layoutPath, savedLayout);
            }
            else
            {
                File.Delete(layoutPath);
            }

            if (savedPresentation is not null)
            {
                Directory.CreateDirectory(appData);
                File.WriteAllBytes(presentationPath, savedPresentation);
            }
            else
            {
                File.Delete(presentationPath);
            }
        });
    }

    private sealed class Disposable(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}
