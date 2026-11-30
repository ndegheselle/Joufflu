using System.Windows;
using Joufflu.Assets.Fonts;
using Joufflu.Data.Localization;
using Joufflu.Data.Model;

namespace Joufflu.Data.Controls;

/// <summary>
/// The glyph a <see cref="EnumDataType"/> is read by, so a shape is taken in without reading it.
/// The name of the type is left to the tooltip.
/// </summary>
public class DataIcon : FontIcon
{
    static DataIcon()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataIcon), new FrameworkPropertyMetadata(typeof(FontIcon)));
    }

    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
        nameof(Type), typeof(EnumDataType?), typeof(DataIcon),
        new PropertyMetadata(EnumDataType.String, (d, _) => ((DataIcon)d).Refresh()));

    /// <summary>What the icon stands for. Null for a value of no type, like the manual null entry.</summary>
    public EnumDataType? Type
    {
        get => (EnumDataType?)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    public static readonly DependencyProperty InputProperty = DependencyProperty.Register(
        nameof(Input), typeof(EnumDataInput), typeof(DataIcon),
        new PropertyMetadata(EnumDataInput.Text, (d, _) => ((DataIcon)d).Refresh()));

    /// <summary>How a string is typed : a path has a glyph of its own, the type decides otherwise.</summary>
    public EnumDataInput Input
    {
        get => (EnumDataInput)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    public DataIcon() { Refresh(); }

    private void Refresh()
    {
        Text = GlyphOf(Type, Input);
        ToolTip = NameOf(Type, Input);
    }

    /// <summary>The glyph [type] typed through [input] is read by.</summary>
    public static string GlyphOf(EnumDataType? type, EnumDataInput input = EnumDataInput.Text)
    {
        if (input == EnumDataInput.File)
            return LucideFontIcons.File;

        return type switch
        {
            null => LucideFontIcons.CircleSlash,
            EnumDataType.Object => LucideFontIcons.Braces,
            EnumDataType.Array => LucideFontIcons.Brackets,
            EnumDataType.String => LucideFontIcons.Type,
            EnumDataType.Integer or EnumDataType.Number => LucideFontIcons.Hash,
            EnumDataType.Boolean => LucideFontIcons.ToggleLeft,
            EnumDataType.DateTime => LucideFontIcons.Calendar,
            EnumDataType.TimeSpan => LucideFontIcons.Timer,
            EnumDataType.Choice => LucideFontIcons.List,
            _ => LucideFontIcons.CircleHelp
        };
    }

    /// <summary>The name [type] typed through [input] is read by.</summary>
    public static string NameOf(EnumDataType? type, EnumDataInput input = EnumDataInput.Text)
    {
        if (input == EnumDataInput.File)
            return DataTexts.Get(DataTexts.TypePath);
        // The JSON literal, the same in every language.
        if (type == null)
            return "null";
        return DataTexts.Get(DataTexts.TypeKeyOf(type.Value));
    }
}
