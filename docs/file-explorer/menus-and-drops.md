---
title: Menus and drops
parent: File explorer
grand_parent: Joufflu controls
nav_order: 5
---

# Menus and drops

Add items to the built-in context menus, and choose what the controls accept dropped on
them, without rewriting what is already there.

```xml
xmlns:base="clr-namespace:Joufflu.FileExplorer.Controls.Base;assembly=Joufflu.FileExplorer"
xmlns:drop="clr-namespace:Joufflu.FileExplorer.Drop;assembly=Joufflu.FileExplorer"
```

## Stacked menus

The menu of a node is made of the menu templates of all its types, stacked from the most
generic to the most specific. To add items to the file menu, derive a node type from
`FileSystemFile` and give it a template holding only the new items:

```csharp
// A file of the disk with a menu of its own
public class ReportFile(FileInfo file, IExplorerDirectory? parent) : FileSystemFile(file, parent);

// The source creates them, and holds the command: the menu items are bound to the menu context
public class ReportFilesSource : FileSystemSource
{
    public IRelayCommand<IExplorerNode?> SendCommand { get; }

    protected override IExplorerNode CreateNode(FileSystemInfo entry, IExplorerDirectory? parent)
        => entry is FileInfo file && file.Extension == ".pdf" ? new ReportFile(file, parent) : base.CreateNode(entry, parent);
}
```

```xml
<DataTemplate x:Key="{base:ContextMenuTemplateKey local:ReportFile}">
    <ContextMenu>
        <MenuItem Header="Send by mail"
                  base:ExplorerMenu.Placement="After" base:ExplorerMenu.Anchor="OpenWith"
                  Command="{Binding Source.SendCommand}" CommandParameter="{Binding Node}" />
    </ContextMenu>
</DataTemplate>
```

The library does it too: `FileSystemSource` reads a `.zip` as a `FileSystemArchive`, a
`FileSystemFile` whose menu only holds "Extract here", placed after `OpenWith`.

{: .warning }
> A `CreateNode` returning a type of yours for every file turns the zips into that type too,
> and they lose "Extract here": leave them to `base.CreateNode`
> (`FileSystemArchive.IsArchive(file)`), or derive your type from `FileSystemArchive`.

A node type implementing `IExplorerFile` or `IExplorerDirectory` directly starts from an
empty menu: the built-in single node menus are keyed on `FileSystemFile` and
`FileSystemDirectory`, never on the interfaces.

**Order.** `object`, then the interfaces (the ones deriving from fewer others first, then
by name), then the base classes down to the type of the node. A menu of several nodes
only uses the types all of them share; the menu of the empty space uses the type of the
opened folder. The built-in menus of several nodes and of the empty space are keyed on
`object`, so they sit under every menu of those scopes.

**Replace.** `base:ExplorerMenu.Mode="Replace"` on the `ContextMenu` leaves out the menus of
the more generic types: the type gets only its own items, even when it derives from
`FileSystemFile`.

**Placement.** Each item of a template goes where its attached properties say, among the
items of the more generic menus:

| `ExplorerMenu.Placement` | Item goes |
|---|---|
| `End` (default) | At the bottom, the items of the template set apart by a separator |
| `Start` | On top, followed by a separator |
| `Before`, `After` | Next to the item whose id is `ExplorerMenu.Anchor`; at the end when the menu doesn't have it |

The built-in items have the ids of `ExplorerMenuItems`: `Rename`, `Open`,
`OpenWithDefault`, `OpenWith`, `Extract`, `OpenInExplorer`, `CopyPath`, `Copy`, `Cut`, `Paste`,
`Delete` and `NewDirectory`. Give your items an `ExplorerMenu.Id` for a more specific type
to place its own next to them, and `ExplorerMenu.IsChanging="True"` when they change the
files: a [read only](explorer.md#read-only) control leaves them out.

{: .note }
> The items are bound to the `ExplorerMenuContext` of the menu (`Node`, `Nodes`, `Source`,
> `Scope` and the built-in commands), not to the view model of the page: the menu is a
> popup outside of it. Put the commands of your items on the node or on the source.

## ContextMenuBuilding

For anything templates can't do — removing a built-in item, or a menu depending on the
screen rather than on the node type — handle `ContextMenuBuilding`. It is raised once the
templates are stacked, and bubbles, so a handler on an `Explorer` sees the menus of its
tree and list. Find the built-in items with `ExplorerMenu.Find`.

```csharp
explorer.ContextMenuBuilding += (_, e) =>
{
    // No "Copy path" in this screen
    if (ExplorerMenu.Find(e.Menu.Items, ExplorerMenuItems.CopyPath) is MenuItem item)
        e.Menu.Items.Remove(item);
};
```

A read only control removes the changing items after the handlers ran. A menu left with
no item doesn't open.

## Drop handlers

`DropHandlers` decides what a control accepts dropped on it. The handlers are asked in
order, and the first one taking the drop handles it. By default:

- `FileDropHandler` — files and directories from the disk, moved within a drive and
  copied across drives, `Ctrl` and `Shift` deciding otherwise.
- `VirtualFilesDropHandler` — files that don't exist on the disk: Outlook attachments
  and mails (saved as `.msg`), files inside a zip. Always copied, so that Outlook never
  deletes a mail it thinks has been moved.

Remove one to refuse what it takes, or add your own:

```csharp
public class TextDropHandler : ExplorerDropHandler
{
    public override bool CanDrop(ExplorerDrop drop) => drop.Data.GetDataPresent(DataFormats.UnicodeText);

    public override DragDropEffects GetEffects(ExplorerDrop drop) => DragDropEffects.Copy;

    public override Task Drop(ExplorerDrop drop)
    {
        string text = (string)drop.Data.GetData(DataFormats.UnicodeText);
        File.WriteAllText(Path.Combine(drop.Target.Path, "Dropped text.txt"), text);
        return drop.Source.Open(drop.Target);
    }
}

// in the constructor of the view
explorer.DropHandlers.Add(new TextDropHandler());
```

`ExplorerDrop` gives the dragged `Data`, the `Target` directory (the one under the
pointer, the opened one elsewhere), the `Source`, and at drop time the `Effect` chosen
(`IsMove`). `GetEffects` and `GetDefaultEffect` drive the cursor while dragging.

{: .warning }
> `CanDrop` runs on every move of the drag: check the formats, don't read the data. The
> data is only readable until the first `await` of `Drop`: read it all before. The handlers
> of an `Explorer` replace the ones of its tree and list.

`VirtualFiles.Extract(data, folder)` writes the virtual files of a drop into a folder,
for a handler of your own doing something else with Outlook mails.
