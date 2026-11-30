using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Joufflu.Helpers;

namespace Joufflu.FileExplorer.Controls.Base;

/// <summary>
/// Selects the items of a list by drawing a box from its empty space, the way the Windows explorer does : the items
/// the box touches are selected, toggled when Ctrl is held, and a click on the empty space clears the selection.
/// </summary>
internal sealed class BoxSelection
{
    private readonly ListBox _list;

    /// <summary>Where the box started, relative to the list ; null while no box is being drawn.</summary>
    private Point? _start;
    private bool _isToggling;
    private object[] _initialSelection = [];
    private BoxAdorner? _adorner;

    public BoxSelection(ListBox list)
    {
        _list = list;
        _list.PreviewMouseLeftButtonDown += List_PreviewMouseLeftButtonDown;
        _list.PreviewMouseRightButtonDown += List_PreviewMouseRightButtonDown;
        _list.MouseMove += List_MouseMove;
        _list.MouseLeftButtonUp += List_MouseLeftButtonUp;
        _list.LostMouseCapture += List_LostMouseCapture;
    }

    public void Detach()
    {
        End();
        _list.PreviewMouseLeftButtonDown -= List_PreviewMouseLeftButtonDown;
        _list.PreviewMouseRightButtonDown -= List_PreviewMouseRightButtonDown;
        _list.MouseMove -= List_MouseMove;
        _list.MouseLeftButtonUp -= List_MouseLeftButtonUp;
        _list.LostMouseCapture -= List_LostMouseCapture;
    }

    /// <summary>
    /// The selection a box leaves : what it touches, or with <paramref name="isToggling"/> (Ctrl held) the
    /// <paramref name="initial"/> selection with the touched items toggled.
    /// </summary>
    public static IReadOnlyList<object> Select(IReadOnlyList<object> initial, IReadOnlyList<object> touched, bool isToggling)
    {
        if (!isToggling)
            return touched;

        return [.. initial.Where(item => !touched.Contains(item)), .. touched.Where(item => !initial.Contains(item))];
    }

    private void List_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsOnEmptySpace(e.OriginalSource as DependencyObject))
            return;

        _start = e.GetPosition(_list);
        _isToggling = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        _initialSelection = [.. _list.SelectedItems.Cast<object>()];
        // Pressing on the empty space clears the selection right away, as in Windows, unless Ctrl adds to it.
        if (!_isToggling)
            _list.UnselectAll();

        _list.Focus();
        _list.CaptureMouse();
        e.Handled = true;
    }

    /// <summary>
    /// A right click on the empty space clears the selection too, unless Ctrl is held : the menu that opens is the one
    /// of the folder, not of the nodes. Left unhandled, so that menu still opens.
    /// </summary>
    private void List_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsOnEmptySpace(e.OriginalSource as DependencyObject) && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            _list.UnselectAll();
    }

    private void List_MouseMove(object sender, MouseEventArgs e)
    {
        if (_start is not Point start)
            return;

        Point position = e.GetPosition(_list);
        if (_adorner == null && !HasMovedEnough(start, position))
            return;

        var box = new Rect(start, position);
        ShowBox(box);
        ApplySelection(Select(_initialSelection, GetTouchedItems(box), _isToggling));
    }

    private void List_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_start == null)
            return;

        End();
        e.Handled = true;
    }

    private void List_LostMouseCapture(object sender, MouseEventArgs e) => End();

    private void End()
    {
        _start = null;
        if (_adorner != null)
        {
            AdornerLayer.GetAdornerLayer(_list)?.Remove(_adorner);
            _adorner = null;
        }

        if (_list.IsMouseCaptured)
            _list.ReleaseMouseCapture();
    }

    /// <summary>
    /// Inside the list but outside of any item, of the column headers and of the scroll bars.
    /// </summary>
    private static bool IsOnEmptySpace(DependencyObject? source)
    {
        if (source == null)
            return false;

        return MoreVisualTreeHelper.FindSelfOrParent(source, typeof(ListBoxItem)) == null
            && MoreVisualTreeHelper.FindSelfOrParent(source, typeof(GridViewColumnHeader)) == null
            && MoreVisualTreeHelper.FindSelfOrParent(source, typeof(ScrollBar)) == null;
    }

    private static bool HasMovedEnough(Point start, Point position)
        => Math.Abs(position.X - start.X) >= SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(position.Y - start.Y) >= SystemParameters.MinimumVerticalDragDistance;

    /// <summary>The items whose row the box touches, among the ones displayed.</summary>
    private List<object> GetTouchedItems(Rect box)
    {
        List<object> touched = [];
        foreach (object item in _list.Items)
        {
            if (_list.ItemContainerGenerator.ContainerFromItem(item) is not ListBoxItem container || !container.IsVisible)
                continue;

            Rect bounds = container.TransformToAncestor(_list).TransformBounds(new Rect(container.RenderSize));
            if (bounds.IntersectsWith(box))
                touched.Add(item);
        }

        return touched;
    }

    /// <summary>Changes only what differs, so the items staying selected don't flicker.</summary>
    private void ApplySelection(IReadOnlyList<object> selection)
    {
        foreach (object item in _list.SelectedItems.Cast<object>().Where(item => !selection.Contains(item)).ToList())
            _list.SelectedItems.Remove(item);

        foreach (object item in selection.Where(item => !_list.SelectedItems.Contains(item)))
            _list.SelectedItems.Add(item);
    }

    private void ShowBox(Rect box)
    {
        if (_adorner == null)
        {
            AdornerLayer? layer = AdornerLayer.GetAdornerLayer(_list);
            if (layer == null)
                return;

            _adorner = new BoxAdorner(_list);
            layer.Add(_adorner);
        }

        _adorner.Box = box;
    }

    /// <summary>The box being drawn, in the primary color of the theme.</summary>
    private sealed class BoxAdorner : Adorner
    {
        private Rect _box;

        public BoxAdorner(UIElement list) : base(list)
        {
            IsHitTestVisible = false;
        }

        public Rect Box
        {
            get => _box;
            set
            {
                _box = value;
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var brush = AdornedElement is FrameworkElement element
                ? element.TryFindResource(Joufflu.Brushes.PrimaryBrush) as Brush
                : null;
            brush ??= SystemColors.HighlightBrush;

            Brush fill = brush.Clone();
            fill.Opacity = 0.2;
            drawingContext.DrawRectangle(fill, new Pen(brush, 1), _box);
        }
    }
}
