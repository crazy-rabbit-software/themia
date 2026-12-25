using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Schedule;

/// <summary>[S-22900] An event of a list, laid by <see cref="EventEntryLayout"/>.</summary>
public sealed partial class EventEntryView : SchedulePanel
{
    private readonly TextRuler _ruler = new();
    private readonly Border _bar = new() { CornerRadius = Family.Round(FamilySpace.S1, FamilyShape.Row1) };
    private readonly TextBlock _name = Family.Text(FamilyType.Body);
    private readonly TextBlock _when = Family.Text(FamilyType.Caption);
    private EventRow? _row;

    public EventEntryView() => Family.Figures(_when);

    /// <summary>The event it shows.</summary>
    public EventRow? Row => _row;

    public void Show(EventRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        _row = row;
        Changed();
    }

    protected override void Write(double width, double height)
    {
        if (_row is not { } row)
        {
            return;
        }

        var entry = EventEntryLayout.Of(row, width, height, Strings.Current, _ruler.Wide);
        _bar.Background = EventColours.Of(row);
        _bar.Opacity = row.Quiet ? DayTrack.OverShade : 1;
        Stand(_bar, entry.Bar);
        Say(_name, entry.Name);
        if (entry.When is { } when)
        {
            Say(_when, when);
        }
    }

    private void Say(TextBlock block, EventText text)
    {
        Family.Step(block, text.Step);
        block.TextDecorations = text.Struck ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
        block.Inlines.Clear();
        foreach (var piece in text.Pieces)
        {
            block.Inlines.Add(Family.Run(text.Step, piece.Role, piece.Text));
        }

        Stand(block, text.Box);
    }
}
