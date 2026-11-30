using System.Globalization;
using Joufflu.Localization;

// Parsing and formatting follow the current culture : pin it so the tests behave the same on every machine.
// Fixtures testing a culture of their own set it with [SetCulture] themselves.
[assembly: SetCulture("en-US")]

/// <summary>
/// The texts of Joufflu follow <see cref="LocalizationManager.Culture"/>, the language of Windows by default : pinned
/// to English too, for the tests that read a text.
/// </summary>
[SetUpFixture]
public class TestLanguage
{
    [OneTimeSetUp]
    public void PinLanguage() => LocalizationManager.Instance.Culture = new CultureInfo("en-US");
}
