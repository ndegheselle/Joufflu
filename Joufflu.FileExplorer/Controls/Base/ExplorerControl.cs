using Joufflu.FileExplorer.Drop;
using Joufflu.FileExplorer.Nodes;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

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
            (d, e) =>
            {
                // Created as soon as a control shows the source, so that the history starts with its first navigation.
                if (e.NewValue is IExplorerSource source)
                    ExplorerHistory.For(source);

                ((ExplorerControl)d).OnSourceChanged(e.OldValue as IExplorerSource, e.NewValue as IExplorerSource);
            }));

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
    /// creating a directory, extracting an archive, dropping and dragging out are turned off, their menu items and
    /// shortcuts with them.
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

    #region Navigation history

    /// <summary>Reopens the directory opened before the current one, see <see cref="ExplorerHistory"/>.</summary>
    internal Task GoBack() => Source == null ? Task.CompletedTask : ExplorerHistory.For(Source).Back();

    /// <summary>Reopens the directory left by going back, see <see cref="ExplorerHistory"/>.</summary>
    internal Task GoForward() => Source == null ? Task.CompletedTask : ExplorerHistory.For(Source).Forward();

    /// <summary>Alt+Left goes back and Alt+Right forward, as in the Windows explorer. Read only controls too.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // With Alt held, the key is reported as a system key.
        if (e.Handled || Keyboard.Modifiers != ModifierKeys.Alt || e.Key != Key.System)
            return;

        if (e.SystemKey == Key.Left)
        {
            Observe(GoBack());
            e.Handled = true;
        }
        else if (e.SystemKey == Key.Right)
        {
            Observe(GoForward());
            e.Handled = true;
        }
    }

    /// <summary>The back and forward buttons on the side of a mouse go back and forward.</summary>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Handled)
            return;

        if (e.ChangedButton == MouseButton.XButton1)
        {
            Observe(GoBack());
            e.Handled = true;
        }
        else if (e.ChangedButton == MouseButton.XButton2)
        {
            Observe(GoForward());
            e.Handled = true;
        }
    }

    /// <summary>
    /// Waits for a navigation nothing else waits for, so that an error of the source reaches the dispatcher rather
    /// than being lost with the task.
    /// </summary>
    private static async void Observe(Task operation) => await operation;

    #endregion
}
