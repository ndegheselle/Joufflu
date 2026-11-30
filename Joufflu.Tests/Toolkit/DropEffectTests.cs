using System.Windows;
using Joufflu.Toolkit;

namespace Joufflu.Tests.Toolkit;

/// <summary>
/// The effect a drop happens with when a target accepts several, picked by the keys held like the Windows explorer.
/// </summary>
public class DropEffectTests
{
    private const DragDropEffects CopyOrMove = DragDropEffects.Copy | DragDropEffects.Move;

    [Test]
    public void Moves_when_no_key_is_held()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(CopyOrMove, DragDropEffects.All, DragDropKeyStates.None);

        Assert.That(effect, Is.EqualTo(DragDropEffects.Move));
    }

    [Test]
    public void Copies_when_ctrl_is_held()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(CopyOrMove, DragDropEffects.All, DragDropKeyStates.ControlKey);

        Assert.That(effect, Is.EqualTo(DragDropEffects.Copy));
    }

    [Test]
    public void Uses_the_default_effect_when_no_key_is_held()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(CopyOrMove, DragDropEffects.All, DragDropKeyStates.None, DragDropEffects.Copy);

        Assert.That(effect, Is.EqualTo(DragDropEffects.Copy));
    }

    [Test]
    public void Moves_when_shift_is_held_whatever_the_default_effect()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(CopyOrMove, DragDropEffects.All, DragDropKeyStates.ShiftKey, DragDropEffects.Copy);

        Assert.That(effect, Is.EqualTo(DragDropEffects.Move));
    }

    [Test]
    public void Copies_when_the_source_only_allows_a_copy()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(CopyOrMove, DragDropEffects.Copy, DragDropKeyStates.ShiftKey);

        Assert.That(effect, Is.EqualTo(DragDropEffects.Copy));
    }

    [Test]
    public void Keeps_the_single_effect_of_the_target_whatever_the_keys()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(DragDropEffects.Copy, DragDropEffects.All, DragDropKeyStates.ShiftKey);

        Assert.That(effect, Is.EqualTo(DragDropEffects.Copy));
    }

    [Test]
    public void Refuses_the_drop_when_the_source_allows_none_of_the_effects()
    {
        DragDropEffects effect = DropTarget.ChooseEffect(DragDropEffects.Move, DragDropEffects.Copy, DragDropKeyStates.None);

        Assert.That(effect, Is.EqualTo(DragDropEffects.None));
    }
}
