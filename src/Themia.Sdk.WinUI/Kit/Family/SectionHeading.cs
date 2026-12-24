using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-12812] A section's heading inside a card (a day of the agenda, the schedule or the week planner, a list's done
/// group): BodyStrong in the secondary role (primary for the current
/// one: today, the chosen day), the row's side inset. One part, so every list heads its sections alike.
/// [S-21609] The heading is 30 tall in every item size (<c>KitPlan.HeadingHeight</c>, whole grid cells), an item of the list's (<c>ItemMark</c>),
/// its title's box filling it with the words centred, so the rows under it touch it (WR-1, WR-2, WR-5: no space over a
/// section's first row, none between a heading and its rows).
/// </summary>
public static class SectionHeading
{
    /// <summary>A heading saying <paramref name="text"/>, <paramref name="height"/> tall, <paramref name="current"/> in the primary role.</summary>
    public static Grid Make(string text, double height, bool current = false)
    {
        var title = Family.Text(FamilyType.BodyStrong, current ? ColourRole.TextPrimary : ColourRole.TextSecondary, text);
        Fill(title, height);
        var heading = new Grid { Children = { title }, Height = height, Padding = Family.SideInset };
        Themia.App.Widgets.ItemMark.Mark(heading);
        return heading;
    }

    /// <summary>
    /// [S-21615] A heading with what stands behind its words (<paramref name="unit"/>, a day's date) and at its right (<paramref name="end"/>, what is under it),
    /// both Caption on the words' base line. What does not fit whole is not handed over (<c>ItemHeading.Says</c>); the words alone may be cut.
    /// </summary>
    public static Grid Make(string text, double height, bool current, string unit, string end)
    {
        var heading = Make(text, height, current);
        var title = heading.Children.OfType<TextBlock>().First();
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        if (unit.Length > 0)
        {
            title.Inlines.Clear();
            title.Inlines.Add(Family.Run(FamilyType.BodyStrong, current ? ColourRole.TextPrimary : ColourRole.TextSecondary, text));
            title.Inlines.Add(Family.Run(FamilyType.Caption, ColourRole.TextTertiary, unit));
        }

        if (end.Length > 0)
        {
            heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var after = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, end);
            Family.Figures(after);
            after.VerticalAlignment = VerticalAlignment.Top;

            // Caption's base line on the words': half the difference of the two lines lower than centred.
            var over = Math.Floor((height - FamilyType.Caption.LineHeight) / 2) + 1;
            after.Margin = new Thickness(FamilySpace.ColumnGap, over, 0, 0);
            Grid.SetColumn(after, 1);
            heading.Children.Add(after);
        }

        return heading;
    }

    /// <summary>[S-4402] Lead a heading with <paramref name="lead"/> (an app's 16 icon) before its words, the glyph's gap between them.</summary>
    public static void Lead(Grid heading, FrameworkElement lead)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(lead);
        if (heading.ColumnDefinitions.Count == 0)
        {
            heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        heading.ColumnDefinitions.Insert(0, new ColumnDefinition { Width = GridLength.Auto });
        foreach (var child in heading.Children.OfType<FrameworkElement>())
        {
            Grid.SetColumn(child, Grid.GetColumn(child) + 1);
        }

        lead.VerticalAlignment = VerticalAlignment.Center;
        lead.Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0);
        heading.Children.Add(lead);
    }

    /// <summary>
    /// [S-12834] A line's words in a band <paramref name="height"/> tall: the box fills the band (a text block's box is its
    /// lines and its padding, never stretched), the words centred in it, or on its top where <paramref name="top"/>.
    /// </summary>
    public static void Fill(TextBlock words, double height, bool top = false)
    {
        ArgumentNullException.ThrowIfNull(words);
        var line = words.LineHeight > 0 ? words.LineHeight : FamilyType.LineOf(words.FontSize);
        var spare = double.IsFinite(height) ? Math.Max(0, height - line) : 0;
        var over = top ? 0 : Math.Floor(spare / 2);
        var padding = new Thickness(0, over, 0, spare - over);
        words.VerticalAlignment = VerticalAlignment.Top;
        if (words.Padding != padding)
        {
            words.Padding = padding;
        }
    }
}
