using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Localization;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Schedule;

/// <summary>[S-21872] The colour a calendar's mark is drawn in: the calendar's own, the accent where none tells calendars apart, a birthday's quiet.</summary>
public static class EventColours
{
    public static Brush Of(string? colour) => colour is null ? Family.Brush(ColourRole.Accent) : Family.Data(colour);

    public static Brush Of(EventRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.Birthday is not null ? Family.Brush(ColourRole.TextTertiary) : Of(row.Colour);
    }
}

/// <summary>[S-21874] The small parts the calendar and meeting cards share.</summary>
public static class ScheduleParts
{
    /// <summary>
    /// [S-21874] Join: 24 high, its word in Caption with 8 either side, plain; <paramref name="near"/> the start (and while it runs) in the accent.
    /// </summary>
    public static Button Join(bool near, Action run)
    {
        var button = ControlsBlock.TextButton(Str.Schedule_Join.Text(), near, run);
        button.Height = CardForms.Of(EventRowLayout.JoinHeight);
        button.MinWidth = CardForms.Of(EventRowLayout.JoinWidth);
        button.Padding = new Thickness(FamilySpace.S1, 0, FamilySpace.S1, 0);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        if (button.Content is TextBlock word)
        {
            Family.Step(word, FamilyType.Caption);
        }

        return button;
    }
}
