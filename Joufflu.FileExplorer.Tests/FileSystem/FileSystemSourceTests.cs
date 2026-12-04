using System.IO;
using System.IO.Compression;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.FileSystem;

/// <summary>
/// Opening directories of a real, temporary directory : the disk is fast enough here to be used as it is.
/// </summary>
public class FileSystemSourceTests
{
    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "Joufflu.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "Sub"));
        File.WriteAllText(Path.Combine(_root, "a.txt"), "a");
        File.WriteAllText(Path.Combine(_root, "Sub", "b.txt"), "b");
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_root, recursive: true);

    private static IEnumerable<string> Names(IExplorerDirectory directory)
        => directory.Children.Select(child => child.Name).Order();

    private static IExplorerDirectory Child(IExplorerDirectory directory, string name)
        => directory.Children.OfType<IExplorerDirectory>().Single(child => child.Name == name);

    [Test]
    public async Task Opening_shows_the_directory_and_its_sub_directories_and_makes_it_current()
    {
        var source = new FileSystemSource(_root, toasts: null);

        await source.Open();

        Assert.That(source.Current, Is.SameAs(source.Root));
        Assert.That(Names(source.Root!), Is.EqualTo(new[] { "a.txt", "Sub" }));
        Assert.That(Names(Child(source.Root!, "Sub")), Is.EqualTo(new[] { "b.txt" }));
    }

    [Test]
    public async Task Opening_a_directory_that_cannot_be_read_keeps_the_current_one()
    {
        var source = new FileSystemSource(_root, toasts: null);
        await source.Open();
        var missing = new FileSystemDirectory(new DirectoryInfo(Path.Combine(_root, "Missing")), source.Root);

        await source.Open(missing);

        Assert.That(source.Current, Is.SameAs(source.Root));
    }

    [Test]
    public async Task Opening_again_keeps_the_nodes_still_on_the_disk()
    {
        var source = new FileSystemSource(_root, toasts: null);
        await source.Open();
        IExplorerDirectory sub = Child(source.Root!, "Sub");
        File.WriteAllText(Path.Combine(_root, "c.txt"), "c");

        await source.Open(source.Root!);

        Assert.That(Child(source.Root!, "Sub"), Is.SameAs(sub));
        Assert.That(Names(source.Root!), Is.EqualTo(new[] { "a.txt", "c.txt", "Sub" }));
    }

    [Test]
    public async Task An_override_of_ApplyDirectory_sees_every_directory_read()
    {
        var source = new RecordingSource(_root);

        await source.Open();

        Assert.That(source.Applied, Is.EquivalentTo(new[] { _root, Path.Combine(_root, "Sub") }));
    }

    /// <summary>A zip holding <c>inside.txt</c>, in the root.</summary>
    private string CreateZip(string name)
    {
        string content = Path.Combine(_root, "zip-content-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(content);
        File.WriteAllText(Path.Combine(content, "inside.txt"), "inside");
        string path = Path.Combine(_root, name);
        ZipFile.CreateFromDirectory(content, path);
        Directory.Delete(content, recursive: true);
        return path;
    }

    private static FileSystemArchive Archive(IExplorerDirectory directory, string name)
        => directory.Children.OfType<FileSystemArchive>().Single(child => child.Name == name);

    [Test]
    public async Task A_zip_is_read_as_an_archive()
    {
        CreateZip("Report.ZIP");
        var source = new FileSystemSource(_root, toasts: null);

        await source.Open();

        Assert.That(source.Root!.Children.Single(child => child.Name == "Report.ZIP"), Is.TypeOf<FileSystemArchive>());
        Assert.That(source.Root!.Children.Single(child => child.Name == "a.txt"), Is.TypeOf<FileSystemFile>());
    }

    [Test]
    public async Task Extracting_creates_a_folder_named_after_the_archive()
    {
        CreateZip("Report.zip");
        var source = new FileSystemSource(_root, toasts: null);
        await source.Open();

        await source.Extract(Archive(source.Root!, "Report.zip"));

        Assert.That(File.ReadAllText(Path.Combine(_root, "Report", "inside.txt")), Is.EqualTo("inside"));
        Assert.That(Names(source.Root!), Does.Contain("Report"));
    }

    [Test]
    public async Task Extracting_numbers_the_folder_when_its_name_is_taken()
    {
        CreateZip("Sub.zip");
        var source = new FileSystemSource(_root, toasts: null);
        await source.Open();

        await source.Extract(Archive(source.Root!, "Sub.zip"));

        Assert.That(File.Exists(Path.Combine(_root, "Sub (2)", "inside.txt")), Is.True);
        Assert.That(File.Exists(Path.Combine(_root, "Sub", "inside.txt")), Is.False);
    }

    [Test]
    public async Task A_corrupt_archive_leaves_no_folder()
    {
        File.WriteAllText(Path.Combine(_root, "Broken.zip"), "not a zip");
        var source = new FileSystemSource(_root, toasts: null);
        await source.Open();

        await source.Extract(Archive(source.Root!, "Broken.zip"));

        Assert.That(Directory.Exists(Path.Combine(_root, "Broken")), Is.False);
    }

    private sealed class RecordingSource(string root) : FileSystemSource(root, toasts: null)
    {
        public List<string> Applied { get; } = [];

        protected override void ApplyDirectory(IExplorerDirectory directory, DirectoryRead read)
        {
            base.ApplyDirectory(directory, read);
            Applied.Add(directory.Path);
        }
    }
}
