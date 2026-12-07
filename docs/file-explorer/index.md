---
title: File explorer
parent: Joufflu controls
nav_order: 5
has_children: true
---

# File explorer

A themed file explorer from the optional
[`Joufflu.FileExplorer`](https://www.nuget.org/packages/Joufflu.FileExplorer) package.

- **List** — the nodes of the opened folder, with extra columns of your own.
- **Tree** — the loaded hierarchy, folders only by default.
- **Explorer** — everything together: control bar, tree, list and a status bar.
- **Sources** — what the controls display: the disk, the disk watched live, or a source of your own.

Add the package (`dotnet add package Joufflu.FileExplorer`; it brings
`Joufflu.Feedback` along, the sources report their errors as toasts). Only the core
`Resources.xaml` needs merging: the controls' styles load from each package's
`Themes/Generic.xaml`. The snippets use these namespaces:

```xml
xmlns:fileExplorer="clr-namespace:Joufflu.FileExplorer.Controls;assembly=Joufflu.FileExplorer"
xmlns:base="clr-namespace:Joufflu.FileExplorer.Controls.Base;assembly=Joufflu.FileExplorer"
xmlns:fileSystem="clr-namespace:Joufflu.FileExplorer.FileSystem;assembly=Joufflu.FileExplorer"
xmlns:icons="clr-namespace:Joufflu.FileExplorer.Icons;assembly=Joufflu.FileExplorer"
xmlns:toolkit="clr-namespace:Joufflu.Toolkit;assembly=Joufflu"
xmlns:fonts="clr-namespace:Joufflu.Assets.Fonts;assembly=Joufflu"
```

## Sources

Every control binds a `Source`, an `IExplorerSource`: it holds the opened directory
(`Current`), the loaded hierarchy (`Root`) and the commands acting on the nodes.
`FileSystemSource` reads a folder of this machine:

```csharp
// using Joufflu.FileExplorer.Nodes; and Joufflu.FileExplorer.FileSystem; — toasts is an injected IToastService, null is accepted
public IExplorerSource Source { get; }
// in the constructor, where toasts is in scope
Source = new FileSystemSource(@"C:\Projects", toasts);
// ...
await Source.Open();
```

Controls sharing the same source stay in sync: selecting a folder in the tree, double
clicking one in the list or using the breadcrumb opens it for all of them.

{: .note }
> `FileSystemSource` hands copying, moving, renaming and deleting over to the Windows
> shell, so they come with its progress window, its "replace or skip" prompt and its
> recycle bin.

`FileSystemWatcherSource` reads the same disk and keeps up with it, and a source of
your own displays whatever you hand over — see [sources](sources.md).

## Nodes

A source hands over `IExplorerNode`s: a `Name`, a `Path`, a `ModifiedAt` and the
`Parent` directory. `IExplorerDirectory` adds its `Children` and its `DirectoryTree` (itself and its ancestors, for
the breadcrumb), `IExplorerFile` a `Size`.
`FileSystemFile` and `FileSystemDirectory` implement them for the disk, a `.zip` being a
`FileSystemArchive` (a file with an archive icon and "Extract here" in its menu), and a type of
your own is displayed like the others — see
[virtual nodes](sources.md#virtual-nodes).

## Interactions

Both the list and the tree come with:

- **Context menus** — keyed on the node type and [stacked](menus-and-drops.md#stacked-menus)
  from the most generic type to the most specific, so a type deriving from `FileSystemFile`
  only declares the items it adds.
- **Drag and drop** — between the controls, and with the Windows explorer. As in Windows,
  a drop moves the files within a drive and copies them onto another drive; `Ctrl` forces
  a copy, `Shift` a move, and the cursor shows which one will happen. Outlook attachments
  and mails, and files inside a zip, are copied too; other data takes a
  [drop handler](menus-and-drops.md#drop-handlers).
- **Shortcuts** — `F2` renames (while renaming, `Tab` validates the name and goes on with the next node, `Shift+Tab` the previous one), `Ctrl+C` / `Ctrl+X` / `Ctrl+V` copy, cut and paste, `Delete` removes.
- **History** — `Alt+Left` / `Alt+Right` and the side buttons of the mouse go back and forward
  through the opened folders, as the buttons of the control bar do. The history belongs to the
  source: every control sharing it goes back the same way. A folder gone since is skipped.
- **`VisibleNodes`** — the kinds of node shown: `All`, `Files` or `Directories`.
- **`IsReadOnly`** — browse and open only, see [read only](explorer.md#read-only).

## Language

The texts of the explorer (menus, columns, status bar, notifications, "New folder" and
"File - Copy" names) are in English or French, following
`LocalizationManager.Instance.Culture`. Your app can add another language or reword
a text without changing the package — see [localization](../themes/localization.md).
