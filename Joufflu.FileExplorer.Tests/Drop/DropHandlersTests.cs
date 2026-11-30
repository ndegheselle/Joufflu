using System.IO;
using System.Text;
using System.Windows;
using Joufflu.FileExplorer.Drop;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Drop;

/// <summary>What the built-in drop handlers take, and how the virtual files of Outlook or a zip are written.</summary>
[Apartment(ApartmentState.STA)]
public class DropHandlersTests
{
    private string _folder = null!;
    private IExplorerDirectory _target = null!;
    private IExplorerSource _source = null!;

    [SetUp]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "Joufflu.FileExplorer.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _target = new FileSystemDirectory(new DirectoryInfo(_folder), null);
        _source = new FileSystemSource(_folder, null);
    }

    [TearDown]
    public void DeleteFolder() => Directory.Delete(_folder, recursive: true);

    [Test]
    public void Files_already_in_the_target_are_not_dropped_again()
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { Path.Combine(_folder, "report.pdf") });

        Assert.That(new FileDropHandler().CanDrop(Drop(data)), Is.False);
    }

    [Test]
    public void Files_from_another_drive_are_copied_by_default()
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { @"Z:\Elsewhere\report.pdf" });

        Assert.That(new FileDropHandler().GetDefaultEffect(Drop(data)), Is.EqualTo(DragDropEffects.Copy));
    }

    [Test]
    public void Virtual_files_can_only_be_copied()
    {
        var data = new DataObject();
        data.SetData(VirtualFiles.DescriptorFormat, Descriptor("mail.msg"));
        data.SetData(VirtualFiles.ContentsFormat, new MemoryStream([1, 2, 3]));
        var handler = new VirtualFilesDropHandler();

        Assert.That(handler.CanDrop(Drop(data)), Is.True);
        Assert.That(handler.GetEffects(Drop(data)), Is.EqualTo(DragDropEffects.Copy));
    }

    [Test]
    public void The_descriptor_lists_the_names_and_directories()
    {
        byte[] bytes = Descriptor("Archive", @"Archive\notes.txt").ToArray();
        // The directory flag of the first record.
        BitConverter.GetBytes(0x4).CopyTo(bytes, 4);
        BitConverter.GetBytes(0x10).CopyTo(bytes, 4 + 36);

        var files = VirtualFiles.ParseDescriptors(bytes, isUnicode: true);

        Assert.That(files.Select(file => (file.Name, file.IsDirectory)),
            Is.EqualTo(new[] { ("Archive", true), (@"Archive\notes.txt", false) }));
    }

    [Test]
    public void A_name_cannot_climb_out_of_the_target()
    {
        Assert.That(VirtualFiles.SafeRelativePath(@"..\..\Windows\evil.exe"), Is.EqualTo(@"Windows\evil.exe"));
    }

    [Test]
    public void Characters_refused_by_windows_are_replaced()
    {
        Assert.That(VirtualFiles.SafeRelativePath("Re: report?.msg"), Is.EqualTo("Re_ report_.msg"));
    }

    [Test]
    public void A_name_already_taken_gets_a_number()
    {
        string name = VirtualFiles.UniqueName("report.pdf", candidate => candidate == "report.pdf");

        Assert.That(name, Is.EqualTo("report (2).pdf"));
    }

    [Test]
    public void The_virtual_files_are_written_with_their_contents()
    {
        var data = new DataObject();
        data.SetData(VirtualFiles.DescriptorFormat, Descriptor("mail.msg"));
        data.SetData(VirtualFiles.ContentsFormat, new MemoryStream([1, 2, 3]));
        string extracted = Path.Combine(_folder, "extracted");

        IReadOnlyList<string> paths = VirtualFiles.Extract(data, extracted);

        Assert.That(paths, Is.EqualTo(new[] { Path.Combine(extracted, "mail.msg") }));
        Assert.That(File.ReadAllBytes(paths[0]), Is.EqualTo(new byte[] { 1, 2, 3 }));
    }

    private ExplorerDrop Drop(IDataObject data) => new(data, _target, _source, DragDropEffects.None);

    /// <summary>A FILEGROUPDESCRIPTORW of plain files with these names.</summary>
    private static MemoryStream Descriptor(params string[] names)
    {
        const int recordSize = 72 + 260 * 2;
        byte[] bytes = new byte[4 + names.Length * recordSize];
        BitConverter.GetBytes(names.Length).CopyTo(bytes, 0);
        for (int index = 0; index < names.Length; index++)
            Encoding.Unicode.GetBytes(names[index]).CopyTo(bytes, 4 + index * recordSize + 72);

        return new MemoryStream(bytes);
    }
}
