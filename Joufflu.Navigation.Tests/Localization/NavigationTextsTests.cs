using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using Joufflu.Navigation.Localization;

namespace Joufflu.Navigation.Tests.Localization;

public class NavigationTextsTests
{

    [Test]
    public void The_french_translation_covers_every_english_text()
    {
        HashSet<string> english = Keys(CultureInfo.InvariantCulture);
        HashSet<string> french = Keys(new CultureInfo("fr"));

        Assert.That(english.Except(french), Is.Empty);
    }

    private static HashSet<string> Keys(CultureInfo culture)
    {
        ResourceSet set = NavigationTextExtension.Texts.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!;
        return [.. set.Cast<DictionaryEntry>().Select(entry => (string)entry.Key)];
    }
}
