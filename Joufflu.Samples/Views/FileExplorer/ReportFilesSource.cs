using System.IO;
using CommunityToolkit.Mvvm.Input;
using Joufflu.Feedback;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.Samples.Views.FileExplorer;

/// <summary>A PDF of the disk with a menu of its own, stacked on the built-in file menu.</summary>
public class ReportFile(FileInfo file, IExplorerDirectory? parent) : FileSystemFile(file, parent);

/// <summary>
/// The disk, its PDFs read as <see cref="ReportFile"/>. Holds the command of their menu : the items of a menu are bound
/// to its context (<c>Node</c>, <c>Source</c>), not to the view model of the page.
/// </summary>
public class ReportFilesSource : FileSystemSource
{
    public ReportFilesSource(string root, IToastService toasts) : base(root, toasts)
    {
        SendCommand = new RelayCommand<IExplorerNode?>(node => toasts.Info($"{node?.Name} would be sent by mail."));
    }

    /// <summary>Sends a report by mail : a toast in the gallery.</summary>
    public IRelayCommand<IExplorerNode?> SendCommand { get; }

    protected override IExplorerNode CreateNode(FileSystemInfo entry, IExplorerDirectory? parent)
        => entry is FileInfo file && file.Extension == ".pdf" ? new ReportFile(file, parent) : base.CreateNode(entry, parent);
}
