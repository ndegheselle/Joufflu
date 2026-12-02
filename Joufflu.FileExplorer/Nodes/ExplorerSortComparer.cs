using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;

namespace Joufflu.FileExplorer.Nodes;

/// <summary>
/// Sorts nodes on a member, like the Windows explorer sorts on a column : directories first, then the values of the
/// member, then the names for equal values. Descending reverses the whole order, directories included.
/// </summary>
/// <remarks>
/// A node without the member (a directory for <c>Size</c>, another node type for a property of a custom one), or with
/// a null value, comes after the ones having a value. <c>Name</c> is compared naturally ("file2" before "file10").
/// </remarks>
internal sealed class ExplorerSortComparer : IComparer<IExplorerNode>, IComparer
{
    public const string NameMember = nameof(IExplorerNode.Name);

    // Getters of a member path for a node type, null when the type doesn't have the member. Shared by every comparer :
    // a type has the same members whichever list sorts it.
    private static readonly ConcurrentDictionary<(Type Type, string Path), PropertyInfo[]?> getters = new();

    private readonly string member;
    private readonly int sign;

    public ExplorerSortComparer(string? member, ListSortDirection direction)
    {
        this.member = string.IsNullOrEmpty(member) ? NameMember : member;
        sign = direction == ListSortDirection.Ascending ? 1 : -1;
    }

    public int Compare(IExplorerNode? x, IExplorerNode? y) => sign * CompareAscending(x, y);

    public int Compare(object? x, object? y) => Compare(x as IExplorerNode, y as IExplorerNode);

    private int CompareAscending(IExplorerNode? x, IExplorerNode? y)
    {
        if (ReferenceEquals(x, y))
            return 0;
        if (x is null)
            return -1;
        if (y is null)
            return 1;

        int typeComparison = (y is IExplorerDirectory).CompareTo(x is IExplorerDirectory);
        if (typeComparison != 0)
            return typeComparison;

        if (member != NameMember)
        {
            int valueComparison = CompareValues(GetValue(x), GetValue(y));
            if (valueComparison != 0)
                return valueComparison;
        }

        return ExplorerNodeComparer.CompareNames(x.Name, y.Name);
    }

    /// <summary>Values compared as they compare themselves, the missing ones last.</summary>
    private static int CompareValues(object? x, object? y)
    {
        if (x is null || y is null)
            return (x is null).CompareTo(y is null);
        if (x is string xText && y is string yText)
            return ExplorerNodeComparer.CompareNames(xText, yText);
        // Values of different types (two node types having the same member name) : grouped by type, in a stable order.
        if (x.GetType() != y.GetType())
            return string.CompareOrdinal(x.GetType().FullName, y.GetType().FullName);
        return x is IComparable comparable ? comparable.CompareTo(y) : 0;
    }

    /// <summary>The value of the member on a node, null when its type doesn't have it.</summary>
    private object? GetValue(IExplorerNode node)
    {
        PropertyInfo[]? path = getters.GetOrAdd((node.GetType(), member), key => FindPath(key.Type, key.Path));
        if (path == null)
            return null;

        object? value = node;
        foreach (PropertyInfo property in path)
        {
            if (value == null)
                return null;
            value = property.GetValue(value);
        }
        return value;
    }

    /// <summary>
    /// The properties of a dotted path, from a type down. Null when a segment is missing ; a segment typed as an
    /// interface or a base class is looked up on that declared type.
    /// </summary>
    private static PropertyInfo[]? FindPath(Type type, string path)
    {
        var properties = new List<PropertyInfo>();
        foreach (string name in path.Split('.'))
        {
            PropertyInfo? property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (property == null || property.GetIndexParameters().Length > 0)
                return null;
            properties.Add(property);
            type = property.PropertyType;
        }
        return [.. properties];
    }
}
