using System.Resources;
using Joufflu.Localization;

namespace Joufflu.FileExplorer.Localization;

/// <summary>
/// A text of the file explorer in the language of <see cref="LocalizationManager.Culture"/> :
/// <c>Header="{localization:ExplorerText Copy}"</c>. The keys are those of <c>Localization/Strings.resx</c>.
/// </summary>
public class ExplorerTextExtension : LocalizedTextExtension
{
    public ExplorerTextExtension()
    {
    }

    public ExplorerTextExtension(string key) : base(key)
    {
    }

    protected override ResourceManager BuiltIn => ExplorerTexts.ResourceManager;
}

/// <summary>
/// The texts of the file explorer, for the code.
/// </summary>
/// <remarks>
/// The keys are written by hand rather than generated from the .resx : the generation runs after the first pass of
/// the WPF markup compiler, which then doesn't find them. A test checks they match <c>Strings.resx</c>.
/// </remarks>
internal static class ExplorerTexts
{
    public static readonly ResourceManager ResourceManager =
        new("Joufflu.FileExplorer.Localization.Strings", typeof(ExplorerTexts).Assembly);

    public const string SizeBytes = nameof(SizeBytes);
    public const string SizeKilobytes = nameof(SizeKilobytes);
    public const string SizeMegabytes = nameof(SizeMegabytes);
    public const string SizeGigabytes = nameof(SizeGigabytes);
    public const string ClipboardUnavailable = nameof(ClipboardUnavailable);
    public const string ElementsCopied = nameof(ElementsCopied);
    public const string ElementsCut = nameof(ElementsCut);
    public const string PathCopied = nameof(PathCopied);
    public const string Extracted = nameof(Extracted);
    public const string InvalidName = nameof(InvalidName);
    public const string OperationFailed = nameof(OperationFailed);
    public const string NewFolderName = nameof(NewFolderName);
    public const string CopySuffix = nameof(CopySuffix);

    /// <summary>The text of <paramref name="key"/>, one of the constants of this class.</summary>
    public static string Get(string key) => LocalizationManager.Instance.GetString(key, ResourceManager);

    /// <summary>The text of <paramref name="key"/>, a composite format filled with <paramref name="args"/>.</summary>
    public static string Format(string key, params object?[] args)
        => LocalizationManager.Instance.Format(key, ResourceManager, args);
}
