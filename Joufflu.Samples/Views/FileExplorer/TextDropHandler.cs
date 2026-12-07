using System.IO;
using System.Windows;
using Joufflu.FileExplorer.Drop;

namespace Joufflu.Samples.Views.FileExplorer;

/// <summary>Accepts a dragged text and writes it into a file of the folder it is dropped on.</summary>
public class TextDropHandler : ExplorerDropHandler
{
    public override bool CanDrop(ExplorerDrop drop) => drop.Data.GetDataPresent(DataFormats.UnicodeText);

    public override DragDropEffects GetEffects(ExplorerDrop drop) => DragDropEffects.Copy;

    public override Task Drop(ExplorerDrop drop)
    {
        string text = (string)drop.Data.GetData(DataFormats.UnicodeText);
        File.WriteAllText(Path.Combine(drop.Target.Path, "Dropped text.txt"), text);
        return drop.Source.Open(drop.Target);
    }
}
