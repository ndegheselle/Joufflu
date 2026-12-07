using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Joufflu.FileExplorer.Controls;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>Tab while renaming validates the name and goes on with the next node, as in the Windows explorer.</summary>
[Apartment(ApartmentState.STA)]
public class RenameTabTests
{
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
        Directory.CreateDirectory(_root);
        foreach (string name in new[] { "a.txt", "b.txt", "c.txt" })
            File.WriteAllText(Path.Combine(_root, name), name);
        _source = new FileSystemSource(_root, toasts: null);
        await _source.Open();

        _list = new ExplorerList { Source = _source };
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
        Idle();
    }

    [TearDown]
    public void Close()
    {
        _window.Close();
        Directory.Delete(_root, recursive: true);
    }

    private static void Idle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private IExplorerNode Node(string name) => _source.Current!.Children.Single(node => node.Name == name);

    /// <summary>Starts renaming <paramref name="name"/> and returns the box its name is edited in.</summary>
    private TextBox BeginRename(string name)
    {
        _list.BeginRenameCommand.Execute(Node(name));
        Idle();
        return RenameBox();
    }

    private TextBox RenameBox() => Descendants(_list).OfType<TextBox>().Single();

    /// <summary>Types <paramref name="text"/> in place of the name, then presses Tab.</summary>
    private void TypeThenTab(TextBox box, string text)
    {
        box.Text = text;
        box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(box), 0, Key.Tab)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        });
        Idle();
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
    public void Tab_validates_the_typed_name()
    {
        TypeThenTab(BeginRename("a.txt"), "renamed.txt");

        Assert.That(File.Exists(Path.Combine(_root, "renamed.txt")), Is.True);
        Assert.That(File.Exists(Path.Combine(_root, "a.txt")), Is.False);
    }

    [Test]
    public void Tab_goes_on_renaming_the_next_node()
    {
        TypeThenTab(BeginRename("a.txt"), "renamed.txt");

        Assert.That(_list.RenamedNode, Is.SameAs(Node("b.txt")));
        Assert.That(RenameBox().Text, Is.EqualTo("b.txt"));
    }

    [Test]
    public void Tab_selects_the_next_node()
    {
        TypeThenTab(BeginRename("a.txt"), "a.txt");

        Assert.That(_list.SelectedNodes, Is.EqualTo(new[] { Node("b.txt") }));
    }

    [Test]
    public void Tab_on_the_last_node_only_validates()
    {
        TypeThenTab(BeginRename("c.txt"), "z.txt");

        Assert.That(File.Exists(Path.Combine(_root, "z.txt")), Is.True);
        Assert.That(_list.RenamedNode, Is.Null);
    }
}
