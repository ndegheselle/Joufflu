using System.ComponentModel;
using System.Globalization;
using System.Resources;
using Joufflu.Localization;

namespace Joufflu.Tests.Localization;

/// <summary>
/// BuiltIn stands for the texts a package ships (English, French). Application stands for the .resx files of an
/// application : a neutral file, a rewording in French and a German translation.
/// </summary>
public class LocalizationManagerTests
{
    private static readonly ResourceManager BuiltIn =
        new("Joufflu.Tests.Localization.BuiltIn", typeof(LocalizationManagerTests).Assembly);

    private static readonly ResourceManager Application =
        new("Joufflu.Tests.Localization.Application", typeof(LocalizationManagerTests).Assembly);

    private static LocalizationManager CreateManager(string culture, bool withApplicationSource = false)
    {
        var manager = new LocalizationManager { Culture = new CultureInfo(culture) };
        if (withApplicationSource)
            manager.AddSource(Application);
        return manager;
    }

    [Test]
    public void A_text_is_shown_in_the_translation_the_package_provides()
    {
        LocalizationManager manager = CreateManager("fr");

        Assert.That(manager.GetString("Delete", BuiltIn), Is.EqualTo("Supprimer"));
    }

    [Test]
    public void A_regional_culture_uses_the_translation_of_its_language()
    {
        LocalizationManager manager = CreateManager("fr-BE");

        Assert.That(manager.GetString("Delete", BuiltIn), Is.EqualTo("Supprimer"));
    }

    [Test]
    public void A_language_nobody_translated_falls_back_to_english()
    {
        LocalizationManager manager = CreateManager("ja");

        Assert.That(manager.GetString("Delete", BuiltIn), Is.EqualTo("Delete"));
    }

    [Test]
    public void An_application_adds_a_language_the_package_does_not_provide()
    {
        LocalizationManager manager = CreateManager("de", withApplicationSource: true);

        Assert.That(manager.GetString("Delete", BuiltIn), Is.EqualTo("Löschen"));
    }

    [Test]
    public void An_application_rewords_a_translation_of_the_package()
    {
        LocalizationManager manager = CreateManager("fr", withApplicationSource: true);

        Assert.That(manager.GetString("Delete", BuiltIn), Is.EqualTo("Mettre à la corbeille"));
    }

    [Test]
    public void A_key_the_application_does_not_translate_keeps_the_text_of_the_package()
    {
        LocalizationManager manager = CreateManager("fr", withApplicationSource: true);

        Assert.That(manager.GetString("Copy", BuiltIn), Is.EqualTo("Copier"));
    }

    [Test]
    public void The_neutral_file_of_an_application_does_not_hide_the_translations_of_the_package()
    {
        LocalizationManager manager = CreateManager("fr", withApplicationSource: true);

        Assert.That(manager.GetString("Paste", BuiltIn), Is.EqualTo("Coller"));
    }

    [Test]
    public void An_unknown_key_is_shown_as_is()
    {
        LocalizationManager manager = CreateManager("fr");

        Assert.That(manager.GetString("Missing", BuiltIn), Is.EqualTo("Missing"));
    }

    [Test]
    public void Adding_a_source_refreshes_the_displayed_texts()
    {
        LocalizationManager manager = CreateManager("de");
        List<string?> changed = [];
        manager.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        manager.AddSource(Application);

        // The displayed texts are bound to the culture.
        Assert.That(changed, Does.Contain(nameof(LocalizationManager.Culture)));
    }
}
