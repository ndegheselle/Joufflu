using System.Resources;
using Joufflu.Data.Model;
using Joufflu.Localization;

namespace Joufflu.Data.Localization;

/// <summary>
/// A text of the data controls in the language of <see cref="LocalizationManager.Culture"/> :
/// <c>{localization:DataText Key}</c>. The keys are those of <c>Localization/Strings.resx</c>.
/// </summary>
public class DataTextExtension : LocalizedTextExtension
{
    public DataTextExtension()
    {
    }

    public DataTextExtension(string key) : base(key)
    {
    }

    protected override ResourceManager BuiltIn => DataTexts.ResourceManager;
}

/// <summary>
/// The texts of the data controls, for the code.
/// </summary>
/// <remarks>
/// The keys are written by hand rather than generated from the .resx : the generation runs after the first pass of
/// the WPF markup compiler, which then doesn't find them. A test checks they match <c>Strings.resx</c>.
/// </remarks>
internal static class DataTexts
{
    public static readonly ResourceManager ResourceManager =
        new("Joufflu.Data.Localization.Strings", typeof(DataTexts).Assembly);

    public const string RuleMinimum = nameof(RuleMinimum);
    public const string RuleMaximum = nameof(RuleMaximum);
    public const string RuleRequired = nameof(RuleRequired);
    public const string RuleMinLength = nameof(RuleMinLength);
    public const string RuleMaxLength = nameof(RuleMaxLength);
    public const string RulePattern = nameof(RulePattern);
    public const string KeyAlreadyUsed = nameof(KeyAlreadyUsed);
    public const string TypePath = nameof(TypePath);

    /// <summary>The key of the name of <paramref name="type"/> : <c>TypeString</c>, <c>TypeObject</c>…</summary>
    public static string TypeKeyOf(EnumDataType type) => "Type" + type;

    /// <summary>The text of <paramref name="key"/>, one of the constants of this class.</summary>
    public static string Get(string key) => LocalizationManager.Instance.GetString(key, ResourceManager);

    /// <summary>The text of <paramref name="key"/>, a composite format filled with <paramref name="args"/>.</summary>
    public static string Format(string key, params object?[] args)
        => LocalizationManager.Instance.Format(key, ResourceManager, args);
}
