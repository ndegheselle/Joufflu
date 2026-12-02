using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// The directories a source has opened, to go back and forward through them as the Windows explorer does. One history
/// per source, see <see cref="For"/>, so that the controls sharing a source share its history too.
/// </summary>
/// <remarks>
/// Kept beside the source rather than in it : every source gets one without implementing anything, and any way of
/// opening a directory is recorded, the history only watching <see cref="IExplorerSource.Current"/>. Paths are stored
/// rather than nodes : a source may replace the node of a directory whose content has changed.
/// </remarks>
internal sealed class ExplorerHistory : ObservableObject
{
    /// <summary>Entries kept at most, the oldest ones being dropped beyond.</summary>
    internal const int MaxCount = 50;

    private static readonly ConditionalWeakTable<IExplorerSource, ExplorerHistory> histories = [];

    private readonly IExplorerSource source;
    private readonly List<string> paths = [];
    private int index = -1;

    // The path Back or Forward is opening : reaching it moves through the history instead of recording a navigation.
    private string? expectedPath;
    private int expectedIndex;

    private ExplorerHistory(IExplorerSource source)
    {
        this.source = source;
        source.PropertyChanged += OnSourceChanged;
        if (source.Current != null)
            Record(source.Current.Path);
    }

    /// <summary>The history of a source, created the first time it is asked for.</summary>
    public static ExplorerHistory For(IExplorerSource source) => histories.GetValue(source, key => new ExplorerHistory(key));

    public bool CanGoBack => index > 0;

    public bool CanGoForward => index < paths.Count - 1;

    /// <summary>Reopens the directory opened before the current one, skipping the ones that aren't there anymore.</summary>
    public Task Back() => Go(-1);

    /// <summary>Reopens the directory left by <see cref="Back"/>, skipping the ones that aren't there anymore.</summary>
    public Task Forward() => Go(1);

    private async Task Go(int step)
    {
        int target = index + step;
        while (target >= 0 && target < paths.Count)
        {
            IExplorerDirectory? directory = Find(paths[target]);
            if (directory != null)
            {
                expectedPath = directory.Path;
                expectedIndex = target;
                await source.Open(directory);
                // Not opened (unreadable) : the history stays where it was.
                expectedPath = null;
                return;
            }

            // Gone from the source : the entry is dropped, and the next one in that direction tried.
            paths.RemoveAt(target);
            if (target < index)
            {
                index--;
                target--;
            }
            Notify();
        }
    }

    private void OnSourceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IExplorerSource.Current) || source.Current == null)
            return;

        string path = source.Current.Path;
        if (expectedPath != null && ExplorerPaths.AreEqual(path, expectedPath))
        {
            index = expectedIndex;
            expectedPath = null;
            Notify();
            return;
        }

        Record(path);
    }

    /// <summary>
    /// Records a directory just opened : the forward entries are dropped, and reopening the current directory (a
    /// reload) records nothing.
    /// </summary>
    private void Record(string path)
    {
        if (index >= 0 && ExplorerPaths.AreEqual(paths[index], path))
            return;

        paths.RemoveRange(index + 1, paths.Count - index - 1);
        paths.Add(path);
        if (paths.Count > MaxCount)
            paths.RemoveAt(0);
        index = paths.Count - 1;
        Notify();
    }

    /// <summary>
    /// The loaded directory of a path, walking down from the root, null when the source doesn't show it anymore.
    /// </summary>
    private IExplorerDirectory? Find(string path)
    {
        IExplorerDirectory? directory = source.Root;
        while (directory != null && !ExplorerPaths.AreEqual(directory.Path, path))
        {
            directory = directory.Children
                .OfType<IExplorerDirectory>()
                .FirstOrDefault(child => ExplorerPaths.IsSameOrAncestor(child.Path, path));
        }
        return directory;
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoForward));
    }
}
