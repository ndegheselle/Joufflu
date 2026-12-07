# Joufflu.Data

**JSON values as themed trees for [Joufflu](https://www.nuget.org/packages/Joufflu).**

Fill a value in against a JSON Schema, or build one from scratch, instead of typing raw JSON.
Show one read only, even a file of millions of nodes.

[![Joufflu.Data on NuGet](https://img.shields.io/nuget/v/Joufflu.Data?label=Joufflu.Data&logo=nuget)](https://www.nuget.org/packages/Joufflu.Data)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/ndegheselle/Joufflu/blob/main/LICENSE.txt)

## What's inside

| Piece | Purpose |
|---|---|
| `DataFill` | Fills in the values of a node built from a schema. |
| `DataForm` | The same as a form, with the inputs and rules the schema gives (file picker, range...). |
| `DataEdit` | Builds a node from scratch. |
| `DataDisplay` | Shows a node read only: key, type and value. |
| `DataObject` / `DataArray` / `DataValue` | The edited tree; `ToToken()` returns its JSON. |
| `ToDataNode()` | Builds the tree of an [NJsonSchema](https://github.com/RicoSuter/NJsonSchema) `JsonSchema`. |
| `ToJsonSchema()` | Builds the `JsonSchema` of a tree, the reverse of `ToDataNode()`. |
| `Load()` | Fills a tree with a JSON value, the reverse of `ToToken()`. |
| `ReadDataNode()` | Reads a tree straight from a `JsonReader`, for large files. |
| `DataManualValue` | A value a field can be forced to instead of its editor. |

## Getting started

1. Add the package (it pulls in `Joufflu` and `Joufflu.Inputs`):

   ```sh
   dotnet add package Joufflu.Data
   ```

2. Set up the core [Joufflu](https://www.nuget.org/packages/Joufflu) package (`Resources.xaml`
   and `ThemeManager`). There is nothing more to merge.

3. Build a node from a schema and bind it:

   ```csharp
   using Joufflu.Data.Model;
   using NJsonSchema;
   using DataObject = Joufflu.Data.Model.DataObject; // System.Windows has one too

   Node = (DataObject)JsonSchema.FromType<Order>().ToDataNode();
   string? json = Node.ToToken()?.ToString();
   ```

   ```xml
   xmlns:data="clr-namespace:Joufflu.Data.Controls;assembly=Joufflu.Data"

   <data:DataFill Node="{Binding Node}" />
   ```

## Documentation

📖 Full documentation: <https://ndegheselle.github.io/Joufflu/data/>

## Acknowledgments

- [NJsonSchema](https://github.com/RicoSuter/NJsonSchema) and [Newtonsoft.Json](https://www.newtonsoft.com/json)
- [Lucide](https://lucide.dev/) icon font
