using System.Resources;
using Joufflu.Localization;

namespace Joufflu.Navigation.Localization;

/// <summary>
/// A text of the navigation controls in the language of <see cref="LocalizationManager.Culture"/> :
/// <c>{localization:NavigationText Key}</c>. The keys are those of <c>Localization/Strings.resx</c>.
/// </summary>
public class NavigationTextExtension : LocalizedTextExtension
{
    internal static readonly ResourceManager Texts =
        new("Joufflu.Navigation.Localization.Strings", typeof(NavigationTextExtension).Assembly);

    public NavigationTextExtension()
    {
    }

    public NavigationTextExtension(string key) : base(key)
    {
    }

    protected override ResourceManager BuiltIn => Texts;
}
