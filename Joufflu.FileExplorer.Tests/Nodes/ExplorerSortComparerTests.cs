using System.Collections.ObjectModel;
using System.ComponentModel;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Nodes;

/// <summary>The order of the nodes of a list sorted on a column.</summary>
public class ExplorerSortComparerTests
{
    private sealed class File(string name, long size, string? author = null) : IExplorerFile
    {
        public string Path { get; set; } = name;
        public string Name { get; } = name;
        public DateTime ModifiedAt { get; } = DateTime.MinValue;
        public IExplorerDirectory? Parent => null;
        public long Size { get; } = size;
        public string? Author { get; } = author;
    }

    private sealed class Folder(string name) : IExplorerDirectory
    {
        public string Path { get; set; } = name;
        public string Name { get; } = name;
        public DateTime ModifiedAt { get; } = DateTime.MinValue;
        public IExplorerDirectory? Parent => null;
        public ObservableCollection<IExplorerNode> Children { get; } = [];
        public IReadOnlyList<IExplorerDirectory> DirectoryTree => [this];
    }

    private static IEnumerable<string> Sort(string member, ListSortDirection direction, params IExplorerNode[] nodes)
        => nodes.Order(new ExplorerSortComparer(member, direction)).Select(node => node.Name);

    [Test]
    public void Sorts_by_size_with_directories_first()
    {
        IEnumerable<string> names = Sort("Size", ListSortDirection.Ascending,
            new File("big", 300), new Folder("folder"), new File("small", 10));

        Assert.That(names, Is.EqualTo(new[] { "folder", "small", "big" }));
    }

    [Test]
    public void Descending_reverses_directories_and_files()
    {
        IEnumerable<string> names = Sort("Size", ListSortDirection.Descending,
            new File("big", 300), new Folder("folder"), new File("small", 10));

        Assert.That(names, Is.EqualTo(new[] { "big", "small", "folder" }));
    }

    [Test]
    public void Equal_values_are_ordered_by_name()
    {
        IEnumerable<string> names = Sort("Size", ListSortDirection.Ascending,
            new File("b", 10), new File("a", 10));

        Assert.That(names, Is.EqualTo(new[] { "a", "b" }));
    }

    [Test]
    public void Nodes_without_the_member_sort_last()
    {
        IEnumerable<string> names = Sort("Author", ListSortDirection.Ascending,
            new File("none", 1), new File("zed", 1, "Zed"), new File("ann", 1, "Ann"));

        Assert.That(names, Is.EqualTo(new[] { "ann", "zed", "none" }));
    }

    [Test]
    public void Name_sort_is_natural()
    {
        IEnumerable<string> names = Sort("Name", ListSortDirection.Ascending,
            new File("file10", 1), new File("file2", 1));

        Assert.That(names, Is.EqualTo(new[] { "file2", "file10" }));
    }
}
