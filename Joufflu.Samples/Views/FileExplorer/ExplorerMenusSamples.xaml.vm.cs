using System.IO;
using System.IO.Compression;
using CommunityToolkit.Mvvm.ComponentModel;
using Joufflu.Feedback;

namespace Joufflu.Samples.Views.FileExplorer;

public class ExplorerMenusSamplesViewModel : ObservableObject
{
    /// <summary>Folder of the samples, holding a PDF, a text file and a zip so that every menu shows.</summary>
    private readonly string folderPath = Path.Combine(Path.GetTempPath(), "Joufflu.Samples.Menus");

    /// <summary>The sample folder, its PDFs read as <see cref="ReportFile"/>.</summary>
    public ReportFilesSource Source { get; }

    public string StackedMenusCode =>
        """
        // A file of the disk with a menu of its own
        public class ReportFile(FileInfo file, IExplorerDirectory? parent) : FileSystemFile(file, parent);

        // The source creates them, and holds the command: the menu items are bound to the menu context
        public class ReportFilesSource : FileSystemSource
        {
            public IRelayCommand<IExplorerNode?> SendCommand { get; }

            protected override IExplorerNode CreateNode(FileSystemInfo entry, IExplorerDirectory? parent)
                => entry is FileInfo file && file.Extension == ".pdf" ? new ReportFile(file, parent) : base.CreateNode(entry, parent);
        }

        <DataTemplate x:Key="{base:ContextMenuTemplateKey local:ReportFile}">
            <ContextMenu>
                <MenuItem Header="Send by mail"
                          base:ExplorerMenu.Placement="After" base:ExplorerMenu.Anchor="OpenWith"
                          Command="{Binding Source.SendCommand}" CommandParameter="{Binding Node}" />
            </ContextMenu>
        </DataTemplate>
        """;

    public string ContextMenuBuildingCode =>
        """
        explorer.ContextMenuBuilding += (_, e) =>
        {
            // No "Copy path" in this screen
            if (ExplorerMenu.Find(e.Menu.Items, ExplorerMenuItems.CopyPath) is MenuItem item)
                e.Menu.Items.Remove(item);
        };
        """;

    public string DropHandlersCode =>
        """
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

        // in the constructor of the view
        explorer.DropHandlers.Add(new TextDropHandler());
        """;

    public ExplorerMenusSamplesViewModel(IToastService toasts)
    {
        CreateSampleFiles();
        Source = new ReportFilesSource(folderPath, toasts);
        Source.Open();
    }

    /// <summary>
    /// Writes the files of the samples that are missing : one renamed or deleted in a sample comes back at the next start.
    /// </summary>
    private void CreateSampleFiles()
    {
        Directory.CreateDirectory(folderPath);

        string report = Path.Combine(folderPath, "Report.pdf");
        if (!File.Exists(report))
            File.WriteAllText(report, "Not a real PDF : only its extension matters to the menu.");

        string notes = Path.Combine(folderPath, "Notes.txt");
        if (!File.Exists(notes))
            File.WriteAllText(notes, "A plain file : the built-in file menu.");

        string archivePath = Path.Combine(folderPath, "Archive.zip");
        if (!File.Exists(archivePath))
        {
            using ZipArchive archive = ZipFile.Open(archivePath, ZipArchiveMode.Create);
            using StreamWriter writer = new(archive.CreateEntry("Inside the archive.txt").Open());
            writer.Write("Extracted next to the archive.");
        }
    }
}
