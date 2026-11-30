using Joufflu.FileExplorer.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// Base of the explorer controls : the source whose content they display and through which they navigate. Several
/// controls share the same source, so they all show the same opened directory.
/// </summary>
public abstract class ExplorerControl : Control
{
    #region Dependency Properties

    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(IExplorerSource),
        typeof(ExplorerControl),
        new PropertyMetadata(
            null,
            (d, e) => ((ExplorerControl)d).OnSourceChanged(
                e.OldValue as IExplorerSource,
                e.NewValue as IExplorerSource)));

    // Attached : WPF only carries an inherited value across the elements in between (the Grid of the Explorer
    // template) for an attached property, a plain one stopping at the first element that doesn't own it.
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.RegisterAttached(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(ExplorerControl),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    #endregion

    /// <summary>
    /// Only browsing and opening the nodes, false by default : renaming, copying, cutting, pasting, deleting,
    /// creating a directory, dropping and dragging out are turned off, their menu items and shortcuts with them.
    /// Inherited, so setting it on an <see cref="Explorer"/> makes its tree and list read only too.
    /// </summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public static bool GetIsReadOnly(DependencyObject element) => (bool)element.GetValue(IsReadOnlyProperty);
    public static void SetIsReadOnly(DependencyObject element, bool value) => element.SetValue(IsReadOnlyProperty, value);

    /// <summary>
    /// The source whose nodes the control shows, null until one is bound.
    /// </summary>
    public IExplorerSource? Source
    {
        get => (IExplorerSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>
    /// The control is given another source ; a derived control overrides it to track the directory it opens.
    /// </summary>
    protected virtual void OnSourceChanged(IExplorerSource? previous, IExplorerSource? source) { }
}
