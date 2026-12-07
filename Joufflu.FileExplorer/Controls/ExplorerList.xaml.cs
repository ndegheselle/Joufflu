using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.Nodes;
using Joufflu.Helpers;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace Joufflu.FileExplorer.Controls;

/// <summary>
/// Lists the nodes of the opened folder in a <see cref="ListView"/>, opening a folder on double click.
/// </summary>
public class ExplorerList : ExplorerNodesControl
{
    #region Dependency Properties

    private static readonly DependencyPropertyKey ViewPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(View),
        typeof(ICollectionView),
        typeof(ExplorerList),
        new FrameworkPropertyMetadata(null));
    public static readonly DependencyProperty ViewProperty = ViewPropertyKey.DependencyProperty;

    public static readonly DependencyProperty SortMemberProperty = DependencyProperty.Register(
        nameof(SortMember),
        typeof(string),
        typeof(ExplorerList),
        new FrameworkPropertyMetadata(
            ExplorerSortComparer.NameMember,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((ExplorerList)d).ApplySort()));

    public static readonly DependencyProperty SortDirectionProperty = DependencyProperty.Register(
        nameof(SortDirection),
        typeof(ListSortDirection),
        typeof(ExplorerList),
        new FrameworkPropertyMetadata(
            ListSortDirection.Ascending,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((ExplorerList)d).ApplySort()));

    #endregion

    /// <summary>
    /// Nodes of the opened directory, sorted and filtered, as the list displays them.
    /// </summary>
    public ICollectionView? View
    {
        get => (ICollectionView?)GetValue(ViewProperty);
        private set => SetValue(ViewPropertyKey, value);
    }

    /// <summary>
    /// Columns displayed after the ones of the list (name, modification date, size), for the data a node type of your
    /// own carries : the cells are bound to the node of their row, so a
    /// <c>DisplayMemberBinding="{Binding Author}"</c> shows the Author of a custom <see cref="IExplorerNode"/>.
    /// </summary>
    public ObservableCollection<GridViewColumn> ExtraColumns { get; } = [];

    /// <summary>
    /// Property of the nodes the list is sorted on, <c>Name</c> by default : the <see cref="ExplorerColumn.SortMemberProperty"/>
    /// of the column whose header was clicked. Kept when another directory is opened. Directories always come before
    /// the files in ascending order, and the nodes without the property after the ones having it.
    /// </summary>
    public string SortMember
    {
        get => (string)GetValue(SortMemberProperty);
        set => SetValue(SortMemberProperty, value);
    }

    /// <summary>
    /// Direction of the sort, ascending by default. Descending reverses the whole order, directories included, as the
    /// Windows explorer does.
    /// </summary>
    public ListSortDirection SortDirection
    {
        get => (ListSortDirection)GetValue(SortDirectionProperty);
        set => SetValue(SortDirectionProperty, value);
    }

    /// <summary>Columns of the template, kept ahead of the <see cref="ExtraColumns"/>.</summary>
    private GridView? gridView;
    private int templateColumnCount;

    /// <summary>Selection by drawing a box from the empty space of the list.</summary>
    private BoxSelection? boxSelection;

    static ExplorerList()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ExplorerList),
            new FrameworkPropertyMetadata(typeof(ExplorerList)));
    }

    public ExplorerList()
    {
        ExtraColumns.CollectionChanged += (_, _) => ApplyExtraColumns();
    }

    /// <summary>
    /// A list only displays the nodes of the opened directory, each one of them in a row of its own.
    /// </summary>
    protected override void OnCurrentChanged()
    {
        View = Source?.Current == null
            ? null
            : new ListCollectionView(Source.Current.Children)
            {
                CustomSort = new ExplorerSortComparer(SortMember, SortDirection),
                Filter = FilterNode,
                IsLiveSorting = false,
                IsLiveFiltering = false
            };
    }

    protected override void OnVisibleNodesChanged() => View?.Refresh();

    public override void OnApplyTemplate()
    {
        if (ItemsHost is ListView oldList)
        {
            oldList.SelectionChanged -= OnListSelectionChanged;
            oldList.RemoveHandler(ButtonBase.ClickEvent, (RoutedEventHandler)OnHeaderClick);
        }
        boxSelection?.Detach();
        boxSelection = null;

        base.OnApplyTemplate();

        if (ItemsHost is ListView newList)
        {
            newList.SelectionChanged += OnListSelectionChanged;
            newList.AddHandler(ButtonBase.ClickEvent, (RoutedEventHandler)OnHeaderClick);
            boxSelection = new BoxSelection(newList);
        }

        // A template of its own for each control, so its columns can be added to without touching the other lists.
        gridView = (ItemsHost as ListView)?.View as GridView;
        templateColumnCount = gridView?.Columns.Count ?? 0;
        ApplyExtraColumns();
    }

    /// <summary>
    /// Puts the <see cref="ExtraColumns"/> back at the end of the columns of the template.
    /// </summary>
    private void ApplyExtraColumns()
    {
        if (gridView == null)
            return;

        while (gridView.Columns.Count > templateColumnCount)
            gridView.Columns.RemoveAt(gridView.Columns.Count - 1);

        foreach (var column in ExtraColumns)
            gridView.Columns.Add(column);

        ShowSortedColumn();
    }

    #region Sort

    /// <summary>
    /// A click on the header of a sortable column sorts on it, ascending ; a click on the header of the column already
    /// sorted on reverses the order.
    /// </summary>
    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        // The header filling the space after the last column has no column.
        if (e.OriginalSource is not GridViewColumnHeader { Column: GridViewColumn column })
            return;

        string? member = ExplorerColumn.GetSortMember(column);
        if (string.IsNullOrEmpty(member))
            return;

        if (member == SortMember)
        {
            SortDirection = SortDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;
        }
        else
        {
            // Set first, so that the sort is only applied once, with both.
            SetCurrentValue(SortDirectionProperty, ListSortDirection.Ascending);
            SortMember = member;
        }
        e.Handled = true;
    }

    /// <summary>Sorts the displayed nodes on <see cref="SortMember"/>, and shows it on the headers.</summary>
    private void ApplySort()
    {
        if (View is ListCollectionView view)
            view.CustomSort = new ExplorerSortComparer(SortMember, SortDirection);
        ShowSortedColumn();
    }

    /// <summary>Gives the column sorted on its direction, and none to the others, for their header to show it.</summary>
    private void ShowSortedColumn()
    {
        if (gridView == null)
            return;

        foreach (GridViewColumn column in gridView.Columns)
        {
            ListSortDirection? direction = ExplorerColumn.GetSortMember(column) == SortMember ? SortDirection : null;
            ExplorerColumn.SetSortDirection(column, direction);
        }
    }

    #endregion

    private void OnListSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSelectedNodes();

    protected override IReadOnlyList<IExplorerNode> GetSelectedNodes()
        => (ItemsHost as ListView)?.SelectedItems.Cast<IExplorerNode>().ToList() ?? [];

    protected override FrameworkElement? GetContainerAt(DependencyObject? source)
        // Self or parent : a click on the blank part of a row reports the row itself.
        => MoreVisualTreeHelper.FindSelfOrParent(source, typeof(ListViewItem)) as ListViewItem;

    /// <summary>
    /// Selects the node alone and scrolls to it, so that its row is realized and displays the editable name.
    /// </summary>
    protected override void RevealNode(IExplorerNode node)
    {
        if (ItemsHost is not ListView list)
            return;

        list.SelectedItem = node;
        list.ScrollIntoView(node);
    }

    /// <summary>A column header has no node behind it, so no menu.</summary>
    protected override bool IsMenuIgnored(DependencyObject? source)
        => MoreVisualTreeHelper.FindParent<GridViewColumnHeader>(source) != null;
}
