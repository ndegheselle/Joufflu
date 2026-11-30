using System.Windows;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Drop;

/// <summary>
/// Files and directories dropped from the disk (the Windows explorer, another explorer control) : copied or moved into
/// the target through <see cref="IExplorerSource.Transfer"/>, moved within a drive and copied across drives like the
/// Windows explorer does.
/// </summary>
public class FileDropHandler : ExplorerDropHandler
{
    /// <summary>
    /// Takes paths, except the ones already in the target : dragging a node around the folder it is displayed in
    /// doesn't copy it next to itself.
    /// </summary>
    public override bool CanDrop(ExplorerDrop drop) => GetPaths(drop).Count > 0;

    public override DragDropEffects GetDefaultEffect(ExplorerDrop drop)
    {
        IReadOnlyList<string> paths = GetPaths(drop);
        return paths.Count > 0 && ExplorerPaths.AreOnSameVolume(paths[0], drop.Target.Path)
            ? DragDropEffects.Move
            : DragDropEffects.Copy;
    }

    public override Task Drop(ExplorerDrop drop) => drop.Source.Transfer(GetPaths(drop), drop.Target, drop.IsMove);

    /// <summary>The dropped paths that aren't directly in the target already.</summary>
    protected static IReadOnlyList<string> GetPaths(ExplorerDrop drop)
    {
        if (!drop.Data.GetDataPresent(DataFormats.FileDrop) || drop.Data.GetData(DataFormats.FileDrop) is not string[] paths)
            return [];

        return [.. paths.Where(path => !ExplorerPaths.IsDirectChild(path, drop.Target.Path))];
    }
}
