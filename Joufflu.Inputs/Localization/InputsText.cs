using System.Resources;
using Joufflu.Localization;

namespace Joufflu.Inputs.Localization;

/// <summary>
/// A text of the inputs in the language of <see cref="LocalizationManager.Culture"/> :
/// <c>{localization:InputsText Key}</c>. The keys are those of <c>Localization/Strings.resx</c>.
/// </summary>
public class InputsTextExtension : LocalizedTextExtension
{
    public InputsTextExtension()
    {
    }

    public InputsTextExtension(string key) : base(key)
    {
    }

    protected override ResourceManager BuiltIn => InputsTexts.ResourceManager;
}

/// <summary>
/// The texts of the inputs, for the code.
/// </summary>
/// <remarks>
/// The keys are written by hand rather than generated from the .resx : the generation runs after the first pass of
/// the WPF markup compiler, which then doesn't find them. A test checks they match <c>Strings.resx</c>.
/// </remarks>
internal static class InputsTexts
{
    public static readonly ResourceManager ResourceManager =
        new("Joufflu.Inputs.Localization.Strings", typeof(InputsTexts).Assembly);

    public const string TimeSpanDays = nameof(TimeSpanDays);
    public const string TimeSpanHours = nameof(TimeSpanHours);
    public const string TimeSpanMinutes = nameof(TimeSpanMinutes);
    public const string TimeSpanSeconds = nameof(TimeSpanSeconds);

    /// <summary>The text of <paramref name="key"/>, one of the constants of this class.</summary>
    public static string Get(string key) => LocalizationManager.Instance.GetString(key, ResourceManager);

    /// <summary>The text of <paramref name="key"/>, a composite format filled with <paramref name="args"/>.</summary>
    public static string Format(string key, params object?[] args)
        => LocalizationManager.Instance.Format(key, ResourceManager, args);
}
