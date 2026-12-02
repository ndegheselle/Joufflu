using System.IO;
using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>
/// Going back and forward through the directories a source opened, on a real temporary directory.
/// </summary>
public class ExplorerHistoryTests
{
    private string _root = null!;
    private FileSystemSource _source = null!;
    private ExplorerHistory _history = null!;

    [SetUp]
    public async Task SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "Joufflu.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "A"));
        Directory.CreateDirectory(Path.Combine(_root, "B"));
        _source = new FileSystemSource(_root, toasts: null);
        _history = ExplorerHistory.For(_source);
        await _source.Open();
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_root, recursive: true);

    private IExplorerDirectory Child(string name)
        => _source.Root!.Children.OfType<IExplorerDirectory>().Single(child => child.Name == name);

    private string? CurrentName => _source.Current == _source.Root ? "root" : _source.Current?.Name;

    [Test]
    public async Task Back_reopens_the_previous_directory()
    {
        await _source.Open(Child("A"));
        await _source.Open(Child("B"));

        await _history.Back();

        Assert.That(CurrentName, Is.EqualTo("A"));
        Assert.That(_history.CanGoBack, Is.True);
        Assert.That(_history.CanGoForward, Is.True);
    }

    [Test]
    public async Task Forward_reopens_the_directory_left_by_back()
    {
        await _source.Open(Child("A"));
        await _history.Back();

        await _history.Forward();

        Assert.That(CurrentName, Is.EqualTo("A"));
        Assert.That(_history.CanGoForward, Is.False);
    }

    [Test]
    public async Task Opening_a_directory_after_back_clears_forward()
    {
        await _source.Open(Child("A"));
        await _history.Back();

        await _source.Open(Child("B"));

        Assert.That(_history.CanGoForward, Is.False);
        await _history.Back();
        Assert.That(CurrentName, Is.EqualTo("root"));
    }

    [Test]
    public async Task Reopening_the_current_directory_is_not_recorded()
    {
        await _source.Open(Child("A"));
        await _source.Open(Child("A"));

        await _history.Back();

        Assert.That(CurrentName, Is.EqualTo("root"));
    }

    [Test]
    public async Task Back_skips_a_directory_no_longer_shown()
    {
        await _source.Open(Child("A"));
        await _source.Open(Child("B"));
        Directory.Delete(Path.Combine(_root, "A"));
        // Reloading the root drops the node of A.
        await _source.Open(_source.Root!);

        // History : root, A, B, root → back to B, then A is skipped on the way to the first root.
        await _history.Back();
        await _history.Back();

        Assert.That(CurrentName, Is.EqualTo("root"));
        Assert.That(_history.CanGoBack, Is.False);
    }

    [Test]
    public async Task A_directory_that_cannot_be_opened_keeps_the_position()
    {
        await _source.Open(Child("A"));
        // Still shown, but gone from the disk : the source can't read it.
        Directory.Delete(Path.Combine(_root, "A"));
        await _source.Open(Child("B"));

        await _history.Back();

        Assert.That(CurrentName, Is.EqualTo("B"));
        Assert.That(_history.CanGoForward, Is.False);
    }
}
