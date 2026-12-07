using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Joufflu.Helpers;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// Sorting of the columns of an <see cref="ExplorerList"/> : the member a column sorts on, and the direction it is
/// sorted in, which the header shows as an arrow.
/// </summary>
public static class ExplorerColumn
{
    /// <summary>
    /// Property of the nodes a click on the column header sorts on, a dotted path being allowed (<c>Owner.Name</c>).
    /// A column without one isn't sortable. The built-in columns sort on <c>Name</c>, <c>ModifiedAt</c> and
    /// <c>Size</c>.
    /// </summary>
    public static readonly DependencyProperty SortMemberProperty = DependencyProperty.RegisterAttached(
        "SortMember",
        typeof(string),
        typeof(ExplorerColumn),
        new PropertyMetadata(null));

    public static string? GetSortMember(GridViewColumn column) => (string?)column.GetValue(SortMemberProperty);
    public static void SetSortMember(GridViewColumn column, string? value) => column.SetValue(SortMemberProperty, value);

    private static readonly DependencyPropertyKey SortDirectionPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "SortDirection",
        typeof(ListSortDirection?),
        typeof(ExplorerColumn),
        new PropertyMetadata(null));

    /// <summary>
    /// Direction the list is sorted in when it is sorted on this column, null otherwise : what a header template shows.
    /// Set by the list.
    /// </summary>
    public static readonly DependencyProperty SortDirectionProperty = SortDirectionPropertyKey.DependencyProperty;

    public static ListSortDirection? GetSortDirection(GridViewColumn column)
        => (ListSortDirection?)column.GetValue(SortDirectionProperty);

    internal static void SetSortDirection(GridViewColumn column, ListSortDirection? value)
        => column.SetValue(SortDirectionPropertyKey, value);

    /// <summary>
    /// Set on an element of a header template, makes its <see cref="HeaderSortDirectionProperty"/> follow the
    /// <see cref="SortDirectionProperty"/> of the column of the header displaying it, for a trigger to show the
    /// direction : <c>&lt;Trigger SourceName="Arrow" Property="base:ExplorerColumn.HeaderSortDirection" Value="Ascending"&gt;</c>.
    /// </summary>
    /// <remarks>
    /// Rather than a binding on <c>Column.(base:ExplorerColumn.SortDirection)</c> in the template : such a path is
    /// parsed at run time, where the prefix of a template loaded from this library doesn't resolve, the binding then
    /// failing silently.
    /// </remarks>
    public static readonly DependencyProperty TrackSortDirectionProperty = DependencyProperty.RegisterAttached(
        "TrackSortDirection",
        typeof(bool),
        typeof(ExplorerColumn),
        new PropertyMetadata(false, OnTrackSortDirectionChanged));

    public static bool GetTrackSortDirection(DependencyObject element) => (bool)element.GetValue(TrackSortDirectionProperty);
    public static void SetTrackSortDirection(DependencyObject element, bool value) => element.SetValue(TrackSortDirectionProperty, value);

    /// <summary>
    /// Sort direction of the column whose header displays the element, null when the column isn't sorted on : kept up
    /// to date while <see cref="TrackSortDirectionProperty"/> is set.
    /// </summary>
    public static readonly DependencyProperty HeaderSortDirectionProperty = DependencyProperty.RegisterAttached(
        "HeaderSortDirection",
        typeof(ListSortDirection?),
        typeof(ExplorerColumn),
        new PropertyMetadata(null));

    public static ListSortDirection? GetHeaderSortDirection(DependencyObject element)
        => (ListSortDirection?)element.GetValue(HeaderSortDirectionProperty);

    public static void SetHeaderSortDirection(DependencyObject element, ListSortDirection? value)
        => element.SetValue(HeaderSortDirectionProperty, value);

    private static void OnTrackSortDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        element.Loaded -= OnTrackingElementLoaded;
        BindingOperations.ClearBinding(element, HeaderSortDirectionProperty);

        if (e.NewValue is not true)
            return;

        element.Loaded += OnTrackingElementLoaded;
        if (element.IsLoaded)
            BindToHeader(element);
    }

    // The header is only reachable once the template content is in the visual tree.
    private static void OnTrackingElementLoaded(object sender, RoutedEventArgs e) => BindToHeader((FrameworkElement)sender);

    /// <summary>
    /// Binds the <see cref="HeaderSortDirectionProperty"/> of the element to the column of its header, through the
    /// property objects themselves : nothing is resolved from a string. The header may display another column later
    /// (headers are reused), which the path follows.
    /// </summary>
    private static void BindToHeader(FrameworkElement element)
    {
        if (MoreVisualTreeHelper.FindParent<GridViewColumnHeader>(element) is not GridViewColumnHeader header)
            return;

        BindingOperations.SetBinding(element, HeaderSortDirectionProperty, new Binding
        {
            Source = header,
            Path = new PropertyPath("(0).(1)", GridViewColumnHeader.ColumnProperty, SortDirectionProperty),
        });
    }
}
