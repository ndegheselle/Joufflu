using System.Windows.Controls;
using Joufflu.FileExplorer.Controls.Base;

namespace Joufflu.Samples.Views.FileExplorer;

public partial class ExplorerMenusSamples : UserControl
{
    public ExplorerMenusSamples()
    {
        InitializeComponent();

        NoCopyPathExplorer.ContextMenuBuilding += (_, e) =>
        {
            // No "Copy path" in this screen
            if (ExplorerMenu.Find(e.Menu.Items, ExplorerMenuItems.CopyPath) is MenuItem item)
                e.Menu.Items.Remove(item);
        };

        TextDropExplorer.DropHandlers.Add(new TextDropHandler());
    }
}
