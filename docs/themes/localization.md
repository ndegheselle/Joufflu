---
title: Localization
parent: Themes
nav_order: 5
---

# Localization

Set the language of every Joufflu control once, at startup:

```csharp
// App.xaml.cs — OnStartup
using System.Globalization;
using Joufflu.Localization;

LocalizationManager.Instance.Culture = new CultureInfo("fr");
```

`Culture` defaults to the user interface culture of Windows. Assigning it while the app
runs updates the texts already displayed.

Joufflu ships **English** and **French**. The packages with texts of their own:

| Package | Texts | Keys |
|---|---|---|
| `Joufflu.Inputs` | "Search ..." placeholder, `TextEditable` tooltip, `TimeSpanPicker` units | [`Strings.resx`](https://github.com/ndegheselle/Joufflu/blob/main/Joufflu.Inputs/Localization/Strings.resx) |
| `Joufflu.Navigation` | Cancel / Confirm of the confirmation overlay | [`Strings.resx`](https://github.com/ndegheselle/Joufflu/blob/main/Joufflu.Navigation/Localization/Strings.resx) |
| `Joufflu.FileExplorer` | context menus, columns, status bar, notifications, "New folder" and "File - Copy.txt" names | [`Strings.resx`](https://github.com/ndegheselle/Joufflu/blob/main/Joufflu.FileExplorer/Localization/Strings.resx) |
| `Joufflu.Data` | Add buttons, tooltips, type names, validation errors, duplicate key error | [`Strings.resx`](https://github.com/ndegheselle/Joufflu/blob/main/Joufflu.Data/Localization/Strings.resx) |

Core `Joufflu` and `Joufflu.Feedback` display no text of their own.

## Add a language or reword a text

No change to Joufflu is needed. Write `.resx` files in your app with the keys of the
package's neutral file, then register them:

```
MyApp/Localization/JouffluTexts.de.resx   ← German, Joufflu doesn't ship it
MyApp/Localization/JouffluTexts.fr.resx   ← only the French texts you want to reword
```

```xml
<!-- JouffluTexts.de.resx -->
<data name="Copy" xml:space="preserve"><value>Kopieren</value></data>
<data name="ItemsCount" xml:space="preserve"><value>{0} Elemente</value></data>
```

```csharp
// App.xaml.cs — OnStartup, before the first window is shown
var texts = new ResourceManager("MyApp.Localization.JouffluTexts", typeof(App).Assembly);
LocalizationManager.Instance.AddSource(texts);
LocalizationManager.Instance.Culture = new CultureInfo("de");
```

The keys are listed, with the English text, in the neutral `Strings.resx` of each
package (linked in the table above).
The keys are shared by every package, so one file of yours covers all of them.

How a text is found:

1. The sources you added, the most recent first, then the package's own texts.
2. In each source, the file of the culture, then the one of its language: `fr-BE`, then `fr`.
3. English, the neutral language of the packages.
4. The key itself, so a missing text is easy to spot.

A key you don't translate keeps Joufflu's text.

{: .note }
> Your neutral file (`JouffluTexts.resx`, no culture) is **never read**. Otherwise it
> would hide Joufflu's French texts. To reword English, write `JouffluTexts.en.resx`.

## Dates and numbers

WPF bindings format dates and numbers with `FrameworkElement.Language`, which is
`en-US` by default, whatever the culture. The file list shows its dates with the
short date-time pattern (`{0:g}`). To show them in the language of the app, set
`Language` once, before the first window is created:

```csharp
FrameworkElement.LanguageProperty.OverrideMetadata(
    typeof(FrameworkElement),
    new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
```

WPF only accepts this once per process. A change of `Culture` while the app runs
updates the texts, not the formats.

Some texts are computed once rather than bound, so a change of `Culture` while the app
runs reaches them later:

- file sizes ("12 Kb"), when the file list is next refreshed;
- validation and duplicate key errors of `Joufflu.Data`, when the value is next checked, and
  its type names, when the node is next displayed;
- `TimeSpanPicker` units, fixed when the picker is created.

## In a package of your own

A package exposes its texts the same way. Derive `LocalizedTextExtension` with the
`ResourceManager` of your `Strings.resx`, then use it in XAML:

```csharp
public class MyTextExtension : LocalizedTextExtension
{
    public MyTextExtension() { }
    public MyTextExtension(string key) : base(key) { }

    protected override ResourceManager BuiltIn => MyTexts.ResourceManager;
}
```

```xml
<MenuItem Header="{local:MyText Copy}" />
<TextBlock Text="{local:MyText ItemsCount, Value={Binding Items.Count}}" />
```

`Value` fills the `{0}` of the text. In code, use
`LocalizationManager.Instance.GetString(key, builtIn)` or `Format(key, builtIn, args)`.
