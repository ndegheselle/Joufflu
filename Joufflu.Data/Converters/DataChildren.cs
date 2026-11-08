using System.Collections;
using System.Globalization;
using System.Windows.Data;
using CommunityToolkit.Mvvm.Input;
using Joufflu.Data.Model;
// System.Windows carries a DataObject of its own; the tree's node is the one meant here.
using DataObject = Joufflu.Data.Model.DataObject;

namespace Joufflu.Data.Converters;

/// <summary>
/// The children an object or an array shows in the tree: none while it is forced, the manual
/// entry standing for the whole of it.
/// <para>Bound to the node and to <see cref="DataNode.IsManual"/>, in that order.</para>
/// </summary>
public class DataChildrenConverter : IMultiValueConverter
{
    /// <summary>Whether the children are followed by the row that adds one, for the views that edit.</summary>
    public bool WithAddRow { get; set; }

    public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.ElementAtOrDefault(1) is true)
            return null;

        object? node = values.ElementAtOrDefault(0);
        IEnumerable? children = node switch
        {
            DataArray array => array.Values,
            DataObject obj => obj.Properties,
            _ => null
        };
        if (children is null || !WithAddRow)
            return children;

        object addRow = node is DataArray parentArray
            ? new DataArrayAddRow(parentArray)
            : new DataObjectAddRow((DataObject)node!);
        return new CompositeCollection { new CollectionContainer { Collection = children }, addRow };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException($"{nameof(DataChildrenConverter)} only hides the children.");
}

/// <summary>The last row of an array in the tree, adding an item from the template or of a picked type.</summary>
public partial class DataArrayAddRow(DataArray array)
{
    public DataArray Array { get; } = array;

    /// <summary>Never expands: there only for the tree, which binds it on every row.</summary>
    public bool IsExpanded { get; set; }

    [RelayCommand]
    private void AddFromTemplate() => Array.AddFromTemplate();

    [RelayCommand]
    private void AddOfType(DataAddChoice choice)
    {
        DataNode item = choice.Create("");
        Array.Add(item);
    }
}

/// <summary>The last row of an object in the tree, adding a property of a picked type under a free key.</summary>
public partial class DataObjectAddRow(DataObject obj)
{
    public DataObject Object { get; } = obj;

    /// <summary>Never expands: there only for the tree, which binds it on every row.</summary>
    public bool IsExpanded { get; set; }

    [RelayCommand]
    private void Add(DataAddChoice choice)
    {
        string key = Object.UniqueKey("key");
        DataNode property = choice.Create(key);
        Object.Add(property);
    }
}

/// <summary>
/// What the add rows offer : a type, and for a string the way it is typed. A path is a string
/// typed with <see cref="EnumDataInput.File"/>, as a schema writes it, not a type of its own.
/// </summary>
public record DataAddChoice(EnumDataType Type, EnumDataInput Input = EnumDataInput.Text)
{
    public static IReadOnlyList<DataAddChoice> All { get; } =
    [
        new(EnumDataType.String),
        new(EnumDataType.String, EnumDataInput.File),
        new(EnumDataType.Integer),
        new(EnumDataType.Number),
        new(EnumDataType.Boolean),
        new(EnumDataType.TimeSpan),
        new(EnumDataType.DateTime),
        new(EnumDataType.Choice),
        new(EnumDataType.Array),
        new(EnumDataType.Object),
    ];

    public string Name => Controls.DataIcon.NameOf(Type, Input);

    /// <summary>An empty node of the choice under [key], see <see cref="DataNode.Create"/>.</summary>
    public DataNode Create(string key)
    {
        if (Input == EnumDataInput.Text)
            return DataNode.Create(Type, key);
        return new DataValue(Type, key, []) { Input = Input };
    }
}
