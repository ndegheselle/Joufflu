using System.Windows;
using System.Windows.Threading;
using Joufflu.FileExplorer.Controls;
using Joufflu.Helpers;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>A read only <see cref="Explorer"/> makes the tree and the list of its template read only too.</summary>
[Apartment(ApartmentState.STA)]
public class ReadOnlyExplorerTests
{
    private Window _window = null!;
    private Explorer _explorer = null!;

    [OneTimeSetUp]
    public void StartApplication()
    {
        if (Application.Current == null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    }

    [SetUp]
    public void Show()
    {
        _explorer = new Explorer { IsReadOnly = true };
        _window = new Window
        {
            Width = 600,
            Height = 400,
            Left = -10000,
            ShowActivated = false,
            ShowInTaskbar = false,
            Content = _explorer
        };
        _window.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    [TearDown]
    public void Close() => _window.Close();

    [Test]
    public void The_list_of_a_read_only_explorer_is_read_only()
    {
        var list = (ExplorerList)_explorer.Template.FindName("PART_List", _explorer);

        Assert.That(list.IsReadOnly, Is.True);
    }

    [Test]
    public void The_tree_of_a_read_only_explorer_is_read_only()
    {
        var tree = (ExplorerTree)_explorer.Template.FindName("PART_Tree", _explorer);

        Assert.That(tree.IsReadOnly, Is.True);
    }
}
