# Toolkit (`Joufflu`, namespace `Joufflu.Toolkit`)

Attached properties that shape controls and layouts. Prefix `toolkit:`
(`clr-namespace:Joufflu.Toolkit;assembly=Joufflu`), tokens with `joufflu:`.

## Sizing

- `Sizing.Size`: `xs` / `sm` / `md` (default) / `lg`. **Inherited**: set on a panel to size
  every child. Scales height (`Dimensions.Height*`), font size and padding. Honoured by
  buttons, inputs, `TreeView`, `FontIcon`, `Badge`, `Spinner`, the Joufflu inputs. `xl` is for text
  (`TextBlock`) and `FontIcon` only; controls fall back to `md`.
- `Sizing.IsSquare="True"`: width = height, for icon-only buttons.

```xml
<StackPanel toolkit:Sizing.Size="sm" toolkit:Spacing.Gap="8">
    <TextBox /> <ComboBox /> <Button>OK</Button>
</StackPanel>
```

## Spacing

`Spacing.Gap` (a `Thickness`) spaces a panel's children: `StackPanel` along its
orientation, `WrapPanel` and `Grid` on both axes. `"8"` is uniform, `"8,12"` is
`horizontal,vertical`.

```xml
<StackPanel Orientation="Horizontal" toolkit:Spacing.Gap="8"> … </StackPanel>
<WrapPanel toolkit:Spacing.Gap="8,12"> … </WrapPanel>
<Grid toolkit:Spacing.Gap="12"> … </Grid>
```

⚠️ Implemented with child margins: a `Margin` set directly on a child is overwritten while
the gap is active. Put extra space on a wrapper instead. A `WrapPanel` gives every child the
gap after it, so it keeps one trailing gap on its right and bottom edges.

## Tooltip

Every native `ToolTip` is themed: its style places it on a side of the element with a small gap
(not at the mouse), centred by default, and flips it at screen edges. Set it the usual way.
`Tooltip` was named `ThemedTooltip`; its `Placement` takes a `PopupSide` (was `TooltipPlacement`, same values).

```xml
<Button Content="Save" ToolTip="Save your changes" toolkit:Tooltip.Placement="Top" />
<Button Content="Menu" ToolTip="Opens the menu" toolkit:Tooltip.Alignment="End" />
<Button Content="Rich" toolkit:Tooltip.MaxWidth="200">
    <Button.ToolTip>
        <StackPanel Orientation="Horizontal" toolkit:Spacing.Gap="8">
            <fonts:FontIcon Text="{x:Static fonts:LucideFontIcons.Info}" />
            <TextBlock Text="Any content." />
        </StackPanel>
    </Button.ToolTip>
</Button>
```

`Tooltip.Placement` (on the element): `Top`, `Bottom` (default), `Left`, `Right`.
`Tooltip.Alignment` (on the element): `Start`, `Center` (default), `End` — along the side, see below.
`Tooltip.MaxWidth` (on the element): width past which the text wraps, `320` by default.
`ToolTipService.Placement` is overridden by the style; the show delay is the native one.
A `ToolTip` style of your own keeps the placement if it is `BasedOn="{StaticResource {x:Type ToolTip}}"`
or sets `toolkit:Tooltip.IsPlaced="True"`.

## Popup placement

`PopupPlacement` places any `Popup` on a side of its `PlacementTarget`, lined up with it, and flips it
to the opposite side at a screen edge. Use it instead of a hand-written `CustomPopupPlacementCallback`.

```xml
<Popup PlacementTarget="{Binding ElementName=SearchBox}" StaysOpen="False"
       toolkit:PopupPlacement.Side="Bottom" toolkit:PopupPlacement.Alignment="End">
    <inputs:DropdownPopupHost><!-- themed frame + foreground, a Popup inherits neither -->
        <TextBlock Text="Placed popup" />
    </inputs:DropdownPopupHost>
</Popup>
```

- `PopupPlacement.Side` (`PopupSide?`): `Top`, `Bottom`, `Left`, `Right`; `Bottom` when only the alignment is set.
- `PopupPlacement.Alignment` (`PopupAlignment?`): `Start`, `Center`, `End`; `Start` when only the side is set.
  Above or below, `Start` / `End` align the left / right edges; beside, the top / bottom edges.
- `PopupPlacement.Gap` (`double`, `2` = `PopupPlacement.DefaultGap`, as tooltips): space from the target. Alone it does nothing.
- Setting `Side` or `Alignment` sets the popup's `Placement="Custom"`; its own `HorizontalOffset` /
  `VerticalOffset` still add on top. Changing a value while open moves it (the popup is reopened).
- `PopupPlacement.Place(side, alignment, gap, popupSize, targetSize, offset)` is the public maths.
- `Tooltip` (always the default gap) is built on it. A `Dropdown` button reads these properties from itself for its popup
  (`<ToggleButton toolkit:PopupPlacement.Side="Top">`); elsewhere than on a `Popup` they do nothing on their own.

## Drag and drop

### Drop target

`DropTarget.Command` makes any element a drop target (`AllowDrop` and the drag events
are handled). The command receives the data; its `CanExecute` **is the filter**: refused
data can't be dropped and never highlights. `CanExecute` runs on every mouse move, so keep
it cheap (look at paths, not file contents).

```xml
<Border toolkit:DropTarget.Command="{Binding DropFilesCommand}"
        BorderThickness="{DynamicResource {x:Static joufflu:Dimensions.DisplayThickness}}">
    <Border.Style>
        <Style TargetType="Border">
            <!-- Set Background/BorderBrush in the style, not on the element, so the trigger can override -->
            <Setter Property="Background" Value="Transparent" />
            <Setter Property="BorderBrush" Value="{DynamicResource {x:Static joufflu:Brushes.DisplayBorder0Brush}}" />
            <Style.Triggers>
                <Trigger Property="toolkit:DropTarget.IsDragOver" Value="True">
                    <Setter Property="Background" Value="{DynamicResource {x:Static joufflu:Brushes.PrimaryInteractionBrush}}" />
                    <Setter Property="BorderBrush" Value="{DynamicResource {x:Static joufflu:Brushes.PrimaryBrush}}" />
                </Trigger>
            </Style.Triggers>
        </Style>
    </Border.Style>
    <TextBlock Text="Drop .pdf files here" />
</Border>
```

```csharp
public IRelayCommand DropFilesCommand { get; } = new RelayCommand<IDataObject>(DropFiles, CanDropFiles);

private static bool CanDropFiles(IDataObject? data)
{
    string[]? files = data?.GetData(DataFormats.FileDrop) as string[];
    return files?.Length > 0 && files.All(f => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase));
}
```

- The parameter is actually a `DropData` (which is an `IDataObject`): `drop.Target` (the
  element holding the command) and `drop.Position` (relative to `Target`) tell where it landed.
- `DropTarget.IsDragOver` (inherited) is true only while **accepted** data hovers.
- `DropTarget.Effect`: effect reported to the source (`Copy` default, `Move`, …). Several
  (`Effect="Copy, Move"`) are picked by the keys held, like the Windows explorer: `Ctrl`
  copies, `Shift` moves, `Ctrl+Shift`/`Alt` links, no key uses `DropTarget.DefaultEffect`
  (default `None`: moves, else copies, else links; set it from `PreviewDragOver` when it
  depends on the data). The command reads the chosen one from `drop.Effect`.

### Drag source

`DragSource.Data="{Binding}"` makes any element draggable; the drag only starts past
the system threshold, so clicks still work. Non-`IDataObject` data is wrapped in a
`DataObject` registered under its type **and every base class/interface**; a string is
text.

```xml
<Border toolkit:DragSource.Data="{Binding}" toolkit:DragSource.AllowedEffects="Move" />
<Border toolkit:DropTarget.Command="{Binding TakeCommand}" toolkit:DropTarget.Effect="Move" />
```

```csharp
BaseNode? node = data?.GetData(typeof(BaseNode)) as BaseNode;
string? text = data?.GetData(DataFormats.UnicodeText) as string;
```

`AllowedEffects` (default `Copy`) and the target's `Effect` must agree for the drop to
happen. `DragSource.IsDragging` (inherited) is true during the drag (e.g. fade the original
to `Opacity 0.4`). The drag is a blocking call.

## Derive (theme-following thicknesses, radii and margins)

A `Thickness`/`CornerRadius` resource built from a scalar is baked at load. `Derive`
builds it on the element from a live `DynamicResource` (a `Thickness`, a `CornerRadius` or a scalar), with a per-side factor
(`0` drops the side, `1` keeps it, other values scale it).

```xml
<!-- Right border only; order Left,Top,Right,Bottom -->
<Border toolkit:Derive.BorderThickness="{x:Static joufflu:Dimensions.DisplayThickness}"
        toolkit:Derive.BorderThicknessFactor="0,0,1,0" />
<!-- Top corners only; order TopLeft,TopRight,BottomRight,BottomLeft -->
<Border toolkit:Derive.CornerRadius="{x:Static joufflu:Dimensions.DisplayRadius}"
        toolkit:Derive.CornerRadiusFactor="1,1,0,0" />
<!-- Margin everywhere but the top -->
<Border toolkit:Derive.Margin="{x:Static joufflu:Dimensions.Spacing}"
        toolkit:Derive.MarginFactor="1,0,1,1" />
```

Point it at the key of the element's category (`DisplayRadius`, `InputRadius`, `ActionRadius`,
`DisplayThickness`…) so it follows a theme reshaping that category. The value is the
resource **key** (`{x:Static …}`), not a `DynamicResource`; a `Thickness`/`CornerRadius`/`double`
value is taken as is (`Derive.Margin="{TemplateBinding Padding}"` in a template). It is written
with `SetCurrentValue`, which beats style setters and local values: don't also set the fed
property in the same style, move triggers onto the `Derive` property, and don't use it for
properties consumers must override. `BorderThickness` works on `Border` and any `Control`,
`CornerRadius` on `Border`, `Margin` on any `FrameworkElement`.

## SharedWidth

Lines up inputs that get different room (rows of a tree at different depths): every input
wrapped in a `SharedWidth` takes the width of the narrowest one in its group, right aligned.
The group is the closest ancestor with `SharedWidth.IsScope="True"`.

```xml
<TreeView toolkit:SharedWidth.IsScope="True">
    <!-- in the item template, the input sits in a * column -->
    <toolkit:SharedWidth Grid.Column="1">
        <TextBox />
    </toolkit:SharedWidth>
</TreeView>
```

Only visible members count. The shared width never changes the size a member asks for, so a
scope sized to its content (centered dialog) stays stable. `DataFill` and `DataEdit` already
use it for their editors.

## Animate

```xml
<Button toolkit:Animate.Bounce="True">Look at me</Button>
<feedback:Badge toolkit:Animate.Bounce="{Binding HasUnread}">3</feedback:Badge>
<fonts:FontIcon toolkit:Animate.Bounce="True" toolkit:Animate.BounceHeight="10"
                toolkit:Animate.BounceDuration="0:0:0.6" Text="{x:Static fonts:LucideFontIcons.Bell}" />
```

Looping hop through a `RenderTransform` (no layout impact). `BounceHeight` in DIPs
(default 6), `BounceDuration` = full cycle incl. pause (default 1 s).

```xml
<fonts:FontIcon toolkit:Animate.Spin="{Binding IsRefreshing}" Text="{x:Static fonts:LucideFontIcons.RefreshCw}" />
<fonts:FontIcon toolkit:Animate.Spin="True" toolkit:Animate.SpinDuration="0:0:2" Text="{x:Static fonts:LucideFontIcons.Loader}" />
```

Endless clockwise turn around the element's centre (whatever its `RenderTransformOrigin`),
`SpinDuration` = one turn (default 1 s). `Feedback.Spinner` uses it. Spin and Bounce combine on
one element and compose with an existing `RenderTransform`. Both pause while hidden.

## Converters (`Joufflu.Converters`, prefix `conv:`)

Declare them in your own resources (or use the `Default` instance where there is one): the keys
Joufflu's own dictionaries declare are not part of its API.

| Converter | Behaviour |
|---|---|
| `BooleanConverter` (`BooleanConverter.Default`) | Any value → bool: bool as-is, non-empty string, int > 0, non-empty collection, non-null. `ConverterParameter=False` inverts. |
| `BooleansConverter` (multi) | Combines several values with `&&` (default) or `\|\|` given as parameter |
| `BooleanFlipConverter` | Inverts a bool |
| `VisibilityConverter` (`VisibilityConverter.Default`) | Same truthiness as `BooleanConverter` → `Visible`/`Collapsed`; `ConverterParameter=False` inverts |
| `EnumMatchToBooleanConverter` | `value.Equals(parameter)`; two-way for `RadioButton` groups bound to one enum/string |
| `TypeConverter` | Value → its `Type` (for `DataTrigger Value="{x:Type …}"`) |
| `HorizontalThicknessConverter` (`HorizontalThicknessConverter.Default`) | `Thickness` → its left/right only (content of a one-line input) |
| `MaxCornerRadiusConverter` (multi) | Radius, width, height → the radius clamped to half the smaller side (input/button surfaces) |

```xml
<conv:EnumMatchToBooleanConverter x:Key="EnumMatch" />
<TextBlock Visibility="{Binding Items, Converter={x:Static conv:VisibilityConverter.Default}}" />
```

`Joufflu.Extensions.EnumValuesExtension` lists an enum's values:
`ItemsSource="{ext:EnumValues {x:Type local:MyEnum}}"` (`IgnoreElements` skips the first N).

## Helpers (`Joufflu.Helpers`)

- `MoreVisualTreeHelper.FindParent<T>(child)`, `GetChild<T>(element, recursive)`,
  `GetChildren<T>(element, recursive)`, `FindSelfOrParent(origin, type)`, `GetParent(element)`.
