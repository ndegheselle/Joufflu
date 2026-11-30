using System.Globalization;
using System.Resources;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Joufflu.Localization;

/// <summary>
/// The language of every Joufflu control, and where their texts are looked up.
/// <para>
/// Each package ships its texts in <c>.resx</c> files (English, plus the translations Joufflu provides). An
/// application adds a language, or rewords a text, without changing Joufflu : it writes its own <c>.resx</c> files
/// with the same keys and registers them with <see cref="AddSource"/>.
/// </para>
/// <para>
/// A text is searched in the sources added by the application first, most recent first, then in the package's own
/// texts. In each source only the files of <see cref="Culture"/> and of its parent cultures are read
/// (<c>fr-BE</c>, then <c>fr</c>) : an application's neutral file would otherwise hide the translations of
/// Joufflu. English, the neutral language of the packages, comes last, then the key itself so a missing text is
/// easy to spot.
/// </para>
/// </summary>
public sealed class LocalizationManager : ObservableObject
{
    public static LocalizationManager Instance { get; } = new();

    private readonly List<ResourceManager> _sources = [];

    // Internal so the tests get an instance of their own, the shared one being global to the application.
    internal LocalizationManager()
    {
    }

    private CultureInfo _culture = CultureInfo.CurrentUICulture;
    /// <summary>
    /// The language the controls are displayed in, the user interface culture of the thread that first used
    /// Joufflu by default. Assigning it updates the texts already displayed.
    /// </summary>
    /// <remarks>
    /// Dates and numbers formatted by WPF bindings follow <c>FrameworkElement.Language</c>, which the application
    /// sets on its own : see the localization page of the documentation.
    /// </remarks>
    public CultureInfo Culture
    {
        get => _culture;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetProperty(ref _culture, value);
        }
    }

    /// <summary>
    /// Adds texts that take precedence over Joufflu's own : a language Joufflu doesn't provide, or a rewording.
    /// The files use the keys of the package's neutral <c>Strings.resx</c>; a key they don't define falls back to
    /// Joufflu's text.
    /// </summary>
    /// <param name="source">Typically the <c>ResourceManager</c> generated for one of the application's <c>.resx</c>.</param>
    public void AddSource(ResourceManager source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _sources.Insert(0, source);

        // The displayed texts are bound to the culture : notifying it makes them read the new source.
        OnPropertyChanged(nameof(Culture));
    }

    /// <summary>
    /// The text of <paramref name="key"/> in <see cref="Culture"/>.
    /// </summary>
    /// <param name="key">A key of the package's neutral <c>Strings.resx</c>.</param>
    /// <param name="builtIn">The texts of the package that asks, read after the sources of the application.</param>
    public string GetString(string key, ResourceManager builtIn) => GetString(key, builtIn, Culture);

    /// <summary>
    /// The text of <paramref name="key"/> in <see cref="Culture"/>, used as a composite format for
    /// <paramref name="args"/>.
    /// </summary>
    public string Format(string key, ResourceManager builtIn, params object?[] args)
    {
        string format = GetString(key, builtIn);
        return string.Format(Culture, format, args);
    }

    /// <summary>
    /// The text of <paramref name="key"/> in <paramref name="culture"/>.
    /// </summary>
    public string GetString(string key, ResourceManager builtIn, CultureInfo culture)
    {
        List<CultureInfo> cultures = SpecificToNeutral(culture);

        foreach (ResourceManager source in _sources.Append(builtIn))
        {
            foreach (CultureInfo candidate in cultures)
            {
                // Parents are walked here rather than by the resource manager, which would end on the neutral file.
                ResourceSet? set = source.GetResourceSet(candidate, createIfNotExists: true, tryParents: false);
                string? text = set?.GetString(key);
                if (text != null)
                    return text;
            }
        }

        return builtIn.GetString(key, CultureInfo.InvariantCulture) ?? key;
    }

    /// <summary><paramref name="culture"/> then its parents, without the invariant culture.</summary>
    private static List<CultureInfo> SpecificToNeutral(CultureInfo culture)
    {
        List<CultureInfo> cultures = [];
        for (CultureInfo current = culture; !Equals(current, CultureInfo.InvariantCulture); current = current.Parent)
            cultures.Add(current);
        return cultures;
    }
}
