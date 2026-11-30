using System.Windows;

namespace Joufflu.FileExplorer.Drop;

/// <summary>
/// Handles one kind of data dropped on an explorer control, see <see cref="Controls.Base.ExplorerControl.DropHandlers"/>.
/// </summary>
public abstract class ExplorerDropHandler
{
    /// <summary>
    /// Whether the handler takes that drop. Called on every move of the drag : keep it cheap, checking the formats
    /// present rather than reading the data.
    /// </summary>
    public abstract bool CanDrop(ExplorerDrop drop);

    /// <summary>
    /// The effects the drop can happen with, the keys held picking one : copy or move by default. A handler that can't
    /// move restricts it to <see cref="DragDropEffects.Copy"/>, so that the source of the drag never deletes what it
    /// thinks has been moved.
    /// </summary>
    public virtual DragDropEffects GetEffects(ExplorerDrop drop) => DragDropEffects.Copy | DragDropEffects.Move;

    /// <summary>The effect the drop happens with when no key is held, a copy by default.</summary>
    public virtual DragDropEffects GetDefaultEffect(ExplorerDrop drop) => DragDropEffects.Copy;

    /// <summary>
    /// Handles the drop. The dragged data is only readable until the first <c>await</c> : read all of it before.
    /// </summary>
    public abstract Task Drop(ExplorerDrop drop);
}
