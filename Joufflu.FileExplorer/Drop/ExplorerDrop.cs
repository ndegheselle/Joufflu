using System.Windows;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Drop;

/// <summary>
/// Something dragged over an explorer control, or dropped on it : what is dragged, the directory it lands in and the
/// source of that directory.
/// </summary>
public sealed class ExplorerDrop
{
    /// <summary>The dragged data.</summary>
    public IDataObject Data { get; }

    /// <summary>Directory the drop lands in : the one under the pointer, the opened one anywhere else.</summary>
    public IExplorerDirectory Target { get; }

    /// <summary>Source of the control, which the drop is handed over to.</summary>
    public IExplorerSource Source { get; }

    /// <summary>
    /// Effect the drop happens with, picked out of <see cref="ExplorerDropHandler.GetEffects"/> by the keys held ;
    /// <see cref="DragDropEffects.None"/> while the drag is still going on.
    /// </summary>
    public DragDropEffects Effect { get; }

    /// <summary>The drop moves what is dragged rather than copying it.</summary>
    public bool IsMove => Effect == DragDropEffects.Move;

    public ExplorerDrop(IDataObject data, IExplorerDirectory target, IExplorerSource source, DragDropEffects effect)
    {
        Data = data;
        Target = target;
        Source = source;
        Effect = effect;
    }
}
