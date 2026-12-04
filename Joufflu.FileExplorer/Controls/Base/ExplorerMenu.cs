using System.Windows;
using System.Windows.Controls;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// Ids of the items of the built-in context menus, set with <see cref="ExplorerMenu.IdProperty"/> : what an item of a
/// more specific menu is placed before or after, and what a <see cref="ExplorerControl.ContextMenuBuilding"/> handler
/// looks for.
/// </summary>
public static class ExplorerMenuItems
{
    public const string Rename = "Rename";
    public const string Open = "Open";
    public const string OpenWithDefault = "OpenWithDefault";
    public const string OpenWith = "OpenWith";
    public const string Extract = "Extract";
    public const string OpenInExplorer = "OpenInExplorer";
    public const string CopyPath = "CopyPath";
    public const string Copy = "Copy";
    public const string Cut = "Cut";
    public const string Paste = "Paste";
    public const string Delete = "Delete";
    public const string NewDirectory = "NewDirectory";
}

/// <summary>How the menu of a type combines with the menus of the more generic types of the node.</summary>
public enum ExplorerMenuMode
{
    /// <summary>Its items are added to the ones of the more generic types.</summary>
    Extend,
    /// <summary>Only its items : the menus of the more generic types are left out.</summary>
    Replace,
}

/// <summary>Where an item of a menu goes among the items of the more generic menus.</summary>
public enum ExplorerMenuPlacement
{
    /// <summary>At the bottom, after a separator.</summary>
    End,
    /// <summary>On top, followed by a separator.</summary>
    Start,
    /// <summary>Right before the item whose id is <see cref="ExplorerMenu.AnchorProperty"/>.</summary>
    Before,
    /// <summary>Right after the item whose id is <see cref="ExplorerMenu.AnchorProperty"/>.</summary>
    After,
}

/// <summary>
/// How the context menus are put together. The menu of a node stacks the templates found for its types, from the most
/// generic one to the most specific one (<see cref="GetMenuTypes"/>) : a type deriving from
/// <see cref="FileSystem.FileSystemFile"/> keeps the built-in file items and adds its own, a type implementing
/// <see cref="IExplorerFile"/> alone starts from an empty menu. The attached properties set on the templates say how
/// their items combine.
/// </summary>
public static class ExplorerMenu
{
    #region Attached properties

    /// <summary>
    /// Id of a menu item, one of <see cref="ExplorerMenuItems"/> for the built-in ones, so that other items can be
    /// placed next to it or a handler can find it.
    /// </summary>
    public static readonly DependencyProperty IdProperty = DependencyProperty.RegisterAttached(
        "Id", typeof(string), typeof(ExplorerMenu), new PropertyMetadata(null));

    public static string? GetId(DependencyObject element) => (string?)element.GetValue(IdProperty);
    public static void SetId(DependencyObject element, string? value) => element.SetValue(IdProperty, value);

    /// <summary>
    /// The item changes the nodes (rename, copy, delete...) : a read only control leaves it out of its menus.
    /// </summary>
    public static readonly DependencyProperty IsChangingProperty = DependencyProperty.RegisterAttached(
        "IsChanging", typeof(bool), typeof(ExplorerMenu), new PropertyMetadata(false));

    public static bool GetIsChanging(DependencyObject element) => (bool)element.GetValue(IsChangingProperty);
    public static void SetIsChanging(DependencyObject element, bool value) => element.SetValue(IsChangingProperty, value);

    /// <summary>
    /// Set on the <see cref="ContextMenu"/> of a template : <see cref="ExplorerMenuMode.Extend"/> (default) adds its
    /// items to the menus of the more generic types, <see cref="ExplorerMenuMode.Replace"/> leaves them out.
    /// </summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.RegisterAttached(
        "Mode", typeof(ExplorerMenuMode), typeof(ExplorerMenu), new PropertyMetadata(ExplorerMenuMode.Extend));

    public static ExplorerMenuMode GetMode(DependencyObject element) => (ExplorerMenuMode)element.GetValue(ModeProperty);
    public static void SetMode(DependencyObject element, ExplorerMenuMode value) => element.SetValue(ModeProperty, value);

    /// <summary>
    /// Where an item goes among the ones of the more generic menus, <see cref="ExplorerMenuPlacement.End"/> by default.
    /// </summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.RegisterAttached(
        "Placement", typeof(ExplorerMenuPlacement), typeof(ExplorerMenu), new PropertyMetadata(ExplorerMenuPlacement.End));

    public static ExplorerMenuPlacement GetPlacement(DependencyObject element) => (ExplorerMenuPlacement)element.GetValue(PlacementProperty);
    public static void SetPlacement(DependencyObject element, ExplorerMenuPlacement value) => element.SetValue(PlacementProperty, value);

    /// <summary>
    /// Id of the item <see cref="ExplorerMenuPlacement.Before"/> and <see cref="ExplorerMenuPlacement.After"/> place an
    /// item next to, one of <see cref="ExplorerMenuItems"/> for a built-in one. The item goes to the end of a menu that
    /// doesn't have it.
    /// </summary>
    public static readonly DependencyProperty AnchorProperty = DependencyProperty.RegisterAttached(
        "Anchor", typeof(string), typeof(ExplorerMenu), new PropertyMetadata(null));

    public static string? GetAnchor(DependencyObject element) => (string?)element.GetValue(AnchorProperty);
    public static void SetAnchor(DependencyObject element, string? value) => element.SetValue(AnchorProperty, value);

    #endregion

    /// <summary>The item of <paramref name="items"/> with that id, null when there is none.</summary>
    public static MenuItem? Find(ItemCollection items, string id)
        => items.OfType<MenuItem>().FirstOrDefault(item => GetId(item) == id);

    /// <summary>
    /// The types whose menu templates make the menu of <paramref name="nodes"/>, from the most generic to the most
    /// specific : <see cref="object"/>, then the interfaces (the ones deriving from fewer others first, then by
    /// name), then the base classes down to the type of the nodes. For several nodes, only the types all of them
    /// share.
    /// </summary>
    public static IReadOnlyList<Type> GetMenuTypes(IReadOnlyList<IExplorerNode> nodes)
    {
        if (nodes.Count == 0)
            return [typeof(object)];

        Type type = nodes[0].GetType();
        List<Type> classes = [];
        for (Type? current = type; current != null && current != typeof(object); current = current.BaseType)
            classes.Insert(0, current);

        IEnumerable<Type> interfaces = type.GetInterfaces()
            .OrderBy(candidate => candidate.GetInterfaces().Length)
            .ThenBy(candidate => candidate.FullName, StringComparer.Ordinal);

        return [.. new[] { typeof(object) }
            .Concat(interfaces)
            .Concat(classes)
            .Where(candidate => nodes.All(candidate.IsInstanceOfType))];
    }

    /// <summary>
    /// The menu made of <paramref name="layers"/>, ordered from the most generic to the most specific : each layer's
    /// items are added where they ask to be (see <see cref="PlacementProperty"/>), a separator setting a layer apart
    /// from the ones before. The most specific layer holds the result, so its own properties apply.
    /// </summary>
    internal static ContextMenu Stack(IReadOnlyList<ContextMenu> layers)
    {
        if (layers.Count == 0)
            return new ContextMenu();

        List<List<object>> layerItems = [.. layers.Select(layer => layer.Items.Cast<object>().ToList())];
        foreach (ContextMenu layer in layers)
            layer.Items.Clear();

        ContextMenu menu = layers[^1];
        foreach (List<object> items in layerItems)
            AddLayer(menu.Items, items);

        return menu;
    }

    /// <summary>
    /// Adds the items of a layer : first the ones next to another item, then the <see cref="ExplorerMenuPlacement.Start"/>
    /// ones on top and the others at the bottom, each of these two groups set apart by a separator.
    /// </summary>
    private static void AddLayer(ItemCollection items, IReadOnlyList<object> layer)
    {
        List<object> start = [];
        List<object> end = [];

        foreach (object item in layer)
        {
            var element = item as DependencyObject;
            ExplorerMenuPlacement placement = element == null ? ExplorerMenuPlacement.End : GetPlacement(element);
            string? anchorId = element == null ? null : GetAnchor(element);
            MenuItem? anchor = anchorId == null ? null : Find(items, anchorId);

            switch (placement)
            {
                case ExplorerMenuPlacement.Before when anchor != null:
                    items.Insert(items.IndexOf(anchor), item);
                    break;
                case ExplorerMenuPlacement.After when anchor != null:
                    items.Insert(items.IndexOf(anchor) + 1, item);
                    break;
                case ExplorerMenuPlacement.Start:
                    start.Add(item);
                    break;
                default:
                    end.Add(item);
                    break;
            }
        }

        if (start.Count > 0)
        {
            items.Insert(0, new Separator());
            for (int index = start.Count - 1; index >= 0; index--)
                items.Insert(0, start[index]);
        }

        if (end.Count > 0)
        {
            items.Add(new Separator());
            foreach (object item in end)
                items.Add(item);
        }

        TrimSeparators(items);
    }

    /// <summary>Removes the separators left at an end of the menu, or right after another one.</summary>
    internal static void TrimSeparators(ItemCollection items)
    {
        for (int index = items.Count - 1; index >= 0; index--)
        {
            if (items[index] is not Separator)
                continue;

            bool isAtAnEnd = index == 0 || index == items.Count - 1;
            if (isAtAnEnd || items[index - 1] is Separator)
                items.RemoveAt(index);
        }
    }
}
