using Joufflu.FileExplorer.Drop;
using Joufflu.FileExplorer.Nodes;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// Base of the explorer controls : the source whose content they display and through which they navigate. Several
/// controls share the same source, so they all show the same opened directory.
/// </summary>
public abstract class ExplorerControl : Control
{
    #region Dependency Properties

    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(IExplorerSource),
        typeof(ExplorerControl),
        new PropertyMetadata(
            null,
            (d, e) => ((ExplorerControl)d).OnSourceChanged(
                e.OldValue as IExplorerSource,
                e.NewValue as IExplorerSource)));

    // Attached : WPF only carries an inherited value across the elements in between (the Grid of the Explorer
    // template) for an attached property, a plain one stopping at the first element that doesn't own it.
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.RegisterAttached(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(ExplorerControl),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    #endregion

    /// <summary>
    /// Only browsing and opening the nodes, false by default : renaming, copying, cutting, pasting, deleting,
    /// creating a directory, dropping and dragging out are turned off, their menu items and shortcuts with them.
    /// Inherited, so setting it on an <see cref="Explorer"/> makes its tree and list read only too.
    /// </summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public static bool GetIsReadOnly(DependencyObject element) => (bool)element.GetValue(IsReadOnlyProperty);
    public static void SetIsReadOnly(DependencyObject element, bool value) => element.SetValue(IsReadOnlyProperty, value);

    /// <summary>
    /// Raised when a context menu is about to open, once the templates of the node types are stacked in it (see
    /// <see cref="ExplorerMenu"/>) : a handler adds, removes or reorders its items, finding the built-in ones by
    /// <see cref="ExplorerMenu.IdProperty"/>, for what depends on the screen rather than on the node type. Bubbles, so
    /// a handler on an <see cref="Explorer"/> sees the menus of its tree and list. A menu left without any item doesn't
    /// open.
    /// </summary>
    public static readonly RoutedEvent ContextMenuBuildingEvent = EventManager.RegisterRoutedEvent(
        nameof(ContextMenuBuilding),
        RoutingStrategy.Bubble,
        typeof(ExplorerMenuBuildingEventHandler),
        typeof(ExplorerControl));

    /// <inheritdoc cref="ContextMenuBuildingEvent"/>
    public event ExplorerMenuBuildingEventHandler ContextMenuBuilding
    {
        add => AddHandler(ContextMenuBuildingEvent, value);
        remove => RemoveHandler(ContextMenuBuildingEvent, value);
    }

    /// <summary>
    /// What the control accepts dropped on it, asked in order : the first handler accepting a drop handles it. Holds
    /// <see cref="FileDropHandler"/> (files and directories) then <see cref="VirtualFilesDropHandler"/> (Outlook
    /// attachments and mails, files inside a zip) by default. The handlers of an <see cref="Explorer"/> replace the
    /// ones of its tree and list.
    /// </summary>
    public ObservableCollection<ExplorerDropHandler> DropHandlers { get; } =
        [new FileDropHandler(), new VirtualFilesDropHandler()];

    /// <summary>
    /// The source whose nodes the control shows, null until one is bound.
    /// </summary>
    public IExplorerSource? Source
    {
        get => (IExplorerSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>
    /// The control is given another source ; a derived control overrides it to track the directory it opens.
    /// </summary>
    protected virtual void OnSourceChanged(IExplorerSource? previous, IExplorerSource? source) { }
}
