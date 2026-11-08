using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Joufflu.Data.Controls;
using Joufflu.Data.Converters;
using Joufflu.Data.Model;
using Joufflu.Inputs.Controls;
// System.Windows carries a DataObject of its own; the tree's node is the one meant here.
using DataObject = Joufflu.Data.Model.DataObject;

namespace Joufflu.Data.Tests.Controls;

/// <summary>A path added from the Add menu of <see cref="DataEdit"/>.</summary>
[Apartment(ApartmentState.STA)]
public class DataEditTests
{
    private static readonly DataAddChoice Path = new(EnumDataType.String, EnumDataInput.File);

    private BindingErrors _errors = null!;
    private Window _window = null!;
    private DataObject _root = null!;

    /// <summary>Same as <see cref="DataFillBindingTests.StartApplication"/> : the first fixture creates the application.</summary>
    [OneTimeSetUp]
    public void StartApplication()
    {
        if (Application.Current != null)
            return;
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var joufflu = new ResourceDictionary { Source = new Uri("pack://application:,,,/Joufflu;component/Resources.xaml") };
        application.Resources.MergedDictionaries.Add(joufflu);
    }

    [SetUp]
    public void Show()
    {
        _errors = new BindingErrors();
        _root = new DataObject("");
        _window = new Window
        {
            Width = 400,
            Height = 300,
            Left = -10000,
            ShowActivated = false,
            ShowInTaskbar = false,
            Content = new DataEdit { Node = _root }
        };
        _window.Show();
        Settle();
    }

    [TearDown]
    public void Close()
    {
        _window.Close();
        _errors.Dispose();
    }

    private static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private void AddPath()
    {
        new DataObjectAddRow(_root).AddCommand.Execute(Path);
        Settle();
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
                yield return match;
            foreach (T descendant in Descendants<T>(child))
                yield return descendant;
        }
    }

    [Test]
    public void A_path_is_a_string_typed_as_a_file()
    {
        AddPath();

        DataValue path = (DataValue)_root.Properties.Single();
        Assert.Multiple(() =>
        {
            Assert.That(path.Type, Is.EqualTo(EnumDataType.String));
            Assert.That(path.Input, Is.EqualTo(EnumDataInput.File));
        });
    }

    [Test]
    public void A_path_is_edited_with_a_file_picker()
    {
        AddPath();

        Assert.That(Descendants<FilePicker>(_window), Is.Not.Empty);
    }

    [Test]
    public void Showing_a_path_traces_no_binding_failure()
    {
        AddPath();

        Assert.That(_errors.Messages, Is.Empty);
    }
}
