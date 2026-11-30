using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Joufflu.FileExplorer.Controls;
using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>A file of the disk with a menu of its own, stacked on the built-in file menu.</summary>
public class ReportFile(FileInfo file, IExplorerDirectory? parent) : FileSystemFile(file, parent);

/// <summary>A file that isn't one of the disk : no built-in menu to inherit.</summary>
public class PlainFile : IExplorerFile
{
    public string Path { get; set; } = "";
    public string Name => System.IO.Path.GetFileName(Path);
    public DateTime ModifiedAt => DateTime.MinValue;
    public IExplorerDirectory? Parent => null;
    public long Size => 0;
}

/// <summary>
/// The menu of a node stacks the templates of its types, from the most generic to the most specific.
/// </summary>
[Apartment(ApartmentState.STA)]
public class MenuStackingTests
{
    private string _folder = null!;
    private ReportFile _report = null!;
    private Window _window = null!;
    private ExplorerList _list = null!;

    [SetUp]
    public void Show()
    {
        if (Application.Current == null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Joufflu.FileExplorer.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        string path = System.IO.Path.Combine(_folder, "report.pdf");
        File.WriteAllText(path, "");
        _report = new ReportFile(new FileInfo(path), null);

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

    [Test]
    public void The_types_go_from_the_most_generic_to_the_most_specific()
    {
        IReadOnlyList<Type> types = ExplorerMenu.GetMenuTypes([_report]);

        Assert.That(types, Is.EqualTo(new[]
        {
            typeof(object), typeof(IExplorerNode), typeof(IExplorerFile), typeof(FileSystemFile), typeof(ReportFile)
        }));
    }

    [Test]
    public void Several_nodes_only_keep_the_types_they_share()
    {
        var directory = new FileSystemDirectory(new DirectoryInfo(_folder), null);

        IReadOnlyList<Type> types = ExplorerMenu.GetMenuTypes([_report, directory]);

        Assert.That(types, Is.EqualTo(new[] { typeof(object), typeof(IExplorerNode) }));
    }

    [Test]
    public void A_derived_file_keeps_the_built_in_items_and_places_its_own()
    {
        AddMenu(typeof(ReportFile), """<MenuItem Header="Send" base:ExplorerMenu.Id="Send" base:ExplorerMenu.Placement="After" base:ExplorerMenu.Anchor="OpenWith" />""");

        string[] ids = Ids(_list.BuildMenu([_report], MenuScope.Single));

        Assert.That(ids, Does.Contain(ExplorerMenuItems.Delete));
        Assert.That(ids[Array.IndexOf(ids, ExplorerMenuItems.OpenWith) + 1], Is.EqualTo("Send"));
    }

    [Test]
    public void Items_without_placement_are_added_at_the_end_after_a_separator()
    {
        AddMenu(typeof(ReportFile), """<MenuItem Header="Send" base:ExplorerMenu.Id="Send" />""");

        string[] ids = Ids(_list.BuildMenu([_report], MenuScope.Single));

        Assert.That(ids[^2..], Is.EqualTo(new[] { "-", "Send" }));
    }

    [Test]
    public void A_replacing_menu_leaves_the_built_in_items_out()
    {
        AddMenu(typeof(ReportFile), """<MenuItem Header="Send" base:ExplorerMenu.Id="Send" />""", "Replace");

        string[] ids = Ids(_list.BuildMenu([_report], MenuScope.Single));

        Assert.That(ids, Is.EqualTo(new[] { "Send" }));
    }

    [Test]
    public void A_file_of_its_own_starts_from_an_empty_menu()
    {
        ContextMenu menu = _list.BuildMenu([new PlainFile { Path = @"C:\a.txt" }], MenuScope.Single);

        Assert.That(menu.Items, Is.Empty);
    }

    /// <summary>A menu template keyed on <paramref name="type"/>, in the resources of the list.</summary>
    private void AddMenu(Type type, string items, string mode = "Extend")
    {
        string xaml = $"""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          xmlns:base="clr-namespace:Joufflu.FileExplorer.Controls.Base;assembly=Joufflu.FileExplorer">
                <ContextMenu base:ExplorerMenu.Mode="{mode}">{items}</ContextMenu>
            </DataTemplate>
            """;
        _list.Resources[new ContextMenuTemplateKey(type) { Scope = MenuScope.Single }] = (DataTemplate)XamlReader.Parse(xaml);
    }

    /// <summary>Ids of the items, "-" for a separator.</summary>
    private static string[] Ids(ContextMenu menu)
        => [.. menu.Items.Cast<object>().Select(item => item is MenuItem menuItem ? ExplorerMenu.GetId(menuItem) ?? "" : "-")];
}
