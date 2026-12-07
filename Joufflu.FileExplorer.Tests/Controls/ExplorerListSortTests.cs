using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Joufflu.Assets.Fonts;
using Joufflu.FileExplorer.Controls;
using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>Sorting a list by clicking the headers of its columns.</summary>
[Apartment(ApartmentState.STA)]
public class ExplorerListSortTests
{
    private const string NotSortable = "Not sortable";

    private string _root = null!;
    private FileSystemSource _source = null!;
    private Window _window = null!;
    private ExplorerList _list = null!;

    [OneTimeSetUp]
    public void StartApplication()
    {
        if (Application.Current == null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    }

    [SetUp]
    public async Task Show()
    {
        _root = Path.Combine(Path.GetTempPath(), "Joufflu.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "Sub"));
        File.WriteAllText(Path.Combine(_root, "a.txt"), new string('a', 300));
        File.WriteAllText(Path.Combine(_root, "b.txt"), "b");
        File.WriteAllText(Path.Combine(_root, "Sub", "c.txt"), "c");
        _source = new FileSystemSource(_root, toasts: null);
        await _source.Open();

        _list = new ExplorerList { Source = _source };
        _list.ExtraColumns.Add(new GridViewColumn { Header = NotSortable });
        _window = new Window
        {
            Width = 600,
            Height = 400,
            Left = -10000,
            ShowActivated = false,
            ShowInTaskbar = false,
            Content = _list
        };
        _window.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    [TearDown]
    public void Close()
    {
        _window.Close();
        Directory.Delete(_root, recursive: true);
    }

    private IEnumerable<string> Names => _list.View!.Cast<IExplorerNode>().Select(node => node.Name);

    private IEnumerable<GridViewColumnHeader> Headers
        => Descendants(_list).OfType<GridViewColumnHeader>().Where(header => header.Column != null);

    private GridViewColumn Column(string member)
        => Headers.Select(header => header.Column).First(column => ExplorerColumn.GetSortMember(column) == member);

    /// <summary>A click on the header of <paramref name="column"/>.</summary>
    private void Click(GridViewColumn column)
    {
        GridViewColumnHeader header = Headers.Single(item => item.Column == column);
        header.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, header));
    }

    /// <summary>The arrow in the header of <paramref name="column"/>.</summary>
    private FontIcon Arrow(GridViewColumn column)
    {
        GridViewColumnHeader header = Headers.Single(item => item.Column == column);
        return Descendants(header).OfType<FontIcon>().Single(icon => icon.Name == "SortArrow");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (DependencyObject descendant in Descendants(child))
                yield return descendant;
        }
    }

    [Test]
    public void Clicking_a_header_sorts_by_its_column()
    {
        Click(Column("Size"));

        Assert.That(Names, Is.EqualTo(new[] { "Sub", "b.txt", "a.txt" }));
        Assert.That(_list.SortMember, Is.EqualTo("Size"));
        Assert.That(ExplorerColumn.GetSortDirection(Column("Size")), Is.EqualTo(ListSortDirection.Ascending));
        Assert.That(ExplorerColumn.GetSortDirection(Column("Name")), Is.Null);
    }

    [Test]
    public void Clicking_the_sorted_header_reverses_the_order()
    {
        Click(Column("Name"));

        Assert.That(Names, Is.EqualTo(new[] { "b.txt", "a.txt", "Sub" }));
        Assert.That(_list.SortDirection, Is.EqualTo(ListSortDirection.Descending));
    }

    [Test]
    public void The_sorted_column_shows_an_arrow()
    {
        Assert.That(Arrow(Column("Name")).Visibility, Is.EqualTo(Visibility.Visible));
        Assert.That(Arrow(Column("Name")).Text, Is.EqualTo(LucideFontIcons.ChevronUp));
        Assert.That(Arrow(Column("Size")).Visibility, Is.EqualTo(Visibility.Collapsed));
    }

    [Test]
    public void The_arrow_points_down_when_the_order_is_reversed()
    {
        Click(Column("Name"));
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        Assert.That(Arrow(Column("Name")).Text, Is.EqualTo(LucideFontIcons.ChevronDown));
    }

    [Test]
    public void The_arrow_moves_to_the_column_sorted_on()
    {
        Click(Column("Size"));
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        Assert.That(Arrow(Column("Size")).Visibility, Is.EqualTo(Visibility.Visible));
        Assert.That(Arrow(Column("Name")).Visibility, Is.EqualTo(Visibility.Collapsed));
    }

    [Test]
    public void A_column_without_sort_member_does_not_sort()
    {
        Click(Headers.Single(header => Equals(header.Column.Header, NotSortable)).Column);

        Assert.That(_list.SortMember, Is.EqualTo("Name"));
        Assert.That(Names, Is.EqualTo(new[] { "Sub", "a.txt", "b.txt" }));
    }

    [Test]
    public async Task Sort_is_kept_when_opening_another_folder()
    {
        Click(Column("Name"));

        await _source.Open(_source.Root!.Children.OfType<IExplorerDirectory>().Single());
        await _source.Open(_source.Root!);

        Assert.That(Names, Is.EqualTo(new[] { "b.txt", "a.txt", "Sub" }));
    }
}
