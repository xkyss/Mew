using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Mew.Workbench;
using Xunit;

namespace Mew.Host.Tests;

/// <summary>
/// 标题栏菜单命令作用域回归（MewUI 0.23 MenuBar 回归 workaround）：
/// MenuBar 重新获得焦点时会把上一个焦点元素（_focusReturn）当作 ContextMenu 的命令目标；
/// 命令注册在窗口作用域时，解析链仍会回退到 Window.Commands，子项保持可执行。
/// </summary>
public class TitleBarBuilderTests
{
    [Fact]
    public async Task TitleBar_命令挂窗口作用域_错误焦点目标下View菜单项仍可执行()
    {
        var workbench = new Workbench.Workbench();
        var window = new Window();
        var scope = TitleBarBuilder.TitleBarCommandScope(window);

        Assert.Same(window.Commands, scope);

        var menu = TitleBarBuilder.BuildViewMenu(workbench, scope);
        var panelItem = Assert.IsType<MenuItem>(menu.Items[1]);
        var command = Assert.IsType<Command>(panelItem.Command);
        var wrongTarget = CommandTarget.From(new Button().Content("上一个焦点元素"));

        Assert.True(window.CommandRouter.CanExecute(command, wrongTarget));

        var executed = await window.CommandRouter.ExecuteAsync(command, wrongTarget);

        Assert.True(executed);
        Assert.False(workbench.IsPanelVisible);
    }
}
