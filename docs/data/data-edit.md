---
title: Data edit
parent: Data
grand_parent: Joufflu controls
nav_order: 3
---

# Data edit

## Build from scratch

`DataEdit` builds a node freely: add properties and array items of any type, rename keys,
set values, remove rows.

```csharp
public DataObject Node { get; set; } = new("");
```

```xml
<data:DataEdit Node="{Binding Node}" />
```

```csharp
Json = Node.ToToken()?.ToString();
```

- New properties are named `key`, `key 1`, `key 2`…; a duplicate key is flagged on its text box.
- **Add** on an array picks the item type, or clones its `Template` when it has one.
- **Path** in the **Add** menu is a string typed with a `FilePicker` (`Input` is `EnumDataInput.File`).
  `ToJsonSchema()` writes it as `x-input: file`, so [Data form](data-form.md) shows the same picker.
- A `Choice` value edits its options (strings) from the list button next to it: type one and
  press Enter, or remove one. The first option becomes the value.

Without a bound `Node`, it starts from an empty object. `ManualValues` works as in
[Data fill](data-fill.md).
