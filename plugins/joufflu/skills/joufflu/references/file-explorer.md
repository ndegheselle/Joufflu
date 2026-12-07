# File explorer (`Joufflu.FileExplorer`)

Needs `Joufflu.Feedback` too (sources report errors as toasts).

Texts (menus, columns, status bar, toasts, "New folder" / "File - Copy" names) are English or
French following `LocalizationManager.Instance.Culture`; keys in
`Joufflu.FileExplorer/Localization/Strings.resx`, other languages added by the app — see
`theming.md`, Localization. `{localization:ExplorerText Key}` (namespace
`Joufflu.FileExplorer.Localization`) gives the same texts in your own menus.

```xml
xmlns:fileExplorer="clr-namespace:Joufflu.FileExplorer.Controls;assembly=Joufflu.FileExplorer"
xmlns:base="clr-namespace:Joufflu.FileExplorer.Controls.Base;assembly=Joufflu.FileExplorer"
xmlns:fileSystem="clr-namespace:Joufflu.FileExplorer.FileSystem;assembly=Joufflu.FileExplorer"
xmlns:icons="clr-namespace:Joufflu.FileExplorer.Icons;assembly=Joufflu.FileExplorer"
```

```csharp
using Joufflu.FileExplorer.Nodes;       // IExplorerSource, IExplorerNode, IExplorerDirectory, IExplorerFile
using Joufflu.FileExplorer.FileSystem;  // FileSystemSource, FileSystemWatcherSource, FileSystemFile, FileSystemDirectory
```

## Controls

All bind a `Source` (`IExplorerSource`). Controls sharing one source stay in sync
(selecting in the tree, double-clicking in the list or using the breadcrumb opens the
folder for all).

| Control | Shows |
|---|---|
| `Explorer` | Everything: control bar (breadcrumb), tree, list, status bar. Has `ExtraColumns` (passed to its list) |
| `ExplorerList` | Nodes of the opened folder (folders first, natural order, size column). Multi-selection: Ctrl/Shift click, Ctrl+A, box drawn from empty space (Ctrl toggles). `SelectedNodes` read-only (bind `OneWay`), `View` = sorted/filtered nodes, `ExtraColumns`. Header click sorts (again: reverses), like Windows: directories first ascending, all reversed descending, ties by name, missing values last. `SortMember` (default `Name`), `SortDirection` (bindable); built-in columns `Name`/`ModifiedAt`/`Size`; an extra column sorts with `base:ExplorerColumn.SortMember="Prop"` (dotted path ok), else not sortable; `ExplorerColumn.SortDirection` (read-only) on the column; in a custom `HeaderTemplate` set `base:ExplorerColumn.TrackSortDirection="True"` on an element and trigger on its `base:ExplorerColumn.HeaderSortDirection` (a binding on `Column.(base:ExplorerColumn.SortDirection)` fails silently at run time) |
| `ExplorerTree` | Loaded hierarchy; folders only by default. Select opens, double-click expands |
| `ExplorerControlBar` | Breadcrumb/navigation bar alone: back, forward, parent folder buttons, breadcrumb, copy path of the opened folder button (also in read only). `BackCommand`, `ForwardCommand` for a custom template |

`VisibleNodes`: `All`, `Files`, `Directories` (tree default `Directories`, list default `All`).

`IsReadOnly` (all controls, inherited from `Explorer` to its tree and list): browse and open
only. Rename, copy, cut, paste, delete, new folder, "Extract here", drop and drag out are off; their
shortcuts do nothing and their menu items are removed, in custom menus too when bound to
the `ExplorerMenuContext` commands (`ExplorerMenuContext.IsReadOnly` tells a custom menu).
"Copy path" stays. Custom items that change files: set `base:ExplorerMenu.IsChanging="True"`.

```xml
<fileExplorer:Explorer Source="{Binding Source}" />

<fileExplorer:ExplorerList Source="{Binding Source}" VisibleNodes="Files">
    <fileExplorer:ExplorerList.ExtraColumns>
        <GridViewColumn Header="Full path" Width="260" DisplayMemberBinding="{Binding Path}" />
    </fileExplorer:ExplorerList.ExtraColumns>
</fileExplorer:ExplorerList>
```

Built in: per-node-type context menus, drag and drop (between controls and with Windows
Explorer; like Windows, a drop moves within a drive and copies across drives, `Ctrl` forces
a copy, `Shift` a move), shortcuts `F2` rename (in the box, `Tab`/`Shift+Tab` validate then rename the next/previous node in display order, `ExplorerNodeRename.Next`; the list selects and scrolls to it, protected virtual `RevealNode` for a custom control), `Ctrl+C`/`Ctrl+X`/`Ctrl+V`, `Delete`. Navigation history per source
(shared by the controls on it, read only ones too): `Alt+Left`/`Alt+Right`, mouse side buttons,
bar buttons; folders gone since are skipped, reopening the current folder records nothing.

## Sources

```csharp
// toasts: an IToastService (null accepted)
public IExplorerSource Source { get; }
// in the constructor, where toasts is in scope
Source = new FileSystemSource(@"C:\Projects", toasts);
await Source.Open();   // must be called to load the root
```

- `FileSystemSource`: snapshot of a folder (loads two levels ahead). Copy/move/rename/delete
  go through the Windows shell (progress window, conflict prompt, recycle bin). External
  changes appear when the folder is reopened.
- `FileSystemWatcherSource`: same, watching the disk live. It is `IDisposable`: dispose it
  (e.g. when the page closes) to stop watching.
- `IExplorerSource`: `Root`, `Current`, `Open()`, `Open(node)`,
  `Transfer(paths, target, isMove)`, and plain operations `Rename(node, name)`,
  `Remove(nodes)`, `CreateDirectory(parent)`, `Copy(nodes)`, `Cut(nodes)`, `Paste(target)`,
  `CanPaste()` — no commands, the controls build them. Implement it for a non-disk source.

`FileSystemSource` extension points (protected virtual): `OpenDirectory`,
`ApplyDirectory(directory, DirectoryRead)`, `CreateNode(FileSystemInfo, parent)`, `OpenFile`, plus
`public virtual Open(node)`. Opening reads the disk off the UI thread (`ReadDirectory`), then
calls `ApplyDirectory` on the UI thread for the directory and each sub directory read with it.

## Nodes

`IExplorerNode`: `Name`, `Path`, `ModifiedAt`, `Parent` (`IExplorerDirectory?`).
`IExplorerDirectory` adds `Children` and `DirectoryTree` (itself and its ancestors, for the
breadcrumb); `IExplorerFile` adds `Size`. Disk implementations:
`FileSystemFile`, `FileSystemDirectory`, and `FileSystemArchive : FileSystemFile` for `.zip`
(`FileSystemArchive.IsArchive(FileInfo)`; archive icon; its menu template adds only "Extract here" after
`OpenWith`). `FileSystemSource.Extract(IExplorerFile)` is public. A `CreateNode` override returning its own
type for every file must leave zips to `base.CreateNode` (or derive from `FileSystemArchive`) to keep it.

Custom (virtual) nodes: implement `IExplorerNode` (or the file/directory interfaces) and add
them from an overridden `ApplyDirectory`:

```csharp
public class VirtualFilesSource : FileSystemSource
{
    public VirtualFilesSource(string root, IToastService? toasts) : base(root, toasts) { }

    protected override void ApplyDirectory(IExplorerDirectory directory, DirectoryRead read)
    {
        base.ApplyDirectory(directory, read);
        directory.Children.Add(new VirtualFile(directory, "notes.md"));
    }
}
```

## Templates and context menus

Node visuals are implicit `DataTemplate`s keyed by node type; redeclare one in a control's
`Resources` to replace it there only. Context menus are `DataTemplate`s keyed with
`{base:ContextMenuTemplateKey local:MyNode}`; their `DataContext` is an
`ExplorerMenuContext` (`Source`, `Node`, `Nodes`, and the item commands `OpenCommand`,
`CopyCommand`, `CutCommand`, `PasteCommand`, `RemoveCommand`, `CreateDirectoryCommand`,
`BeginRenameCommand`, plus the disk-only `OpenInExplorerCommand`, `OpenWithDefaultCommand`,
`OpenWithCommand` (Windows "Open with" dialog), `ExtractCommand` (zip into a folder named after it, next to it; toasts; half-filled folder deleted on error),
`CopyPathCommand`). The templates of all the node's types are stacked (see "Adding menu
items" below); the built-in single-node menus are keyed on `FileSystemDirectory`/`FileSystemFile`,
so a custom type implementing the interfaces directly has no single-node menu until you key
one on its type (multi-selection and empty-area menus are keyed on `object`).

```xml
<fileExplorer:Explorer Source="{Binding Source}">
    <fileExplorer:Explorer.Resources>
        <!-- System icons instead of font icons -->
        <DataTemplate DataType="{x:Type fileSystem:FileSystemFile}">
            <StackPanel Orientation="Horizontal" toolkit:Spacing.Gap="4">
                <Image Width="16" Height="16"
                       Source="{Binding Converter={x:Static icons:ExplorerIconConverter.Small}}" />
                <TextBlock Text="{Binding Name}" />
            </StackPanel>
        </DataTemplate>

        <DataTemplate x:Key="{base:ContextMenuTemplateKey local:VirtualFile}">
            <ContextMenu>
                <MenuItem Header="Copy path" Command="{Binding CopyPathCommand}"
                          CommandParameter="{Binding Node}" />
            </ContextMenu>
        </DataTemplate>
    </fileExplorer:Explorer.Resources>
</fileExplorer:Explorer>
```

An `ExtraColumns` column is shared by every row: for a cell bound to a property only a custom
node type has, pick the template by node type with a `DataTemplateSelector` on
`CellTemplateSelector` (an empty `DataTemplate` for the other rows), so the binding never runs
on nodes lacking the property.

## Adding menu items and drop handlers

Prefer these to rewriting a whole menu template. Namespaces `Joufflu.FileExplorer.Controls.Base`
(`base:`) and `Joufflu.FileExplorer.Drop`.

**Stacked menus.** The menu of a node stacks the `ContextMenuTemplateKey` templates of all its
types, generic → specific: `object`, interfaces (fewer base interfaces first, then name), base
classes down to the node type. Several nodes: only the types all share. To add items to the file
menu, derive from `FileSystemFile` (create it in an overridden `FileSystemSource.CreateNode`) and
key a template holding only the new items:

```xml
<DataTemplate x:Key="{base:ContextMenuTemplateKey local:ReportFile}">
    <ContextMenu>  <!-- base:ExplorerMenu.Mode="Replace" to drop the more generic menus -->
        <MenuItem Header="Send by mail"
                  base:ExplorerMenu.Placement="After" base:ExplorerMenu.Anchor="OpenWith"
                  Command="{Binding Source.SendCommand}" CommandParameter="{Binding Node}" />
    </ContextMenu>
</DataTemplate>
```

- A type implementing `IExplorerFile`/`IExplorerDirectory` directly starts from an empty single-node
  menu (built-ins are keyed on `FileSystemFile`/`FileSystemDirectory`, never on the interfaces);
  the `object`-keyed multi-selection and empty-area menus always stack under custom ones unless
  `Mode="Replace"`.
- Attached on items: `ExplorerMenu.Placement` (`End` default, after a separator; `Start`;
  `Before`/`After` + `ExplorerMenu.Anchor` id, missing anchor → end), `ExplorerMenu.Id`,
  `ExplorerMenu.IsChanging` (removed when read only). Built-in ids: `ExplorerMenuItems.Rename`,
  `Open`, `OpenWithDefault`, `OpenWith`, `Extract`, `OpenInExplorer`, `CopyPath`, `Copy`, `Cut`, `Paste`,
  `Delete`, `NewDirectory`.
- Items bind to the `ExplorerMenuContext` (`Node`, `Nodes`, `Source`, `Scope`), never the page's
  view model (the menu is a popup): put item commands on the node or the source.
- `ContextMenuBuilding` (routed, bubbles): `e.Menu`, `e.Context`; for removals and per-screen
  changes, e.g. `ExplorerMenu.Find(e.Menu.Items, ExplorerMenuItems.CopyPath)`. Read-only removal
  runs after it; an empty menu doesn't open.
- `DropHandlers` (`ObservableCollection<ExplorerDropHandler>`, first `CanDrop` wins): default
  `FileDropHandler` (paths; move within a drive, copy across) then `VirtualFilesDropHandler`
  (Outlook attachments/mails as `.msg`, zip contents; copy only). Override `CanDrop` (cheap,
  every drag move), `Drop` (read `drop.Data` before the first `await`), optionally `GetEffects`
  / `GetDefaultEffect`. `ExplorerDrop`: `Data`, `Target`, `Source`, `Effect`, `IsMove`.
  An `Explorer`'s handlers replace its parts' handlers. `VirtualFiles.Extract(data, folder)`
  writes the virtual files of a drop to disk.
