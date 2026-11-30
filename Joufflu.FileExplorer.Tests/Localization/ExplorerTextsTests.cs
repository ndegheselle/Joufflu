using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using Joufflu.FileExplorer.Localization;

namespace Joufflu.FileExplorer.Tests.Localization;

public class ExplorerTextsTests
{
    [Test]
    public void Every_key_used_by_the_code_has_an_english_text()
    {
        IEnumerable<string> keys = typeof(ExplorerTexts)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!);

        List<string> missing = [.. keys.Where(key => ExplorerTexts.ResourceManager.GetString(key, CultureInfo.InvariantCulture) == null)];

        Assert.That(missing, Is.Empty);
    }

    [Test]
    public void The_french_translation_covers_every_english_text()
    {
        HashSet<string> english = Keys(CultureInfo.InvariantCulture);
        HashSet<string> french = Keys(new CultureInfo("fr"));

        Assert.That(english.Except(french), Is.Empty);
    }

    private static HashSet<string> Keys(CultureInfo culture)
    {
        ResourceSet set = ExplorerTexts.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!;
        return [.. set.Cast<DictionaryEntry>().Select(entry => (string)entry.Key)];
    }
}
