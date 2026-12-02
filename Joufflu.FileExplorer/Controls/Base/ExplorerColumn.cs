using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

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
}
