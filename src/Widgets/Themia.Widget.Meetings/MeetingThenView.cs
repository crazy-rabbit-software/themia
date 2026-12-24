using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Schedule;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-21911] [S-21912] The meetings after the one a Meeting shows: their heading, then every one that stands whole in the box, each the calendar
/// widgets' one event row (<see cref="EventRowView"/>), a later day under its own heading. A row is an item: a click opens that meeting.
/// </summary>
internal sealed partial class MeetingThenView : PlacedPanel
{
    private readonly Heading _head = new();
    private readonly List<(Border Item, EventRowView Row)> _rows = [];
    private readonly List<Heading> _days = [];
    private readonly List<(UIElement Part, GraphBox Box)> _stood = [];
    private (double Width, double Height)? _laid;
    private IReadOnlyList<EventLine> _lines = [];
    private int _shown;
    private bool _headed;
    private bool _bare;

    /// <summary>A row was made: the view marks it and hooks its click, once.</summary>
    public Action<FrameworkElement>? Made { get; set; }

    /// <summary>A row shows this meeting from now on.</summary>
    public Action<FrameworkElement, CalendarEvent>? Shown { get; set; }

    public Action<EventRow>? Joined { get; set; }

    public void Show(IReadOnlyList<EventLine> lines, string head, string more, bool bare)
    {
        _lines = lines;
        _bare = bare;
        _head.Show([head], string.Empty, more, bare);
        _laid = null;
        Again();
    }

    /// <summary>How many of its lines stand, and whether its heading stands over them: said before it is laid.</summary>
    public void As(int lines, bool headed)
    {
        if (lines != _shown || headed != _headed)
        {
            (_shown, _headed) = (lines, headed);
            _laid = null;
            Again();
        }
    }

    protected override void Lay(double width, double height)
    {
        // A row is written only for something new to say or a new size, as the card's own texts.
        if (_laid == (width, height))
        {
            foreach (var (part, box) in _stood)
            {
                Put(part, box);
            }

            return;
        }

        _laid = (width, height);
        _stood.Clear();
        var y = 0.0;
        if (_headed)
        {
            Stand(_head, new GraphBox(0, 0, width, CardForms.Row));
            y = CardForms.Row;
        }

        int rows = 0, days = 0;
        foreach (var line in _lines.Take(_shown))
        {
            var high = line.IsItem ? EventRowLayout.Regular : CardForms.Row;
            var box = new GraphBox(0, y, width, high);
            if (line.Row is { Event: { } meeting } row)
            {
                var (item, view) = RowAt(rows++);
                view.Bare = _bare;
                view.Show(row, Joined);
                Shown?.Invoke(item, meeting);
                Stand(item, box);
            }
            else
            {
                while (_days.Count <= days)
                {
                    _days.Add(new Heading());
                }

                var day = _days[days++];
                day.Show([line.Text, LocaleFormat.WeekdayName(Strings.Current, line.Day.DayOfWeek, NameWidth.Short)], line.Unit, line.End, _bare, current: false);
                Stand(day, box);
            }

            y += high;
        }
    }

    private void Stand(UIElement part, GraphBox box)
    {
        _stood.Add((part, box));
        Put(part, box);
    }

    private (Border Item, EventRowView Row) RowAt(int at)
    {
        while (_rows.Count <= at)
        {
            var view = new EventRowView();
            var item = new Border { Child = view, CornerRadius = Family.Radius, Background = Family.Brush(ColourRole.Clear) };
            _rows.Add((item, view));
            Made?.Invoke(item);
        }

        return _rows[at];
    }

    /// <summary>A heading 30 high: its name strong, the longest way that stands whole, never a date cut, with what tells it apart behind it, its count at the end where both stand whole.</summary>
    private sealed partial class Heading : PlacedPanel
    {
        private readonly TextRuler _ruler = new();
        private readonly TextBlock _name = Family.Text(FamilyType.BodyStrong);
        private readonly TextBlock _unit = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);
        private readonly TextBlock _end = Family.Text(FamilyType.Caption, ColourRole.TextTertiary);
        private IReadOnlyList<string> _names = [];
        private bool _bare;

        public Heading()
        {
            IsHitTestVisible = false;
            Family.Figures(_unit);
            Family.Figures(_end);
        }

        public void Show(IReadOnlyList<string> names, string unit, string end, bool bare, bool current = true)
        {
            _name.Foreground = Family.Brush(current ? ColourRole.TextPrimary : ColourRole.TextSecondary);
            _bare = bare;
            _names = names;
            _unit.Text = unit;
            _end.Text = end;
            Again();
        }

        protected override void Lay(double width, double height)
        {
            var side = CardForms.Side(_bare);
            double body = CardForms.Of(FamilyType.BodyLine), caption = CardForms.Of(FamilyType.CaptionLine);
            var room = width - (2 * side);
            if (_names.FirstOrDefault(n => _ruler.Wide(n, FamilyType.BodyStrong) <= room) is not { } said)
            {
                return;
            }

            _name.Text = said;
            var name = _ruler.Wide(said, FamilyType.BodyStrong);
            var top = CardForms.Middle(height, body);

            // Caption's base line on the name's, as a list's heading has it.
            var low = CardForms.Middle(height, caption) + 1;
            Put(_name, new GraphBox(side, top, name, body));
            var x = name;
            var unit = _unit.Text.Length == 0 ? 0 : FamilySpace.S2 + _ruler.Wide(_unit.Text, FamilyType.Caption);
            if (unit > 0 && x + unit <= room)
            {
                Put(_unit, new GraphBox(side + x + FamilySpace.S2, low, unit - FamilySpace.S2, caption));
                x += unit;
            }

            var end = _end.Text.Length == 0 ? 0 : _ruler.Wide(_end.Text, FamilyType.Caption);
            if (end > 0 && x + FamilySpace.ColumnGap + end <= room)
            {
                Put(_end, new GraphBox(width - side - end, low, end, caption));
            }
        }
    }
}
