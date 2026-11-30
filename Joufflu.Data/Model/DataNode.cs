using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Joufflu.Data.Converters;
using Joufflu.Data.Localization;
using Newtonsoft.Json.Linq;

namespace Joufflu.Data.Model;

public enum EnumDataType
{
    String,
    Integer,
    Number,
    Boolean,
    TimeSpan,
    DateTime,
    Choice,
    Array,
    Object
}

[TypeConverter(typeof(DataNodeTypeConverter))]
public abstract partial class DataNode : ObservableObject, INotifyDataErrorInfo
{
    [ObservableProperty]
    private string? _key;

    /// <summary>Why [Key] is refused, null when it is fine.</summary>
    private string? _keyError;

    partial void OnKeyChanged(string? value)
    {
        OnPropertyChanged(nameof(Label));
        // An array keys its items by their index, unique by construction: checking them would make
        // re-keying a large array after a removal quadratic.
        if (Parent is DataObject parent)
            ValidateKeys(parent.Properties);
        OnChanged();
    }

    /// <summary>
    /// Whether the children are shown. Values have it too, so a tree binds it on every row without
    /// a binding error.
    /// </summary>
    [ObservableProperty]
    private bool _isExpanded = true;

    public EnumDataType Type { get; private set; }
    /// <summary>Whether the schema takes null on top of the type it calls for.</summary>
    public bool IsNullable { get; set; }
    /// <summary>Whether the parent object requires the node: it then cannot be undefined.</summary>
    public bool IsRequired { get; set; }
    public bool CanEditKey { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsArrayItem))]
    private IDataParent? _parent;

    /// <summary>Whether the node is an array item, the only kind <see cref="Controls.DataFill"/> removes.</summary>
    public bool IsArrayItem => Parent is DataArray;
    public string? Description { get; set; }

    /// <summary>What the schema calls the node (its <c>title</c>), null to go by its key.</summary>
    public string? Title { get; set; }

    /// <summary>The name a form shows the node under : its title, or its key.</summary>
    public string? Label => Title ?? Key;

    /// <summary>
    /// Whether the node is forced from the manual list, an object or an array then leaving its children out.
    /// Leaving manual mode puts a <see cref="DataValue"/> its editor can't hold back to its default.
    /// </summary>
    [ObservableProperty]
    private bool _isManual;

    /// <summary>
    /// The entry picked while in manual mode. Picking one also sets <see cref="DataValue.Value"/> to it.
    /// </summary>
    [ObservableProperty]
    private DataManualValue? _manualEntry;

    partial void OnIsManualChanged(bool value)
    {
        OnManualModeChanged(value);
        OnChanged();
    }

    partial void OnManualEntryChanged(DataManualValue? value)
    {
        OnManualEntryPicked(value);
        OnChanged();
    }

    /// <summary>Called when [IsManual] changes.</summary>
    protected virtual void OnManualModeChanged(bool isManual) { }

    /// <summary>Called when [ManualEntry] changes.</summary>
    protected virtual void OnManualEntryPicked(DataManualValue? entry) { }

    public DataNode(EnumDataType type, string? key)
    {
        Type = type;
        Key = key;
    }

    public abstract JToken? ToToken();

    /// <summary>
    /// What manual mode writes: nothing when nothing is picked, undefined included, as it writes
    /// what it is pointed at and no more.
    /// </summary>
    protected JToken? ManualToken() => ManualEntry is null or DataUndefined
        ? null
        : DataValue.TokenOf(ManualEntry.Value);

    /// <summary>
    /// Raised when the data of the node or of anything under it changes : a key, a value, the manual mode or entry,
    /// an array template, children added or removed. Not when a node is expanded, flagged for a duplicate key or
    /// moved to another parent, which change no data.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>Raises <see cref="Changed"/> on the node and on every parent up to the root.</summary>
    protected void OnChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
        (Parent as DataNode)?.OnChanged();
    }

    #region Errors

    public virtual bool HasErrors => _keyError is not null;

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>
    /// The key error belongs to [Key] alone: reporting it as an error of the whole node (a null or
    /// empty name) would flag every <c>{Binding}</c> on the node, the tree's row presenters included.
    /// </summary>
    public virtual IEnumerable GetErrors(string? propertyName)
    {
        if (_keyError is not null && propertyName == nameof(Key))
            return new[] { _keyError };
        return Array.Empty<string>();
    }

    /// <summary>Tells the bindings on [propertyName] to read its errors again.</summary>
    protected void OnErrorsChanged(string propertyName)
    {
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
        OnPropertyChanged(nameof(HasErrors));
    }

    /// <summary>
    /// Flags every node of [siblings] whose key another one already uses. JSON keys are case
    /// sensitive, so is the comparison; a node without a key writes nothing and clashes with none.
    /// </summary>
    internal static void ValidateKeys(IReadOnlyList<DataNode> siblings)
    {
        // Run on every object of a loaded file: a single set, a second one only once a key clashes.
        HashSet<string> keys = new(siblings.Count, StringComparer.Ordinal);
        HashSet<string>? duplicates = null;
        foreach (DataNode node in siblings)
        {
            if (node.Key is not null && !keys.Add(node.Key))
                (duplicates ??= new(StringComparer.Ordinal)).Add(node.Key);
        }

        foreach (DataNode node in siblings)
            node.SetKeyError(node.Key is not null && duplicates?.Contains(node.Key) == true
                ? DataTexts.Format(DataTexts.KeyAlreadyUsed, node.Key)
                : null);
    }

    /// <summary>
    /// Lets the node go once its parent removed it: it no longer raises <see cref="Changed"/> on
    /// that parent, and out of any parent it has no sibling to clash with.
    /// </summary>
    internal void Detach()
    {
        Parent = null;
        SetKeyError(null);
    }

    private void SetKeyError(string? error)
    {
        if (_keyError == error)
            return;

        _keyError = error;
        OnErrorsChanged(nameof(Key));
    }

    #endregion

    /// <summary>
    /// A deep copy of the node, values included. The copy stands on its own: it belongs to no
    /// <see cref="Parent"/> until one takes it.
    /// </summary>
    public abstract DataNode Clone();

    /// <summary>An empty node of [type]: an object without properties, an array without template, a value at its default.</summary>
    public static DataNode Create(EnumDataType type, string key) => type switch
    {
        EnumDataType.Object => new DataObject(key),
        EnumDataType.Array => new DataArray(key, null),
        _ => new DataValue(type, key, [])
    };
}

public interface IDataParent
{
    /// <summary>The nodes whose keys share this parent's scope.</summary>
    IEnumerable<DataNode> Children { get; }

    void Remove(DataNode node);
}

/// <summary>
/// The children of an object or an array. Clearing removes them one by one: the reset a plain
/// clear raises does not tell which nodes left, and their parent has to detach each of them.
/// </summary>
public class DataNodeCollection : ObservableCollection<DataNode>
{
    /// <summary>The object or array the children belong to, which a change of the collection is about.</summary>
    internal DataNode? Owner { get; set; }

    protected override void ClearItems()
    {
        while (Count > 0)
            RemoveAt(Count - 1);
    }
}
