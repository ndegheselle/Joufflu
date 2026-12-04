using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Joufflu.FileExplorer.Controls;
using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>The menu of a zip stacks "Extract here" on the built-in file menu.</summary>
[Apartment(ApartmentState.STA)]
public class ArchiveMenuTests
{
    private string _folder = null!;
    private Window _window = null!;
    private ExplorerList _list = null!;

    [SetUp]
    public void Show()
    {
        if (Application.Current == null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        _folder = Path.Combine(Path.GetTempPath(), "Joufflu.FileExplorer.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);

        _list = new ExplorerList();
        _window = new Window { Left = -10000, ShowActivated = false, ShowInTaskbar = false, Content = _list };
        _window.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    [TearDown]
    public void Close()
    {
        _window.Close();
        Directory.Delete(_folder, recursive: true);
    }

    private FileInfo CreateFile(string name)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllText(path, "");
        return new FileInfo(path);
    }

    /// <summary>Ids of the items, "-" for a separator.</summary>
    private static string[] Ids(ContextMenu menu)
        => [.. menu.Items.Cast<object>().Select(item => item is MenuItem menuItem ? ExplorerMenu.GetId(menuItem) ?? "" : "-")];

    [Test]
    public void The_menu_of_an_archive_adds_extract_after_open_with()
    {
        var archive = new FileSystemArchive(CreateFile("a.zip"), null);

        string[] ids = Ids(_list.BuildMenu([archive], MenuScope.Single));

        Assert.That(ids[Array.IndexOf(ids, ExplorerMenuItems.OpenWith) + 1], Is.EqualTo(ExplorerMenuItems.Extract));
        Assert.That(ids, Does.Contain(ExplorerMenuItems.Delete));
    }

    [Test]
    public void The_menu_of_a_plain_file_has_no_extract()
    {
        var file = new FileSystemFile(CreateFile("a.txt"), null);

        string[] ids = Ids(_list.BuildMenu([file], MenuScope.Single));

        Assert.That(ids, Does.Not.Contain(ExplorerMenuItems.Extract));
    }

    [Test]
    public void A_read_only_menu_has_no_extract()
    {
        var archive = new FileSystemArchive(CreateFile("a.zip"), null);
        ContextMenu menu = _list.BuildMenu([archive], MenuScope.Single);
        var context = new ExplorerMenuContext(null, new RelayCommand<IExplorerNode?>(_ => { }), [archive], isReadOnly: true);

        context.RemoveChangingItems(menu.Items);

        Assert.That(Ids(menu), Does.Not.Contain(ExplorerMenuItems.Extract));
    }
}
