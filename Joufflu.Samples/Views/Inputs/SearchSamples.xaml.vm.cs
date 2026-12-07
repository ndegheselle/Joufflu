using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Joufflu.Samples.Views.Inputs;

public partial class SearchSamplesViewModel : ObservableObject
{
    /// <summary>The search text, updated once typing settles.</summary>
    [ObservableProperty]
    private string? _query;

    /// <summary>What the last <see cref="SearchCommand"/> received, shown next to the sample.</summary>
    [ObservableProperty]
    private string _lastSearch = "Type to search.";

    public string SearchCode =>
        "<!-- MVVM: SearchText is two-way by default and only updates once typing settles -->\n" +
        "<inputs:Search SearchText=\"{Binding Query}\" />\n" +
        "<!-- or a command, executed with the text -->\n" +
        "<inputs:Search SearchCommand=\"{Binding SearchCommand}\" />\n\n" +
        "// code-behind: search.SearchChanged += text => Filter(text);";

    [RelayCommand]
    private void Search(string? text) =>
        LastSearch = string.IsNullOrEmpty(text) ? "Search cleared." : $"Searched for \"{text}\".";
}
