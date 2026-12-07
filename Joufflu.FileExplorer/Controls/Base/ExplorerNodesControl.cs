using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Joufflu.FileExplorer.Drop;
using Joufflu.FileExplorer.Nodes;
using Joufflu.Helpers;
using Joufflu.Toolkit;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// Kinds of node a control displays, combinable so a control can show files, directories or both.
/// </summary>
[Flags]
public enum ExplorerNodeKinds
{
    None = 0,
    Files = 1,
    Directories = 2,
    All = Files | Directories
}

public static class ExplorerNodeKindsExtensions
{
    /// <summary>Whether <paramref name="node"/> is one of the kinds in <paramref name="kinds"/>.</summary>
    public static bool Includes(this ExplorerNodeKinds kinds, IExplorerNode node)
        => node is IExplorerDirectory
            ? kinds.HasFlag(ExplorerNodeKinds.Directories)
            : kinds.HasFlag(ExplorerNodeKinds.Files);
}

/// <summary>
/// Behaviour shared by the controls displaying the nodes of a <see cref="ExplorerControl.Source"/>
/// (<see cref="ExplorerList"/>, <see cref="ExplorerTree"/>) : the kinds of node shown, the edition of a name, the
/// context menu of a node and the drag and drop of files. A derived control only provides the
/// <see cref="ItemsControl"/> template part displaying the nodes, and tells how to read its selection and its item
/// containers.
/// </summary>
[ObservableObject]
[TemplatePart(Name = PartItemsHost, Type = typeof(ItemsControl))]
public abstract partial class ExplorerNodesControl : ExplorerControl
{
    #region Dependency Properties

    private static readonly DependencyPropertyKey SelectedNodesPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedNodes),
        typeof(IReadOnlyList<IExplorerNode>),
        typeof(ExplorerNodesControl),
        new PropertyMetadata(Array.Empty<IExplorerNode>()));
    public static readonly DependencyProperty SelectedNodesProperty = SelectedNodesPropertyKey.DependencyProperty;

    public static readonly DependencyProperty VisibleNodesProperty = DependencyProperty.Register(
        nameof(VisibleNodes),
        typeof(ExplorerNodeKinds),
        typeof(ExplorerNodesControl),
        new FrameworkPropertyMetadata(ExplorerNodeKinds.All, OnVisibleNodesChanged));

    #endregion

    /// <summary>
    /// Nodes selected in <see cref="ItemsHost"/>, empty when nothing is selected. Bindable, so that a status bar can
    /// show how many of them there are.
    /// </summary>
    public IReadOnlyList<IExplorerNode> SelectedNodes
        => (IReadOnlyList<IExplorerNode>)GetValue(SelectedNodesProperty);

    /// <summary>
    /// Kinds of node the control shows, <see cref="ExplorerNodeKinds.All"/> by default. Set it to
    /// <see cref="ExplorerNodeKinds.Directories"/> or <see cref="ExplorerNodeKinds.Files"/> to display only one.
    /// </summary>
    public ExplorerNodeKinds VisibleNodes
    {
        get => (ExplorerNodeKinds)GetValue(VisibleNodesProperty);
        set => SetValue(VisibleNodesProperty, value);
    }

    protected const string PartItemsHost = "PART_ItemsHost";

    /// <summary>
    /// Control displaying the nodes, taken from the <see cref="PartItemsHost"/> template part.
    /// </summary>
    protected ItemsControl? ItemsHost { get; private set; }

    /// <summary>
    /// Node whose name is being edited in the control, null while none is. Held by the control and not by its
    /// <see cref="ExplorerControl.Source"/> : the edition belongs to the control it was started in, so another control displaying the
    /// same node doesn't open a box of its own.
    /// </summary>
    [ObservableProperty]
    private IExplorerNode? renamedNode;

    /// <summary>
    /// Source whose changes the control is listening to, see <see cref="TrackSource"/>.
    /// </summary>
    private IExplorerSource? trackedSource;

    protected ExplorerNodesControl()
    {
        // Default context menu to fix the first right click
        this.ContextMenu = new ContextMenu();
        ContextMenuOpening += ExplorerNodesControl_ContextMenuOpening;
        MouseDoubleClick += ExplorerNodesControl_MouseDoubleClick;
        Loaded += ExplorerNodesControl_Loaded;
        Unloaded += ExplorerNodesControl_Unloaded;
        // Files dropped anywhere on the control, its template lighting up on DropTarget.IsDragOver
        DropTarget.SetCommand(this, DropFilesCommand);
        // The effects come from the handler taking the drop, the cursor showing which one happens.
        DropTarget.SetEffect(this, DragDropEffects.Copy | DragDropEffects.Move);
        // Tunneling, so the effects are set before DropTarget reads them on the bubbling events.
        PreviewDragEnter += ExplorerNodesControl_PreviewDrag;
        PreviewDragOver += ExplorerNodesControl_PreviewDrag;
        PreviewDrop += ExplorerNodesControl_PreviewDrag;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (ItemsHost != null)
        {
            ItemsHost.MouseMove -= ItemsHost_MouseMove;
            ItemsHost.PreviewMouseLeftButtonDown -= ItemsHost_PreviewMouseLeftButtonDown;
            ItemsHost.PreviewMouseLeftButtonUp -= ItemsHost_PreviewMouseLeftButtonUp;
            ItemsHost.QueryContinueDrag -= ItemsHost_QueryContinueDrag;
        }

        ItemsHost = GetTemplateChild(PartItemsHost) as ItemsControl;

        if (ItemsHost != null)
        {
            ItemsHost.MouseMove += ItemsHost_MouseMove;
            ItemsHost.PreviewMouseLeftButtonDown += ItemsHost_PreviewMouseLeftButtonDown;
            ItemsHost.PreviewMouseLeftButtonUp += ItemsHost_PreviewMouseLeftButtonUp;
            ItemsHost.QueryContinueDrag += ItemsHost_QueryContinueDrag;
        }

        UpdateSelectedNodes();
    }

    #region Derived control

    /// <summary>
    /// Reads the selection of <see cref="ItemsHost"/>, which only a derived control knows how to reach.
    /// </summary>
    protected abstract IReadOnlyList<IExplorerNode> GetSelectedNodes();

    /// <summary>
    /// Publishes the selection of <see cref="ItemsHost"/> in <see cref="SelectedNodes"/>. A derived control calls it
    /// whenever its host reports a selection change.
    /// </summary>
    protected void UpdateSelectedNodes() => SetValue(SelectedNodesPropertyKey, GetSelectedNodes());

    /// <summary>
    /// Item container displaying a node, from an element inside of it, null when <paramref name="source"/> is outside
    /// of any of them.
    /// </summary>
    protected abstract FrameworkElement? GetContainerAt(DependencyObject? source);

    /// <summary>
    /// Whether an element opens no context menu at all, a column header of a list for instance.
    /// </summary>
    protected virtual bool IsMenuIgnored(DependencyObject? source) => false;

    /// <summary>
    /// Reacts to a double click on a node, opening it by default. Returns whether the double click has been handled.
    /// </summary>
    /// <param name="node">Node the double click happened on.</param>
    /// <param name="container">Item container displaying <paramref name="node"/>.</param>
    protected virtual bool OnNodeDoubleClick(IExplorerNode node, FrameworkElement container)
    {
        if (Source == null)
            return false;

        OpenNode(node);
        return true;
    }

    /// <summary>
    /// Opens a node through the source without waiting for it, the source reading the disk off the UI thread. An
    /// error the source raises still reaches the dispatcher rather than being lost with a task nobody awaits.
    /// </summary>
    protected async void OpenNode(IExplorerNode node)
    {
        if (Source == null)
            return;

        await Source.Open(node);
    }

    /// <summary>
    /// Waits for an operation a shortcut started, which nothing else waits for, so that an error of the source
    /// reaches the dispatcher rather than being lost with the task.
    /// </summary>
    private static async void Observe(Task operation) => await operation;

    #endregion

    #region On dependency property changed

    /// <summary>
    /// Tracks the directory opened by the source, the nodes displayed by the control coming from it.
    /// </summary>
    protected override void OnSourceChanged(IExplorerSource? previous, IExplorerSource? source)
    {
        // The nodes of the previous source are gone, so is any edition of one of them.
        RenamedNode = null;

        if (IsLoaded)
            TrackSource(source);
        if (source != null)
            OnCurrentChanged();
    }

    // The source usually outlives the control (held by a view model) : it is only listened to while the control is
    // loaded, so that it doesn't keep an unloaded control alive.
    private void ExplorerNodesControl_Loaded(object sender, RoutedEventArgs e)
    {
        TrackSource(Source);
        // The source may have navigated while the control was unloaded.
        if (Source != null)
            OnCurrentChanged();
    }

    private void ExplorerNodesControl_Unloaded(object sender, RoutedEventArgs e) => TrackSource(null);

    /// <summary>
    /// Listens to <paramref name="source"/> instead of the source listened to so far, null to stop listening.
    /// </summary>
    private void TrackSource(IExplorerSource? source)
    {
        if (trackedSource == source)
            return;

        if (trackedSource != null)
            trackedSource.PropertyChanged -= OnSourcePropertyChanged;
        trackedSource = source;
        if (trackedSource != null)
            trackedSource.PropertyChanged += OnSourcePropertyChanged;
    }

    private void OnSourcePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IExplorerSource.Current))
            return;

        // Navigating away gives up the edition in progress, its node not being displayed anymore.
        RenamedNode = null;
        OnCurrentChanged();
    }

    /// <summary>
    /// The <see cref="ExplorerControl.Source"/>, or the directory it has opened, changed ; a derived control overrides it to rebuild
    /// what it displays.
    /// </summary>
    protected virtual void OnCurrentChanged() { }

    private static void OnVisibleNodesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ExplorerNodesControl)d).OnVisibleNodesChanged();

    /// <summary>Re-applies <see cref="VisibleNodes"/> when it changes ; a derived control overrides it as needed.</summary>
    protected virtual void OnVisibleNodesChanged() { }

    /// <summary>Keeps only the nodes whose kind is in <see cref="VisibleNodes"/>.</summary>
    protected bool FilterNode(object item) => item is IExplorerNode node && VisibleNodes.Includes(node);

    #endregion

    #region Rename

    // The rest of the rename lives in Rename/ : the editable name (ExplorerRename.xaml), the behaviour of its box
    // (ExplorerRename) and the trigger showing it (IsRenamedConverter).

    /// <summary>
    /// Starts the edition of the name of a node, null giving up the one in progress : the control displays an editable
    /// name in place of that node until <see cref="EndRename"/> ends it.
    /// </summary>
    [RelayCommand]
    private void BeginRename(IExplorerNode? node) => RenamedNode = IsReadOnly ? null : node;

    /// <summary>
    /// Ends the edition, <paramref name="rename"/> being null when it has been given up : the control closes its
    /// editable name in either case, and only hands a validated one over to the <see cref="ExplorerControl.Source"/>.
    /// A validated rename with a <see cref="ExplorerNodeRename.Next"/> node (Tab) goes on with the edition of that one.
    /// </summary>
    [RelayCommand]
    private void EndRename(ExplorerNodeRename? rename)
    {
        RenamedNode = null;
        if (rename == null)
            return;

        Source?.Rename(rename.Node, rename.Name);

        if (rename.Next == null || IsReadOnly)
            return;

        RevealNode(rename.Next);
        RenamedNode = rename.Next;
    }

    /// <summary>
    /// Brings a node into view before its name is edited, as the next one after a Tab : nothing by default, a derived
    /// control overrides it to select and scroll to the node.
    /// </summary>
    protected virtual void RevealNode(IExplorerNode node) { }

    #endregion

    #region Keyboard shortcuts

    /// <summary>
    /// Runs the shortcuts of the node operations, the ones the context menu displays as its input gestures : F2
    /// renames, Ctrl+C copies, Ctrl+X cuts, Ctrl+V pastes and Delete removes. None of them runs when
    /// <see cref="ExplorerControl.IsReadOnly"/>.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // An already handled key has been acted on by the host (the navigation keys of a list for instance), and the
        // keys typed in a name being edited belong to that edition.
        if (e.Handled || Source == null || IsReadOnly || IsInRenameBox(e.OriginalSource))
            return;

        // Paste goes to the current directory, whatever is selected
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V)
        {
            Observe(Source.Paste(Source.Current));
            e.Handled = true;
            return;
        }

        // Shortcuts acting on the selection
        IReadOnlyList<IExplorerNode> nodes = GetSelectedNodes();

        if (nodes.Count > 0)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C){
                Source.Copy(nodes);
                e.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.X){
                Source.Cut(nodes);
                e.Handled = true;
            }
            else if(e.Key == Key.Delete){
                Observe(Source.Remove(nodes));
                e.Handled = true;
            }
            else if(e.Key == Key.F2){
                BeginRename(nodes.First()); 
                e.Handled = true;
            }
        }
    }
    #endregion

    #region UI events
    private void ExplorerNodesControl_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // A double click inside the name being renamed selects a word, it doesn't open the node.
        if (IsInRenameBox(e.OriginalSource))
            return;

        var container = GetContainerAt(e.OriginalSource as DependencyObject);
        if (container?.DataContext is not IExplorerNode node)
            return;

        e.Handled = OnNodeDoubleClick(node, container);
    }

    private static bool IsInRenameBox(object source)
        => MoreVisualTreeHelper.FindSelfOrParent(source as DependencyObject, typeof(TextBox)) != null;

    private void ExplorerNodesControl_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (ItemsHost == null || IsMenuIgnored(e.OriginalSource as DependencyObject))
        {
            e.Handled = true;
            return;
        }

        // The menu acts on the node it is opened on and not on the selection : a right click doesn't select, so the
        // node under the pointer is rarely the selected one (a tree keeps its single root selected for instance).
        IExplorerNode? target = GetContainerAt(e.OriginalSource as DependencyObject)?.DataContext as IExplorerNode;
        IReadOnlyList<IExplorerNode> nodes;
        MenuScope scope;

        if (target != null)
        {
            nodes = GetMenuNodes(target);
            scope = nodes.Count > 1 ? MenuScope.Multiple : MenuScope.Single;
        }
        else
        {
            // Outside of any node : the menu of the opened folder itself.
            target = Source?.Current;
            nodes = target == null ? [] : [target];
            scope = MenuScope.None;
        }

        if (target == null)
        {
            e.Handled = true;
            return;
        }

        ContextMenu menu = BuildMenu(nodes, scope);
        var context = new ExplorerMenuContext(Source, BeginRenameCommand, nodes, IsReadOnly) { Scope = scope };
        menu.DataContext = context;
        RaiseEvent(new ExplorerMenuBuildingEventArgs(ContextMenuBuildingEvent, this, menu, context));

        // Read only : the items that would change the nodes are left out, rather than shown disabled, whoever added
        // them.
        if (IsReadOnly)
            context.RemoveChangingItems(menu.Items);
        ExplorerMenu.TrimSeparators(menu.Items);

        if (!menu.Items.OfType<MenuItem>().Any())
        {
            e.Handled = true;
            return;
        }

        var element = (FrameworkElement)sender;
        element.ContextMenu = menu;
    }
    #endregion

    #region Context menu
    /// <summary>
    /// Selected nodes with the one the menu was opened on first, or only that node when it isn't selected : a menu
    /// opened on a node outside of the selection acts on that node alone, as the Windows explorer does.
    /// </summary>
    private IReadOnlyList<IExplorerNode> GetMenuNodes(IExplorerNode node)
    {
        var nodes = GetSelectedNodes().ToList();
        if (!nodes.Remove(node))
            return [node];

        nodes.Insert(0, node);
        return nodes;
    }

    /// <summary>
    /// The menu of <paramref name="nodes"/> : the templates found for their types stacked from the most generic to the
    /// most specific, a template in <see cref="ExplorerMenuMode.Replace"/> mode leaving out the more generic ones. An
    /// empty menu when no type has one.
    /// </summary>
    internal ContextMenu BuildMenu(IReadOnlyList<IExplorerNode> nodes, MenuScope scope)
    {
        List<ContextMenu> layers = [];
        IReadOnlyList<Type> types = ExplorerMenu.GetMenuTypes(nodes);

        // From the most specific type, so that a Replace stops before the more generic ones.
        for (int index = types.Count - 1; index >= 0; index--)
        {
            var key = new ContextMenuTemplateKey(types[index]) { Scope = scope };
            if (TryFindResource(key) is not DataTemplate template || template.LoadContent() is not ContextMenu layer)
                continue;

            layers.Insert(0, layer);
            if (ExplorerMenu.GetMode(layer) == ExplorerMenuMode.Replace)
                break;
        }

        return ExplorerMenu.Stack(layers);
    }
    #endregion

    #region Drag and Drop
    private void ItemsHost_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _clickPosition = e.GetPosition(null);
    }
    private void ItemsHost_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isCanceled = false;
    }

    [RelayCommand(CanExecute = nameof(CanDropFiles))]
    private async Task DropFiles(DropData data)
    {
        if (!TryGetDrop(data, out ExplorerDrop? drop, out ExplorerDropHandler? handler))
            return;

        // The handler reads the dragged data before its first await, while the source of the drag still holds it.
        await handler.Drop(new ExplorerDrop(drop.Data, drop.Target, drop.Source, data.Effect));
    }

    private bool CanDropFiles(DropData data) => !IsReadOnly && TryGetDrop(data, out _, out _);

    /// <summary>
    /// The handler taking the drag decides the effects it can land with, and the one with no key held : the file
    /// handler moves within a drive and copies across drives, the virtual files one only copies.
    /// </summary>
    private void ExplorerNodesControl_PreviewDrag(object sender, DragEventArgs e)
    {
        if (!TryGetDrop(new DropData(e.Data, this, e.GetPosition(this)), out ExplorerDrop? drop, out ExplorerDropHandler? handler))
            return;

        DropTarget.SetEffect(this, handler.GetEffects(drop));
        DropTarget.SetDefaultEffect(this, handler.GetDefaultEffect(drop));
    }

    /// <summary>
    /// Directory a drop would land in : the one under the pointer, or the opened one anywhere else.
    /// </summary>
    private IExplorerDirectory? GetDropTarget(DropData data)
        => (data.Target.InputHitTest(data.Position) as FrameworkElement)?.DataContext as IExplorerDirectory ?? Source?.Current;

    /// <summary>
    /// The <see cref="ExplorerControl.DropHandlers"/> of the <see cref="Explorer"/> the control is part of, its own
    /// otherwise.
    /// </summary>
    private IEnumerable<ExplorerDropHandler> GetDropHandlers()
        => MoreVisualTreeHelper.FindParent<Explorer>(this)?.DropHandlers ?? DropHandlers;

    /// <summary>
    /// The drag as the handlers see it, with no effect yet, and the first handler taking it ; false when none does.
    /// </summary>
    private bool TryGetDrop(
        DropData data,
        [NotNullWhen(true)] out ExplorerDrop? drop,
        [NotNullWhen(true)] out ExplorerDropHandler? handler)
    {
        drop = null;
        handler = null;

        IExplorerDirectory? target = GetDropTarget(data);
        if (Source == null || target == null)
            return false;

        // The raw data, which the COM reading of the virtual files needs.
        var candidate = new ExplorerDrop(data.Data, target, Source, DragDropEffects.None);
        handler = GetDropHandlers().FirstOrDefault(h => h.CanDrop(candidate));
        drop = handler == null ? null : candidate;
        return handler != null;
    }


    private void ItemsHost_MouseMove(object sender, MouseEventArgs e)
    {
        // Dragging out copies or moves the nodes elsewhere.
        if (IsReadOnly)
            return;

        if (_isCanceled || e.LeftButton != MouseButtonState.Pressed)
            return;

        if (ItemsHost == null) return;
        // Nothing to drag from outside of a node.
        if (GetContainerAt(e.OriginalSource as DependencyObject) == null) return;

        Point position = e.GetPosition(null);
        if (!HasExceededMinimumDistance(position)) return;

        IReadOnlyList<IExplorerNode> nodes = GetSelectedNodes();
        if (nodes.Count == 0) return;

        DataObject data = new DataObject(DataFormats.FileDrop, nodes.Select(x => x.Path).ToArray());
        DragDrop.DoDragDrop(ItemsHost, data, DragDropEffects.Copy | DragDropEffects.Move);
    }

    private void ItemsHost_QueryContinueDrag(object sender, QueryContinueDragEventArgs e)
    {
        if (e.EscapePressed)
        {
            _isCanceled = true;
            e.Action = DragAction.Cancel;
        }
    }

    /// <summary>
    /// Keeps another drag from starting on the same click once one has been cancelled with Escape.
    /// </summary>
    private bool _isCanceled = false;
    private Point _clickPosition;
    private bool HasExceededMinimumDistance(Point position)
    {
        return Math.Abs(position.X - _clickPosition.X) >= SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(position.Y - _clickPosition.Y) >= SystemParameters.MinimumVerticalDragDistance;
    }
    #endregion
}