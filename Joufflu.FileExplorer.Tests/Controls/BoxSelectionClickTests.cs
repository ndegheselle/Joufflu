using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Joufflu.FileExplorer.Controls.Base;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>A click on the empty space of a list, as <see cref="BoxSelection"/> handles it.</summary>
[Apartment(ApartmentState.STA)]
public class BoxSelectionClickTests
{
    private Window _window = null!;
    private ListBox _list = null!;

    [SetUp]
    public void Show()
    {
        _list = new ListBox { SelectionMode = SelectionMode.Extended, ItemsSource = new[] { "a", "b" } };
        _window = new Window
        {
            Width = 300,
            Height = 200,
            Left = -10000,
            ShowActivated = false,
            ShowInTaskbar = false,
            Content = _list
        };
        _window.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        _ = new BoxSelection(_list);
        _list.SelectedItems.Add("a");
    }

    [TearDown]
    public void Close() => _window.Close();

    [Test]
    public void A_click_on_the_empty_space_clears_the_selection()
    {
        // Raised on the list itself : a point inside of it but outside of any item.
        Click(_list);

        Assert.That(_list.SelectedItems, Is.Empty);
    }

    [Test]
    public void A_click_on_an_item_is_left_to_the_list()
    {
        var item = (ListBoxItem)_list.ItemContainerGenerator.ContainerFromItem("b");

        Click(item);

        Assert.That(_list.SelectedItems, Is.Not.Empty);
    }

    [Test]
    public void A_right_click_on_the_empty_space_clears_the_selection()
    {
        RightClick(_list);

        Assert.That(_list.SelectedItems, Is.Empty);
    }

    /// <summary>The press of a right click on <paramref name="target"/>, which is what opens the menu.</summary>
    private static void RightClick(UIElement target)
        => target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right)
        {
            RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent,
            Source = target
        });

    /// <summary>A left click, pressed and released on <paramref name="target"/>.</summary>
    private static void Click(UIElement target)
    {
        foreach (RoutedEvent routedEvent in new[]
                 {
                     UIElement.PreviewMouseLeftButtonDownEvent, UIElement.MouseLeftButtonDownEvent,
                     UIElement.PreviewMouseLeftButtonUpEvent, UIElement.MouseLeftButtonUpEvent,
                 })
        {
            target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = routedEvent,
                Source = target
            });
        }
    }
}
