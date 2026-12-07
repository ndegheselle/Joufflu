---
title: Data
parent: Joufflu controls
nav_order: 4
has_children: true
---

# Data

JSON values edited as a tree, from the optional
[`Joufflu.Data`](https://www.nuget.org/packages/Joufflu.Data) package.

- **Data fill** — fills in a value against a JSON Schema.
- **Data form** — fills in a value against a JSON Schema as a form, with the inputs and rules the schema gives.
- **Data edit** — builds a value from scratch.
- **Data display** — shows a value read only.

Add the package (`dotnet add package Joufflu.Data`). Only the core `Resources.xaml` needs
merging. The snippets use:

```xml
xmlns:data="clr-namespace:Joufflu.Data.Controls;assembly=Joufflu.Data"
```

```csharp
using Joufflu.Data.Model;
using NJsonSchema;
using DataObject = Joufflu.Data.Model.DataObject; // System.Windows has one too
```

## Nodes

The controls take a `Node`: `DataFill`, `DataForm` and `DataEdit` edit a `DataObject` root in
place, `DataDisplay` only shows it, and takes any node or a `JToken`
([Data display](data-display.md#show-a-jtoken)).

The editors take a `JToken` bound to `Node` too, read as `ToDataNode()` does
([From JSON](#from-json)). A token that is not an object becomes the only property of an empty
root, under the key `value`.

| Node | Holds |
|---|---|
| `DataObject` | `Properties`, keyed by unique, case-sensitive keys |
| `DataArray` | `Values`, keyed `[0]`, `[1]`…, and the `Template` new items are cloned from |
| `DataValue` | a `Value`, or the `Options` of an enum |

`ToToken()` returns the JSON:

```csharp
string? json = Node.ToToken()?.ToString();
```

## From a schema

`ToDataNode()` builds the tree of an [NJsonSchema](https://github.com/RicoSuter/NJsonSchema)
`JsonSchema`:

```csharp
Node = (DataObject)JsonSchema.FromType<Order>().ToDataNode();
```

| Schema | Editor | Written as |
|---|---|---|
| `string` | `TextBox` | string |
| `string`, format `date` / `date-time` | `DatePicker` | ISO 8601 string |
| `string`, format `time-span` / `duration` | `TimeSpanPicker` | `[d.]hh:mm:ss` string |
| `integer` | `NumericUpDown` | number |
| `number` | `DecimalUpDown` | number |
| `boolean` | `CheckBox` | `true` / `false` |
| `enum` | `ComboBox`, named by `x-enumNames` | the option's value |
| `array` / `object` | tree | array / object |

New values start at `null` when nullable, else at the type's default (`""`, `0`, `false`,
today, the first option).

{: .note }
> Not supported: arrays with a list of item schemas, or with no `items` schema. A schema with no type (`{}`) becomes a value filled in as free text, starting at `null`; its
> `Type` is `Object`, which stands for any JSON value. `ToJsonSchema()` writes it back with no type.

## To a schema

`ToJsonSchema()` does the reverse: the schema of a tree, built from a schema or with
`DataEdit`, following the table above (time spans get the `time-span` format):

```csharp
JsonSchema schema = Node.ToJsonSchema();
string json = schema.ToJson();
```

Keys, `Description`, `IsNullable`, `IsRequired`, the enum `Options` and the `x-input` /
`x-file-filter` of a [form input](data-form.md) are kept; values are not.
The `Title` and the rules (`minimum`, `maximum`, `minLength`, `maxLength`, `pattern`) are not
written either, so a form built from the result has no labels or checks of its own.

## From JSON

`Load()` fills a tree with a JSON value, the reverse of `ToToken()`, to edit a value again:

```csharp
Node = (DataObject)schema.ToDataNode();
Node.Load(JToken.Parse(json), ManualValues);
```

The tree keeps its shape. A node matching one of the [manual values](#manual-values), or one its
editor can't hold (an object given a string, say), is forced to it rather than lost; a property
the JSON leaves out is forced to **undefined** when not required.

Without a schema, `ToDataNode()` on a `JToken` infers the tree from the value, for `DataEdit`:

```csharp
Node = (DataObject)JObject.Parse(json).ToDataNode();
```

`ReadDataNode()` gives the same tree straight from a `JsonReader`, for a large file: it is never
held as tokens too ([open a file](data-display.md#open-a-file)). A key given twice keeps its last
value, comments are skipped.

```csharp
using var reader = new JsonTextReader(File.OpenText(path));
DataNode node = reader.ReadDataNode();
```

`Changed` is raised when the data of a node or of anything under it changes, to react to an
edit anywhere in the tree: a key, a value, the manual mode or entry, an array template,
children added or removed. Expanding a node, flagging a duplicate key or moving a node to
another parent change no data and raise nothing.

## Manual values

`ManualValues` lists what a field can be forced to instead of its editor, like a
placeholder resolved later. Each entry names the type it fits (`null` fits any):

```csharp
public IReadOnlyList<DataManualValue> ManualValues { get; } =
[
    new(EnumDataType.String, "TBD"),
    new(EnumDataType.Integer, -1L),
];
```

The feather toggle swaps a field's editor for the entries that fit it, plus **undefined**
(the property is left out) when not required and **null** when nullable. It is disabled
when nothing fits. Objects and arrays have it too: forced, their properties or items are
hidden and the entry is written in their place, and they come back as they were once released.

An entry that takes any name is a `DataManualPattern`, the name written between braces:

```csharp
new DataManualPattern(null, "$row.columns['{column name}']"),
```

The list shows it as the hint `$row.columns['column name']`, which can't be picked. Typing
`unit price` offers `$row.columns['unit price']` in its place. `Load` forces a value the
pattern writes back to it.
