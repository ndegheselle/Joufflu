---
title: List
parent: File explorer
grand_parent: Joufflu controls
nav_order: 1
---

# List

## ExplorerList

Lists the nodes of the opened folder, directories first then by natural name order,
with each file's size. A click on a header [sorts](#sorting) on its column. Double click
a folder to open it, right click a node for its menu.

```xml
<fileExplorer:ExplorerList Source="{Binding Source}" />
```

Select several nodes as in Windows: `Ctrl` and `Shift` clicks, `Ctrl+A`, or a box drawn
from the empty space of the list (with `Ctrl` held, the box toggles the nodes it
touches). A left or right click on the empty space clears the selection.

`SelectedNodes` is read-only: bind it `OneWay`, for a status bar counting the
selection for instance. `View` gives the sorted and filtered nodes as the list
displays them.

## Extra columns

`ExtraColumns` adds columns after the ones of the list (name, modification date, size).
Each cell is bound to the node of its row, so a node type of your own shows the data it
carries: here the path every node has, and a cell template reading the parent folder.

```xml
<fileExplorer:ExplorerList Source="{Binding Source}">
    <fileExplorer:ExplorerList.ExtraColumns>
        <GridViewColumn Header="Full path" Width="260" DisplayMemberBinding="{Binding Path}" />
        <GridViewColumn Header="In folder">
            <GridViewColumn.CellTemplate>
                <DataTemplate>
                    <TextBlock Text="{Binding Parent.Name}" />
                </DataTemplate>
            </GridViewColumn.CellTemplate>
        </GridViewColumn>
    </fileExplorer:ExplorerList.ExtraColumns>
</fileExplorer:ExplorerList>
```

`Explorer` has an `ExtraColumns` of its own, handed over to its list.

## Sorting

A click on a column header sorts the list on it, a second click reverses the order; an
arrow shows the sorted column. As in Windows, directories come first in ascending order
and the whole list, directories included, is reversed in descending order. Equal values
are ordered by name, and the nodes without a value (a folder in the size column) come
after the others.

The built-in columns sort on `Name`, `ModifiedAt` and `Size`. An extra column sorts once
it names the property of the nodes it sorts on, a dotted path being allowed; a column
without one isn't sortable. Here the full path column sorts on `Path`.

```xml
xmlns:base="clr-namespace:Joufflu.FileExplorer.Controls.Base;assembly=Joufflu.FileExplorer"
```

```xml
<fileExplorer:ExplorerList Source="{Binding Source}">
    <fileExplorer:ExplorerList.ExtraColumns>
        <GridViewColumn Header="Full path" Width="260" DisplayMemberBinding="{Binding Path}"
                        base:ExplorerColumn.SortMember="Path" />
    </fileExplorer:ExplorerList.ExtraColumns>
</fileExplorer:ExplorerList>
```

`SortMember` (`Name` by default) and `SortDirection` (`Ascending`) give the sort of the
list, kept when another folder is opened: bind them to start from another order or to
remember it. A column with a `HeaderTemplate` of its own shows no arrow: the arrow is in
the default header template. In a template of yours, set
`base:ExplorerColumn.TrackSortDirection="True"` on an element: its
`ExplorerColumn.HeaderSortDirection` then follows the sort of the column of its header
(`null` when it isn't sorted on), for a trigger to show it.

```xml
<DataTemplate x:Key="MyHeaderTemplate">
    <StackPanel Orientation="Horizontal">
        <TextBlock Text="{Binding}" />
        <TextBlock x:Name="Arrow" Text="▲" Visibility="Collapsed"
                   base:ExplorerColumn.TrackSortDirection="True" />
    </StackPanel>
    <DataTemplate.Triggers>
        <Trigger SourceName="Arrow" Property="base:ExplorerColumn.HeaderSortDirection" Value="Ascending">
            <Setter TargetName="Arrow" Property="Visibility" Value="Visible" />
        </Trigger>
    </DataTemplate.Triggers>
</DataTemplate>
```

Don't bind `Column.(base:ExplorerColumn.SortDirection)` from the header instead: that
path is resolved at run time, where it fails silently.

## Filtering the nodes

`VisibleNodes` chooses the kinds of node shown: `All` by default, or `Files` /
`Directories` to keep only one. Here the list keeps only the files.

```xml
<fileExplorer:ExplorerList Source="{Binding Source}" VisibleNodes="Files" />
```
