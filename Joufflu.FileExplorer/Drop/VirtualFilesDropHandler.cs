using System.IO;
using System.Windows;

namespace Joufflu.FileExplorer.Drop;

/// <summary>
/// Files dropped without existing on the disk (Outlook attachments and mails, files inside a zip), see
/// <see cref="VirtualFiles"/> : written to a temporary folder while the drop is happening, then moved into the target
/// through <see cref="Nodes.IExplorerSource.Transfer"/>, which brings the "replace or skip" prompt along. Always a
/// copy, the source of the drag keeping its files.
/// </summary>
public class VirtualFilesDropHandler : ExplorerDropHandler
{
    public override bool CanDrop(ExplorerDrop drop) => VirtualFiles.IsPresent(drop.Data);

    /// <summary>
    /// Only a copy : reporting a move would let Outlook delete the mail it thinks has been moved.
    /// </summary>
    public override DragDropEffects GetEffects(ExplorerDrop drop) => DragDropEffects.Copy;

    public override async Task Drop(ExplorerDrop drop)
    {
        string folder = Path.Combine(Path.GetTempPath(), "Joufflu.FileExplorer", Guid.NewGuid().ToString("N"));
        try
        {
            // Read before the first await, while the source still holds the data.
            IReadOnlyList<string> paths = VirtualFiles.Extract(drop.Data, folder);
            if (paths.Count > 0)
                await drop.Source.Transfer(paths, drop.Target, isMove: true);
        }
        finally
        {
            DeleteQuietly(folder);
        }
    }

    /// <summary>What the transfer left there (the files skipped on a conflict) ; a failure leaves it to the system.</summary>
    private static void DeleteQuietly(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
