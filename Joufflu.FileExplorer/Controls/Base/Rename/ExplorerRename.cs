using Joufflu.FileExplorer.Nodes;
using Joufflu.Helpers;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Joufflu.FileExplorer.Controls.Base.Rename
{
    /// <summary>
    /// Turns a <see cref="TextBox"/> into the editable name of the node being renamed : it takes the focus as it is
    /// displayed, with the name selected the way the Windows explorer does, Enter and the loss of the focus validate
    /// what has been typed and Escape gives it up. Tab validates it too and goes on with the next node displayed
    /// (Shift+Tab the previous one), as the Windows explorer does.
    /// </summary>
    /// <remarks>
    /// An attached behaviour rather than a control of its own : the box is a plain <see cref="TextBox"/>, so it keeps
    /// the style the application gives to them.
    /// </remarks>
    public static class ExplorerRename
    {
        /// <summary>
        /// Command ending the edition, that of the control displaying the box in practice : run with the
        /// <see cref="ExplorerNodeRename"/> of the typed name, or with null when the edition has been given up.
        /// Setting it is what wires the behaviour.
        /// </summary>
        public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
            "Command",
            typeof(ICommand),
            typeof(ExplorerRename),
            new PropertyMetadata(null, OnCommandChanged));

        public static ICommand? GetCommand(DependencyObject element) => (ICommand?)element.GetValue(CommandProperty);

        public static void SetCommand(DependencyObject element, ICommand? value)
            => element.SetValue(CommandProperty, value);

        private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBox box)
                return;

            box.Loaded -= OnLoaded;
            Detach(box);

            if (e.NewValue == null)
                return;

            box.Loaded += OnLoaded;
            box.PreviewKeyDown += OnPreviewKeyDown;
            box.LostKeyboardFocus += OnLostKeyboardFocus;
        }

        private static void OnLoaded(object sender, RoutedEventArgs e)
        {
            var box = (TextBox)sender;

            // Focused once the row displaying the box is rendered : it is not part of the tree the keyboard reaches
            // while the item container is still being built.
            box.Dispatcher.BeginInvoke(
                DispatcherPriority.Input,
                new Action(
                    () =>
                    {
                        box.Focus();
                        SelectBaseName(box);
                    }));
        }

        private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var box = (TextBox)sender;

            switch (e.Key)
            {
                case Key.Enter:
                    End(box, validate: true);
                    break;
                case Key.Tab:
                    End(box, validate: true, step: Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1);
                    break;
                case Key.Escape:
                    End(box, validate: false);
                    break;
                default:
                    return;
            }

            // Handled so that the list doesn't act on the key as well.
            e.Handled = true;
        }

        private static void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
            // The focus leaving the box validates what has been typed, as the Windows explorer does.
            => End((TextBox)sender, validate: true);

        /// <summary>
        /// Ends the edition : the command is run with the typed name when <paramref name="validate"/> is true, and
        /// with null when the edition has been given up.
        /// </summary>
        /// <param name="step">
        /// 1 to go on with the node displayed after this one, -1 with the one before it, 0 to end the edition.
        /// </param>
        private static void End(TextBox box, bool validate, int step = 0)
        {
            ICommand? command = GetCommand(box);
            // Found before the command runs : the rename may move the node in a sorted list.
            IExplorerNode? next = step == 0 ? null : FindAdjacentNode(box, step);

            // Detached first : the command makes the box disappear, which moves the focus and would end the edition a
            // second time.
            Detach(box);
            RestoreFocus(box);

            ExplorerNodeRename? rename = validate && box.DataContext is IExplorerNode node
                ? new ExplorerNodeRename(node, box.Text) { Next = next }
                : null;

            if (command?.CanExecute(rename) == true)
                command.Execute(rename);
        }

        /// <summary>
        /// Node displayed <paramref name="step"/> items away from the one of the box, among the items of the same
        /// items control (the list, or the siblings in a tree), in the order they are displayed. Null when there is
        /// none.
        /// </summary>
        private static IExplorerNode? FindAdjacentNode(TextBox box, int step)
        {
            for (DependencyObject? element = box; element != null; element = MoreVisualTreeHelper.GetParent(element))
            {
                if (ItemsControl.ItemsControlFromItemContainer(element) is not ItemsControl owner)
                    continue;

                // The items in their displayed order, sorted and filtered, as many as there are realized or not.
                int index = owner.Items.IndexOf(owner.ItemContainerGenerator.ItemFromContainer(element));
                int adjacent = index + step;
                if (index < 0 || adjacent < 0 || adjacent >= owner.Items.Count)
                    return null;

                return owner.Items[adjacent] as IExplorerNode;
            }

            return null;
        }

        private static void Detach(TextBox box)
        {
            box.PreviewKeyDown -= OnPreviewKeyDown;
            box.LostKeyboardFocus -= OnLostKeyboardFocus;
        }

        /// <summary>
        /// Name without its extension, as the Windows explorer selects it : typing replaces the name only, and the
        /// extension is kept unless it is edited on purpose.
        /// </summary>
        private static void SelectBaseName(TextBox box)
        {
            // A directory has no extension, "v1.2" being a whole name.
            int length = box.DataContext is IExplorerDirectory
                ? box.Text.Length
                : box.Text.Length - Path.GetExtension(box.Text).Length;

            box.Select(0, Math.Max(length, 0));
        }

        /// <summary>
        /// Gives the focus back to the row of the box, which disappears with the edition : without it the focus goes
        /// back to the window and the list cannot be walked with the keyboard anymore.
        /// </summary>
        private static void RestoreFocus(TextBox box)
        {
            if (!box.IsKeyboardFocusWithin)
                return;

            for (DependencyObject? element = MoreVisualTreeHelper.GetParent(box); element != null;
                element = MoreVisualTreeHelper.GetParent(element))
            {
                if (element is UIElement { Focusable: true } focusable && focusable.Focus())
                    return;
            }
        }
    }
}
