using System.IO;
using CommunityToolkit.Mvvm.Input;
using Joufflu.Feedback;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.Samples.Views.FileExplorer;

/// <summary>A file of the disk with a menu of its own, stacked on the built-in file menu.</summary>
public class NamedFile(FileInfo file, IExplorerDirectory? parent) : FileSystemFile(file, parent);

/// <summary>
/// The disk, its files read as <see cref="NamedFile"/>. Holds the command of their menu : the items of a menu are bound
/// to its context (<c>Node</c>, <c>Source</c>), not to the view model of the page.
/// </summary>
public class NamedFilesSource : FileSystemSource
{
    public NamedFilesSource(string root, IToastService toasts) : base(root, toasts)
    {
        ShowNameCommand = new RelayCommand<IExplorerNode?>(node => toasts.Info(node?.Name ?? ""));
    }

    /// <summary>Shows the name of a node in a toast.</summary>
    public IRelayCommand<IExplorerNode?> ShowNameCommand { get; }

    protected override IExplorerNode CreateNode(FileSystemInfo entry, IExplorerDirectory? parent)
        // Zips are left to the base, which reads them as FileSystemArchive : they keep "Extract here".
        => entry is FileInfo file && !FileSystemArchive.IsArchive(file) ? new NamedFile(file, parent) : base.CreateNode(entry, parent);
}
