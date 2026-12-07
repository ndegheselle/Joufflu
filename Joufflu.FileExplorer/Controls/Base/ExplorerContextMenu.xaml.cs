using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using CommunityToolkit.Mvvm.Input;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Controls.Base
{
    public enum MenuScope { Single, Multiple, None }

    /// <summary>
    /// Resource key of the context menu template of a data type.
    /// Inherits <see cref="ComponentResourceKey"/> because the templates live in the theme dictionary of the library
    /// (Themes/Generic.xaml) : a resource lookup only reaches a theme dictionary for a Type or a ComponentResourceKey
    /// key, any other key would only be found by a consumer merging the dictionaries into its own resources.
    /// </summary>
    public sealed class ContextMenuTemplateKey : ComponentResourceKey, IEquatable<ContextMenuTemplateKey>
    {
        /// <summary>Type name declared in XAML, resolved in <see cref="ProvideValue"/>.</summary>
        private readonly string? _typeName;

        public ContextMenuTemplateKey()
        {
            // Points the lookup at the theme dictionary of this assembly.
            TypeInTargetAssembly = typeof(ContextMenuTemplateKey);
        }

        public ContextMenuTemplateKey(Type dataType) : this() { DataType = dataType; }

        public ContextMenuTemplateKey(string typeName) : this() { _typeName = typeName; }

        public Type? DataType { get; private set; }

        public MenuScope Scope { get; set; } = MenuScope.Single;

        public override object ProvideValue(IServiceProvider sp)
        {
            // Resolves the type name declared in XAML
            if (DataType == null && _typeName != null)
                DataType = (sp.GetService(typeof(IXamlTypeResolver)) as IXamlTypeResolver)?.Resolve(_typeName);

            return this;
        }

        public bool Equals(ContextMenuTemplateKey? o) => o is not null && o.DataType == DataType && o.Scope == Scope;
        public override bool Equals(object? o) => Equals(o as ContextMenuTemplateKey);
        public override int GetHashCode() => HashCode.Combine(DataType, Scope);
    }

    /// <summary>
    /// Data context of the context menus of an <see cref="ExplorerNodesControl"/> : the commands of the menu items,
    /// run on the source, and the nodes the menu was opened on.
    /// </summary>
    public partial class ExplorerMenuContext
    {
        public IExplorerSource? Source { get; }

        /// <summary>
        /// Starts renaming the node given as a parameter in the control the menu was opened in : the name is typed
        /// where the node is displayed, see <see cref="ExplorerNodesControl.BeginRenameCommand"/>.
        /// </summary>
        public ICommand BeginRenameCommand { get; }

        /// <summary>
        /// Nodes the menu acts on : the one it was opened on first, followed by the rest of the selection when that
        /// node is part of it.
        /// </summary>
        public IReadOnlyList<IExplorerNode> Nodes { get; }

        /// <summary>
        /// Node the menu was opened on, null when multiple nodes are selected.
        /// </summary>
        public IExplorerNode? Node => Nodes.Count == 1 ? Nodes[0] : null;

        /// <summary>
        /// The control the menu was opened in is read only (see <see cref="ExplorerControl.IsReadOnly"/>) : the
        /// commands changing the nodes can't execute.
        /// </summary>
        public bool IsReadOnly { get; }

        /// <summary>
        /// The menu the context is for : of a single node, of several, or of the opened folder
        /// (<see cref="MenuScope.None"/>, opened from the empty space of a control, <see cref="Node"/> being that
        /// folder).
        /// </summary>
        public MenuScope Scope { get; init; } = MenuScope.Single;

        public ExplorerMenuContext(IExplorerSource? source, ICommand beginRenameCommand, IReadOnlyList<IExplorerNode> nodes)
            : this(source, beginRenameCommand, nodes, false)
        {
        }

        public ExplorerMenuContext(
            IExplorerSource? source,
            ICommand beginRenameCommand,
            IReadOnlyList<IExplorerNode> nodes,
            bool isReadOnly)
        {
            BeginRenameCommand = beginRenameCommand;
            Source = source;
            Nodes = nodes;
            IsReadOnly = isReadOnly;
        }

        /// <summary>
        /// Removes the items running a command that changes the nodes (rename, copy, cut, paste, delete, new
        /// directory, extract) or marked <see cref="ExplorerMenu.IsChangingProperty"/>, from a menu of ours or of the app alike, then the separators left at an end or doubled.
        /// </summary>
        internal void RemoveChangingItems(ItemCollection items)
        {
            ICommand[] changing =
            [
                BeginRenameCommand, CopyCommand, CutCommand, PasteCommand, RemoveCommand, CreateDirectoryCommand, ExtractCommand,
            ];
            // A menu just loaded from its template hasn't resolved its bindings yet : the items bound to this context
            // are recognized by the path of their binding, the others by the command they were given.
            string[] changingPaths =
            [
                nameof(BeginRenameCommand), nameof(CopyCommand), nameof(CutCommand),
                nameof(PasteCommand), nameof(RemoveCommand), nameof(CreateDirectoryCommand), nameof(ExtractCommand),
            ];

            bool IsChanging(MenuItem item)
                => ExplorerMenu.GetIsChanging(item)
                    || changing.Contains(item.Command)
                    || changingPaths.Contains(BindingOperations.GetBinding(item, MenuItem.CommandProperty)?.Path?.Path);

            foreach (MenuItem item in items.OfType<MenuItem>().Where(IsChanging).ToList())
                items.Remove(item);

            ExplorerMenu.TrimSeparators(items);
        }

        #region Operations of the source

        [RelayCommand]
        private async Task Open(IExplorerNode? node)
        {
            if (Source != null && node != null)
                await Source.Open(node);
        }

        private bool CanChange() => !IsReadOnly;

        /// <summary>Copies the nodes the menu was opened on.</summary>
        [RelayCommand(CanExecute = nameof(CanChange))]
        private void Copy() => Source?.Copy(Nodes);

        /// <summary>Cuts the nodes the menu was opened on.</summary>
        [RelayCommand(CanExecute = nameof(CanChange))]
        private void Cut() => Source?.Cut(Nodes);

        /// <summary>Removes the nodes the menu was opened on.</summary>
        [RelayCommand(CanExecute = nameof(CanChange))]
        private async Task Remove()
        {
            if (Source != null)
                await Source.Remove(Nodes);
        }

        [RelayCommand(CanExecute = nameof(CanPaste))]
        private async Task Paste(IExplorerDirectory? target)
        {
            if (Source != null)
                await Source.Paste(target);
        }

        private bool CanPaste() => !IsReadOnly && Source?.CanPaste() == true;

        [RelayCommand(CanExecute = nameof(CanChange))]
        private void CreateDirectory(IExplorerDirectory? parent) => Source?.CreateDirectory(parent);

        #endregion

        #region Operations of the disk

        // Only a disk source knows where its nodes are in the Windows explorer : the items are disabled for others.
        private FileSystemSource? DiskSource => Source as FileSystemSource;

        private bool IsOnDisk() => DiskSource != null;

        [RelayCommand(CanExecute = nameof(IsOnDisk))]
        private void OpenInExplorer(IExplorerNode? node)
        {
            if (node != null)
                DiskSource?.OpenInExplorer(node);
        }

        [RelayCommand(CanExecute = nameof(IsOnDisk))]
        private void OpenWithDefault(IExplorerFile? file)
        {
            if (file != null)
                DiskSource?.OpenWithDefault(file);
        }

        [RelayCommand(CanExecute = nameof(IsOnDisk))]
        private void OpenWith(IExplorerFile? file)
        {
            if (file != null)
                DiskSource?.OpenWith(file);
        }

        /// <summary>Extracts an archive next to it, see <see cref="FileSystemSource.Extract"/>.</summary>
        [RelayCommand(CanExecute = nameof(CanExtract))]
        private async Task Extract(IExplorerFile? archive)
        {
            if (archive != null && DiskSource != null)
                await DiskSource.Extract(archive);
        }

        private bool CanExtract(IExplorerFile? archive) => IsOnDisk() && CanChange() && archive is FileSystemArchive;

        [RelayCommand(CanExecute = nameof(IsOnDisk))]
        private void CopyPath(IExplorerNode? node)
        {
            if (node != null)
                DiskSource?.CopyPath(node);
        }

        #endregion
    }
}
