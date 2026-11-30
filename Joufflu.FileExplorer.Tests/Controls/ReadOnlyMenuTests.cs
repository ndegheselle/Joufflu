using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Input;
using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>The context menus of a read only explorer only keep what browses and opens.</summary>
[Apartment(ApartmentState.STA)]
public class ReadOnlyMenuTests
{
    private ResourceDictionary _menus = null!;

    [OneTimeSetUp]
    public void LoadMenus()
    {
        if (Application.Current == null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        _menus = new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Joufflu.FileExplorer;component/Controls/Base/ExplorerContextMenu.xaml")
        };
    }

    [Test]
    public void The_file_menu_keeps_only_the_items_that_open_or_read()
    {
        ContextMenu menu = OpenMenu(typeof(FileSystemFile), isReadOnly: true);

        Assert.That(Describe(menu), Is.EqualTo(new[] { "Open", "Open with default software", "Open with...", "Open in explorer", "Copy path" }));
    }

    [Test]
    public void The_menu_of_several_nodes_is_left_empty()
    {
        ContextMenu menu = OpenMenu(typeof(object), isReadOnly: true, MenuScope.Multiple);

        Assert.That(menu.Items, Is.Empty);
    }

    [Test]
    public void The_file_menu_keeps_every_item_when_not_read_only()
    {
        ContextMenu menu = OpenMenu(typeof(FileSystemFile), isReadOnly: false);

        Assert.That(Describe(menu), Does.Contain("Delete").And.Contain("Rename"));
    }

    [Test]
    public void The_commands_changing_the_nodes_cannot_execute()
    {
        var context = new ExplorerMenuContext(null, new RelayCommand(() => { }), [], isReadOnly: true);

        Assert.That(context.CopyCommand.CanExecute(null), Is.False);
        Assert.That(context.CutCommand.CanExecute(null), Is.False);
        Assert.That(context.RemoveCommand.CanExecute(null), Is.False);
        Assert.That(context.PasteCommand.CanExecute(null), Is.False);
        Assert.That(context.CreateDirectoryCommand.CanExecute(null), Is.False);
    }

    /// <summary>The menu as the control opens it : the template loaded, given its context, then trimmed.</summary>
    private ContextMenu OpenMenu(Type nodeType, bool isReadOnly, MenuScope scope = MenuScope.Single)
    {
        var template = (DataTemplate)_menus[new ContextMenuTemplateKey(nodeType) { Scope = scope }];
        var menu = (ContextMenu)template.LoadContent();
        var context = new ExplorerMenuContext(null, new RelayCommand<IExplorerNode?>(_ => { }), [], isReadOnly);
        menu.DataContext = context;
        if (isReadOnly)
            context.RemoveChangingItems(menu.Items);
        return menu;
    }

    /// <summary>Headers of the items, a separator written "-".</summary>
    private static string[] Describe(ContextMenu menu)
        => [.. menu.Items.Cast<object>().Select(item => item is MenuItem menuItem ? menuItem.Header?.ToString() ?? "" : "-")];
}
