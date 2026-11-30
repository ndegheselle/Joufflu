using System.Globalization;
using System.Resources;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace Joufflu.Localization;

/// <summary>
/// A text of a package in the language of <see cref="LocalizationManager.Culture"/>, updated when it changes. Each
/// package derives it to give its own texts, for example <c>{explorer:ExplorerText Copy}</c>.
/// <para>
/// With <see cref="Value"/>, the text is a composite format and the bound value fills its <c>{0}</c> :
/// <c>{explorer:ExplorerText ItemsCount, Value={Binding Count}}</c>.
/// </para>
/// </summary>
[MarkupExtensionReturnType(typeof(object))]
public abstract class LocalizedTextExtension : MarkupExtension
{
    protected LocalizedTextExtension()
    {
    }

    protected LocalizedTextExtension(string key)
    {
        Key = key;
    }

    /// <summary>The key of the text, as written in the package's <c>Strings.resx</c>.</summary>
    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    /// <summary>A binding whose value replaces <c>{0}</c> in the text.</summary>
    public BindingBase? Value { get; set; }

    /// <summary>The package's own texts.</summary>
    protected abstract ResourceManager BuiltIn { get; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        // Bound to the culture so changing it, or adding a source, displays the text again.
        var culture = new Binding(nameof(LocalizationManager.Culture))
        {
            Source = LocalizationManager.Instance,
            Mode = BindingMode.OneWay,
        };

        if (Value == null)
        {
            culture.Converter = new TextConverter(Key, BuiltIn);
            return culture.ProvideValue(serviceProvider);
        }

        var formatted = new MultiBinding
        {
            Mode = BindingMode.OneWay,
            Converter = new FormatConverter(Key, BuiltIn),
        };
        formatted.Bindings.Add(culture);
        formatted.Bindings.Add(Value);
        return formatted.ProvideValue(serviceProvider);
    }

    private sealed class TextConverter(string key, ResourceManager builtIn) : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => LocalizationManager.Instance.GetString(key, builtIn, (CultureInfo)value);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    private sealed class FormatConverter(string key, ResourceManager builtIn) : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            var textCulture = (CultureInfo)values[0];
            // Shown empty while the value isn't resolved yet, rather than with "{0}" left in it.
            if (values[1] == DependencyProperty.UnsetValue)
                return "";

            string format = LocalizationManager.Instance.GetString(key, builtIn, textCulture);
            return string.Format(textCulture, format, values[1]);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
