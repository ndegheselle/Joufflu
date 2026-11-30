using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using Joufflu.Data.Localization;

namespace Joufflu.Data.Tests.Localization;

public class DataTextsTests
{
    [Test]
    public void Every_key_used_by_the_code_has_an_english_text()
    {
        IEnumerable<string> keys = typeof(DataTexts)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!);

        List<string> missing = [.. keys.Where(key => DataTexts.ResourceManager.GetString(key, CultureInfo.InvariantCulture) == null)];

        Assert.That(missing, Is.Empty);
    }

    [Test]
    public void The_french_translation_covers_every_english_text()
    {
        HashSet<string> english = Keys(CultureInfo.InvariantCulture);
        HashSet<string> french = Keys(new CultureInfo("fr"));

        Assert.That(english.Except(french), Is.Empty);
    }

    [Test]
    public void Every_data_type_has_a_name()
    {
        List<string> missing = [.. Enum.GetValues<Joufflu.Data.Model.EnumDataType>()
            .Select(DataTexts.TypeKeyOf)
            .Where(key => DataTexts.ResourceManager.GetString(key, CultureInfo.InvariantCulture) == null)];

        Assert.That(missing, Is.Empty);
    }

    private static HashSet<string> Keys(CultureInfo culture)
    {
        ResourceSet set = DataTexts.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!;
        return [.. set.Cast<DictionaryEntry>().Select(entry => (string)entry.Key)];
    }
}
