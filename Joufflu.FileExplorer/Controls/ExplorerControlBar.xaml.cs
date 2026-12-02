using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Input;
using Joufflu.FileExplorer.Controls.Base;
using Joufflu.FileExplorer.FileSystem;
using Joufflu.FileExplorer.Nodes;

namespace Joufflu.FileExplorer.Controls
{
    /// <summary>
    /// Shows where the source has navigated : a breadcrumb of the path leading to the opened directory, each of its
    /// directories reopened by a click, back and forward buttons through the history of the source (see
    /// <see cref="ExplorerHistory"/>), a button going up to the parent of the opened one and one copying its path.
    /// </summary>
    /// <remarks>
    /// Everything comes from the <see cref="ExplorerControl.Source"/>, so a bar and any other control sharing that
    /// source stay in sync whichever one navigates.
    /// </remarks>
    [TemplatePart(Name = PartBreadcrumb, Type = typeof(ScrollViewer))]
    public partial class ExplorerControlBar : ExplorerControl
    {
        private const string PartBreadcrumb = "PART_Breadcrumb";

        private ScrollViewer? _breadcrumb;

        // History of the source, tracked while the bar is loaded so that a bar thrown away doesn't stay referenced by
        // a source that outlives it.
        private ExplorerHistory? _history;

        static ExplorerControlBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(ExplorerControlBar),
                new FrameworkPropertyMetadata(typeof(ExplorerControlBar)));
        }

        public ExplorerControlBar()
        {
            Loaded += ExplorerControlBar_Loaded;
            Unloaded += ExplorerControlBar_Unloaded;
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (_breadcrumb != null)
                _breadcrumb.ScrollChanged -= OnBreadcrumbScrollChanged;

            _breadcrumb = GetTemplateChild(PartBreadcrumb) as ScrollViewer;

            if (_breadcrumb != null)
                _breadcrumb.ScrollChanged += OnBreadcrumbScrollChanged;
        }

        #region Navigation history

        /// <summary>Reopens the directory opened before the current one.</summary>
        [RelayCommand(CanExecute = nameof(CanGoBack))]
        private Task Back() => GoBack();

        /// <summary>Reopens the directory left by going back.</summary>
        [RelayCommand(CanExecute = nameof(CanGoForward))]
        private Task Forward() => GoForward();

        private bool CanGoBack() => _history?.CanGoBack == true;

        private bool CanGoForward() => _history?.CanGoForward == true;

        protected override void OnSourceChanged(IExplorerSource? previous, IExplorerSource? source)
        {
            if (IsLoaded)
                TrackHistory(source);
        }

        private void ExplorerControlBar_Loaded(object sender, RoutedEventArgs e) => TrackHistory(Source);

        private void ExplorerControlBar_Unloaded(object sender, RoutedEventArgs e) => TrackHistory(null);

        /// <summary>Follows the history of a source, so that the back and forward buttons are enabled when they can go.</summary>
        private void TrackHistory(IExplorerSource? source)
        {
            if (_history != null)
                _history.PropertyChanged -= OnHistoryChanged;

            _history = source == null ? null : ExplorerHistory.For(source);

            if (_history != null)
                _history.PropertyChanged += OnHistoryChanged;

            OnHistoryChanged(null, null);
        }

        private void OnHistoryChanged(object? sender, PropertyChangedEventArgs? e)
        {
            BackCommand.NotifyCanExecuteChanged();
            ForwardCommand.NotifyCanExecuteChanged();
        }

        #endregion

        /// <summary>Opens a directory of the breadcrumb, or the parent of the opened one.</summary>
        [RelayCommand]
        private async Task Open(IExplorerNode? directory)
        {
            if (Source != null && directory != null)
                await Source.Open(directory);
        }

        /// <summary>
        /// Copies the path of the opened directory. A <see cref="FileSystemSource"/> confirms it with a toast; another
        /// source only gets the path in the clipboard.
        /// </summary>
        [RelayCommand]
        private void CopyPath(IExplorerNode? directory)
        {
            if (directory == null)
                return;

            if (Source is FileSystemSource diskSource)
                diskSource.CopyPath(directory);
            else
                Clipboard.SetText(directory.Path);
        }

        /// <summary>
        /// Keeps the opened directory, at the end of the breadcrumb, in sight : a path too long to be shown entirely
        /// would otherwise be scrolled on its first directories.
        /// </summary>
        private static void OnBreadcrumbScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.ExtentWidthChange != 0)
                ((ScrollViewer)sender).ScrollToRightEnd();
        }
    }
}
