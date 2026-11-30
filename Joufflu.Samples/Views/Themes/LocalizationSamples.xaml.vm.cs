using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Joufflu.Feedback;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;
using Joufflu.Localization;

namespace Joufflu.Samples.Views.Themes;

public class LocalizationSamplesViewModel : ObservableObject
{
    public const string English = "en";
    public const string French = "fr";

    /// <summary>Explorer showing the texts of the chosen language.</summary>
    public IExplorerSource Source { get; }

    /// <summary>
    /// The language picked, <see cref="English"/> or <see cref="French"/>. It sets
    /// <see cref="LocalizationManager.Culture"/>, so every Joufflu control of the gallery follows, not only this page.
    /// </summary>
    public string Language
    {
        get => LocalizationManager.Instance.Culture.TwoLetterISOLanguageName == French ? French : English;
        set
        {
            if (value == Language)
                return;

            LocalizationManager.Instance.Culture = new CultureInfo(value);
            OnPropertyChanged();
        }
    }

    public string SetupCode =>
        """
        // App.xaml.cs — OnStartup
        using System.Globalization;
        using Joufflu.Localization;

        LocalizationManager.Instance.Culture = new CultureInfo("fr");
        """;

    public string SwitcherCode =>
        """
        // Assigning the culture while the app runs updates the texts already displayed.
        public string Language
        {
            get => LocalizationManager.Instance.Culture.TwoLetterISOLanguageName;
            set => LocalizationManager.Instance.Culture = new CultureInfo(value);
        }

        <!-- Two RadioButtons mapped to the language with EnumMatchToBooleanConverter -->
        <RadioButton Content="English"
            IsChecked="{Binding Language, Converter={StaticResource EnumMatch}, ConverterParameter=en, Mode=TwoWay}" />
        <RadioButton Content="Français"
            IsChecked="{Binding Language, Converter={StaticResource EnumMatch}, ConverterParameter=fr, Mode=TwoWay}" />

        <fileExplorer:Explorer Source="{Binding Source}" />
        """;

    public string AddSourceCode =>
        """
        // MyApp/Localization/JouffluTexts.de.resx, keys of the package's neutral Strings.resx:
        //   <data name="Copy" xml:space="preserve"><value>Kopieren</value></data>
        var texts = new ResourceManager("MyApp.Localization.JouffluTexts", typeof(App).Assembly);
        LocalizationManager.Instance.AddSource(texts);
        LocalizationManager.Instance.Culture = new CultureInfo("de");
        """;

    public LocalizationSamplesViewModel(IToastService toasts)
    {
        Source = new FileSystemSource(Directory.GetCurrentDirectory(), toasts);
        Source.Open();
    }
}
