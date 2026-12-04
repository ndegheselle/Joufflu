using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Joufflu.Feedback;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.Samples.Views.FileExplorer;

public class ExplorerSamplesViewModel : ObservableObject
{
    /// <summary>Source of the complete explorer, keeping a navigation of its own.</summary>
    public IExplorerSource Source { get; private set; }

    public string ExplorerCode =>
        "<fileExplorer:Explorer Source=\"{Binding Source}\" />";

    public string ReadOnlyCode =>
        "<fileExplorer:Explorer Source=\"{Binding Source}\" IsReadOnly=\"True\" />";

    /// <summary>Source reading the files as <see cref="NamedFile"/>, for the stacked menu sample.</summary>
    public NamedFilesSource NamedSource { get; }

    public string StackedMenusCode =>
        """
        // A file of the disk with a menu of its own
        public class NamedFile(FileInfo file, IExplorerDirectory? parent) : FileSystemFile(file, parent);

        // The source creates them, and holds the command : the menu items are bound to the menu context
        public class NamedFilesSource : FileSystemSource
        {
            public IRelayCommand<IExplorerNode?> ShowNameCommand { get; }

            protected override IExplorerNode CreateNode(FileSystemInfo entry, IExplorerDirectory? parent)
                // Zips are left to the base, which reads them as FileSystemArchive : they keep "Extract here".
                => entry is FileInfo file && !FileSystemArchive.IsArchive(file) ? new NamedFile(file, parent) : base.CreateNode(entry, parent);
        }

        <!-- Only the new item : the built-in file items are kept, from the FileSystemFile menu -->
        <DataTemplate x:Key="{base:ContextMenuTemplateKey local:NamedFile}">
            <ContextMenu>
                <MenuItem Header="Show the name"
                          base:ExplorerMenu.Placement="After" base:ExplorerMenu.Anchor="OpenWith"
                          Command="{Binding Source.ShowNameCommand}" CommandParameter="{Binding Node}" />
            </ContextMenu>
        </DataTemplate>
        """;

    public string CustomNodeTemplateCode =>
        """
        <fileExplorer:Explorer Source="{Binding Source}">
            <fileExplorer:Explorer.Resources>
                <DataTemplate x:Key="NodeWithSystemIcon">
                    <StackPanel Orientation="Horizontal" toolkit:Spacing.Gap="4">
                        <Image Width="16" Height="16"
                               Source="{Binding Converter={x:Static icons:ExplorerIconConverter.Small}}" />
                        <TextBlock Text="{Binding Name}" />
                    </StackPanel>
                </DataTemplate>
                <!-- Replaces the implicit template of the node type, in this control only -->
                <DataTemplate DataType="{x:Type fileSystem:FileSystemFile}">
                    <ContentPresenter Content="{Binding}" ContentTemplate="{StaticResource NodeWithSystemIcon}" />
                </DataTemplate>
                <DataTemplate DataType="{x:Type fileSystem:FileSystemDirectory}">
                    <ContentPresenter Content="{Binding}" ContentTemplate="{StaticResource NodeWithSystemIcon}" />
                </DataTemplate>
            </fileExplorer:Explorer.Resources>
        </fileExplorer:Explorer>
        """;

    public ExplorerSamplesViewModel(IToastService toasts)
    {
        Source = new FileSystemWatcherSource(Directory.GetCurrentDirectory(), toasts);
        NamedSource = new NamedFilesSource(Directory.GetCurrentDirectory(), toasts);
        NamedSource.Open();
        Source.Open();
    }
}
