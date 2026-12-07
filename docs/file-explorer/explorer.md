---
title: Explorer
parent: File explorer
grand_parent: Joufflu controls
nav_order: 3
---

# Explorer

## Explorer

Everything together: the control bar with the breadcrumb of the opened path, the tree
of the loaded hierarchy next to the list of the opened folder, and a status bar
counting its items and the selected ones.

```xml
<fileExplorer:Explorer Source="{Binding Source}" />
```

The parts share the `Source` of the explorer, which is what keeps them in sync.
`ExtraColumns` is handed over to its list, see
[extra columns](list.md#extra-columns).

Each part is a control of its own, to lay out differently: `ExplorerControlBar` (the
breadcrumb, each folder reopened by a click, back and forward buttons, a button up to the
parent folder and one copying the path of the opened folder),
[`ExplorerTree`](tree.md) and [`ExplorerList`](list.md), bound to the same source.

```xml
<fileExplorer:ExplorerControlBar Source="{Binding Source}" />
```

## Read only

`IsReadOnly="True"` keeps browsing and opening, and turns off everything that changes
the files or carries them elsewhere: rename, copy, cut, paste, delete, new folder,
"Extract here", dropping and dragging out. Their menu items are removed (in your own menus too, when
they run the `ExplorerMenuContext` commands) and their shortcuts do nothing. "Copy
path" stays, it only copies text.

```xml
<fileExplorer:Explorer Source="{Binding Source}" IsReadOnly="True" />
```

It is inherited: set on an `Explorer`, it applies to its tree and list. Set it on an
`ExplorerList` or an `ExplorerTree` alone to protect only that one.

## Custom node template

The node visuals are implicit templates keyed by node type: redeclaring one in the
resources of a control replaces it there only. Here `ExplorerIconConverter` trades the
font icons for the icons the system associates with each file type.

```xml
<fileExplorer:Explorer Source="{Binding Source}">
    <fileExplorer:Explorer.Resources>
        <DataTemplate x:Key="NodeWithSystemIcon">
            <StackPanel Orientation="Horizontal" toolkit:Spacing.Gap="4">
                <Image Width="16" Height="16"
                       Source="{Binding Converter={x:Static icons:ExplorerIconConverter.Small}}" />
                <TextBlock Text="{Binding Name}" />
            </StackPanel>
        </DataTemplate>
        <!-- Replaces the implicit template of the node type, in this control only -->
        <DataTemplate DataType="{x:Type fileSystem:FileSystemFile}">
            <ContentPresenter Content="{Binding}" ContentTemplate="{StaticResource NodeWithSystemIcon}" />
        </DataTemplate>
        <DataTemplate DataType="{x:Type fileSystem:FileSystemDirectory}">
            <ContentPresenter Content="{Binding}" ContentTemplate="{StaticResource NodeWithSystemIcon}" />
        </DataTemplate>
    </fileExplorer:Explorer.Resources>
</fileExplorer:Explorer>
```

## Virtual nodes

A source hands over the nodes it wants, of the disk or of the application, and a node
type of your own is templated like the others — see
[virtual nodes](sources.md#virtual-nodes).
