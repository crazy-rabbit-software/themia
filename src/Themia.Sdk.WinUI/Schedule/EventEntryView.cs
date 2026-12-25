using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Schedule;

/// <summary>[S-22900] An event of a list, laid by <see cref="EventEntryLayout"/>; <paramref name="joined"/> runs on its Join, which only a day's list draws ([S-23342]).</summary>
public sealed partial class EventEntryView(Action joined) : SchedulePanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<Border> _bars = [];
    private readonly Dictionary<EventPart, TextBlock> _texts = [];
    private readonly Dictionary<bool, Button> _joins = [];
    private readonly Border _now = NowLineView.Stroke();
    private EventRow? _row;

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
        Bar(0, entry.Bar, row.Birthday is not null);
        for (var i = 0; i < entry.Beside.Count; i++)
        {
            Bar(i + 1, entry.Beside[i], birthday: false);
        }

        Say(entry.Name);
        if (entry.When is { } when)
        {
            Say(when);
        }

        foreach (var time in entry.Times)
        {
            Say(time);
        }

        if (entry.Now is { } now)
        {
            Stand(_now, now);
        }

        if (entry.Join is { } join)
        {
            Stand(_joins.TryGetValue(row.Near, out var button) ? button : _joins[row.Near] = ScheduleParts.Join(row.Near, joined), join);
        }
    }

    private void Bar(int index, EventBar bar, bool birthday)
    {
        while (_bars.Count <= index)
        {
            _bars.Add(new Border());
        }

        var border = _bars[index];
        var round = Family.Round(FamilySpace.S1, FamilyShape.Row1).TopLeft;
        border.CornerRadius = new CornerRadius(bar.RoundTop ? round : 0, bar.RoundTop ? round : 0, bar.RoundFoot ? round : 0, bar.RoundFoot ? round : 0);
        border.Background = birthday ? Family.Brush(ColourRole.TextTertiary) : EventColours.Of(bar.Colour);
        border.Opacity = bar.Quiet ? DayTrack.OverShade : 1;
        Stand(border, bar.Box);
    }

    private void Say(EventText text)
    {
        if (!_texts.TryGetValue(text.Part, out var block))
        {
            _texts[text.Part] = block = Family.Text(text.Step);
            if (text.Part != EventPart.Name)
            {
                Family.Figures(block);
            }
        }

        Family.Step(block, text.Step);
        block.TextAlignment = text.AtEnd ? TextAlignment.Right : TextAlignment.Left;
        block.TextDecorations = text.Struck ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
        block.Inlines.Clear();
        foreach (var piece in text.Pieces)
        {
            block.Inlines.Add(Family.Run(text.Step, piece.Role, piece.Text));
        }

        Stand(block, text.Box);
    }
}

/// <summary>[S-23341] The line of now between two events of a day: the time in the column of times, a line from there to the card's inset; without the column the line alone.</summary>
public sealed partial class NowLineView : SchedulePanel
{
    private readonly TextRuler _ruler = new();
    private readonly TextBlock _time = Family.Text(FamilyType.Caption with { SemiBold = true });
    private readonly Border _line = Stroke();
    private readonly string _now;
    private readonly EventTimes? _times;

    /// <param name="now">The time it is.</param>
    /// <param name="over">The event it stands over: its column of times is the line's.</param>
    public NowLineView(string now, EventRow? over)
    {
        (_now, _times) = (now, over?.Track?.Times);
        _time.TextAlignment = TextAlignment.Right;
        _time.Text = now;
        Family.Figures(_time);
    }

    /// <summary>The stroke now is marked with.</summary>
    internal static Border Stroke() => new() { Background = Family.Brush(ColourRole.TextPrimary), CornerRadius = new CornerRadius(FamilyShape.Stroke) };

    protected override void Write(double width, double height)
    {
        var step = FamilyType.Caption with { SemiBold = true };
        var (side, column, tall) = (EventEntryLayout.Side(width), EventEntryLayout.Column(width, _times), Math.Ceiling(step.LineHeight));
        var words = Math.Ceiling(_ruler.Wide(_now, step));

        // In the column of times, on a narrow card before the line; a narrower one has the line alone.
        var own = column > 0 && words <= column + FamilySpace.S1;
        var says = own || width - (2 * side) - words - FamilySpace.S2 >= FamilySpace.S6;
        if (says)
        {
            Stand(_time, own ? new GraphBox(side - FamilySpace.S1, Math.Floor((height - tall) / 2), column + FamilySpace.S1, tall) : new GraphBox(side, Math.Floor((height - tall) / 2), words, tall));
        }

        var from = own ? EventEntryLayout.BarStart(width, _times) : says ? side + words + FamilySpace.S2 : side;
        Stand(_line, new GraphBox(from, Math.Floor(height / 2) - 1, Math.Max(0, width - side - from), 2));
    }
}
