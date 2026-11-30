using System.Windows;
using System.Windows.Controls;

namespace Joufflu.FileExplorer.Controls.Base;

public delegate void ExplorerMenuBuildingEventHandler(object sender, ExplorerMenuBuildingEventArgs e);

/// <summary>A context menu about to open, see <see cref="ExplorerControl.ContextMenuBuilding"/>.</summary>
public class ExplorerMenuBuildingEventArgs : RoutedEventArgs
{
    /// <summary>The menu, with the items of the templates of the node types stacked in it.</summary>
    public ContextMenu Menu { get; }

    /// <summary>Data context of the menu : the nodes it acts on, its scope and the commands of the built-in items.</summary>
    public ExplorerMenuContext Context { get; }

    public ExplorerMenuBuildingEventArgs(RoutedEvent routedEvent, object source, ContextMenu menu, ExplorerMenuContext context)
        : base(routedEvent, source)
    {
        Menu = menu;
        Context = context;
    }
}
