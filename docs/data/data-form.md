---
title: Data form
parent: Data
grand_parent: Joufflu controls
nav_order: 2
---

# Data form

## A form from a schema

`DataForm` fills in a node [built from a schema](index.md#from-a-schema), like
[`DataFill`](data-fill.md), but as a form rather than a tree: a labelled field per property,
objects as groups of fields, arrays as lists of items.

```csharp
var schema = JsonSchema.FromType<Shipment>();
Node = (DataObject)schema.ToDataNode();
```

```xml
<data:DataForm Node="{Binding Node}" ManualValues="{Binding ManualValues}" />
```

```csharp
Json = Node?.ToToken()?.ToString();
```

Each field reads what the schema says of it:

| Schema | Field |
|---|---|
| `title` (`[Display(Name = ...)]`) | Its label, the key otherwise. |
| `description` (`[Description]`) | Under the label. |
| `required` (`[Required]`) | A `*` after the label. |
| `minimum`, `maximum` (`[Range]`) | Checked as it is typed: "At least 1.", "At most 20." |
| `minLength`, `maxLength`, `pattern` | Checked the same way: "Required.", "At most 5 characters.", "Doesn't match the expected format (...)". |
| `x-input: file`, `x-file-filter` | A `FilePicker`, its dialog showing the filter. |
| `x-input: multiline` | A text box of several lines. |

The `x-input` keys have no JSON Schema equivalent. NJsonSchema writes them from attributes:

```csharp
public class Shipment
{
    [Display(Name = "Customer name")]
    [Description("Who receives the parcel.")]
    [Required]
    public string Customer { get; set; } = "";

    [JsonSchemaExtensionData(DataInputs.SchemaKey, DataInputs.File)]
    [JsonSchemaExtensionData(DataInputs.FileFilterSchemaKey, "PDF files|*.pdf|All files|*.*")]
    public string DeliveryNote { get; set; } = "";

    [Range(1, 20)]
    public int Parcels { get; set; } = 1;
}
```

- The broken rule of a value is `DataValue.Error`, null when it breaks none. It is also reported
  on `Value` through `INotifyDataErrorInfo`, so its editor turns its border red and
  `ValidationErrorTemplate` adds a corner badge whose tooltip says why (see
  [Create a custom control](../toolkit/custom-control.md)). A forced value is never checked.
- A boolean is a single checkbox holding its label. Forced, it shows its label above the manual
  values, like any other field.
- **Add** on an array clones its `Template`. Each item, forced or not, has its own remove button.
- A field offers to be forced only to the [manual values](index.md#manual-values) that fit it:
  `null` and undefined alone don't clutter a form. With no `ManualValues`, the form only edits
  values. A field forced already keeps its toggle, to bring its editor back.
- The form scrolls on its own: give it a height.

## An array of strings

An array of strings is a [`ComboBoxTags`](../inputs/combo-box-tags.md): each item is a tag,
removed with its cross, and **Enter** adds the typed text as a new one. Any other array lists its
items, each with its own editor and remove button.

```csharp
public class Mailing
{
    [Description("Who the mail goes to, one address per item.")]
    public List<string> Recipients { get; set; } = [];
}

var node = (DataObject)JsonSchema.FromType<Mailing>().ToDataNode();
node.Load(JObject.Parse("""{ "Recipients": ["alice@example.com", "bob@example.com"] }"""));
```

```xml
<data:DataForm Node="{Binding ArrayNode}" />
```
