using Joufflu.FileExplorer.Controls.Base;

namespace Joufflu.FileExplorer.Tests.Controls;

/// <summary>The selection a box drawn in the list leaves, as in the Windows explorer.</summary>
public class BoxSelectionTests
{
    [Test]
    public void A_box_selects_only_what_it_touches()
    {
        IReadOnlyList<object> selection = BoxSelection.Select(["a", "b"], ["c"], isToggling: false);

        Assert.That(selection, Is.EqualTo(new[] { "c" }));
    }

    [Test]
    public void A_box_drawn_with_ctrl_toggles_what_it_touches()
    {
        IReadOnlyList<object> selection = BoxSelection.Select(["a", "b"], ["b", "c"], isToggling: true);

        Assert.That(selection, Is.EquivalentTo(new[] { "a", "c" }));
    }
}
