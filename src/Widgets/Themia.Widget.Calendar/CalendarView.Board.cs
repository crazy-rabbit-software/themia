using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Schedule;
using Themia.Widget.Calendar;
using Themia.Widget.Calendar.Boards;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21880] The week, the week strip and the small forms of the agenda and the day: pure boards (<see cref="WeekBoard"/>, <see cref="AgendaBoard"/>) say every part and its box, and this draws them. A part that is an event opens it, lights it in the other
/// calendars and says all of it on hover; a day's room chooses the day.
/// </summary>
internal sealed partial class CalendarView
{
    private readonly TextRuler _ruler = new();

    private bool _bareGround;

    /// <summary>Whether the kind is drawn from a board.</summary>
    private bool Boarded => CalendarForms.Boarded(_config);

    /// <summary>The events and words the boards draw from now.</summary>
    private BoardFacts Facts()
    {
        var showColors = ShowColors;
        var names = _feed.Data?.Labels;

        // [S-22914] The day with only its online meetings, where the user chose so.
        IReadOnlyList<CalendarEvent> events = _config is CalendarDayConfig { JoinOnly: true } ? [.. Events.Where(e => !string.IsNullOrEmpty(e.JoinUrl))] : Events;
        return new BoardFacts(events, _config is CalendarDayConfig { JoinOnly: true } ? [] : Birthdays, new EventScope(
            _clock(),
            TimeZoneInfo.Local,
            Strings.Current,
            e => showColors ? MarkOf(e) : null,
            e => names is not null && names.TryGetValue(e.AccountId, out var name) ? name : string.Empty), _ruler.Wide);
    }

    /// <summary>[S-22926] The week's days on screen: those of its seven that are shown.</summary>
    private IReadOnlyList<DateOnly> WeekDays => WeekBoard.Shown(Range().First, (_config as CalendarWeekConfig)?.ShownDays ?? AlarmDays.Every);

    /// <summary>[S-22902] What the title bar says at its right end.</summary>
    private string BoardPhrase()
    {
        var facts = Facts();
        return _config switch
        {
            CalendarDayConfig => DayTimeline.Phrase(facts, _anchor),
            CalendarWeekConfig => WeekBoard.Phrase(WeekBoard.Of(facts, WeekDays), Range().First),
            CalendarStripConfig => WeekBoard.Booked(facts, Range().First),
            CalendarYearConfig => _anchor.Year == Today.Year ? CalendarStr.Calendar_DaysLeft.Plural(WeekOfYear.DaysLeft(Today)) : string.Empty,
            _ => AgendaBoard.Phrase(facts),
        };
    }

    /// <summary>[S-22902] How wide what the title bar says gets, so that its buttons never come and go with the hours.</summary>
    private double WidestPhrase
    {
        get
        {
            var locale = Strings.Current;
            var most = new TimeSpan(20, 45, 0);
            return Math.Ceiling(_ruler.Wide(_config switch
            {
                CalendarDayConfig => ScheduleWords.Left(locale, 20),
                CalendarWeekDaysConfig => ScheduleWords.Length(locale, most),
                CalendarYearConfig => CalendarStr.Calendar_DaysLeft.Plural(365),
                _ => Strings.Format(locale, Str.Schedule_In, ("duration", ScheduleWords.Length(locale, most))),
            }, FamilyType.Caption));
        }
    }

    /// <summary>[S-22901] The day the agenda starts with: "Today", or the first day something is on.</summary>
    private string AgendaTitle()
    {
        var first = Ready ? ComingLines(Facts()).FirstOrDefault(l => l.IsItem)?.Day ?? Today : Today;
        return Formatting.DayHeading(Strings.Current, first, Today);
    }

    /// <summary>Draw the kind's board into the body; while its first events are read, that.</summary>
    private void DrawBoard(KitScreen screen, double width, double height)
    {
        if (screen.Kind == KitScreenKind.Loading)
        {
            var reading = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, screen.Sentence);
            reading.HorizontalAlignment = HorizontalAlignment.Center;
            reading.VerticalAlignment = VerticalAlignment.Center;
            MarkBoard(width, height);
            _content.Children.Add(reading);
            return;
        }

        var facts = Facts();

        // [S-20055] A transparent card took its sides back: the view stands over the card by them, and what it draws at the card's own edges.
        var taken = Math.Max(0, -Margin.Left);
        var mark = MarkBoard(width - (2 * taken), height, taken);
        var (laid, tall) = (width - (2 * taken) - mark.End, height - mark.Top);
        if (_config is CalendarAgendaConfig)
        {
            var coming = ComingLines(facts);
            if (!coming.Any(l => l.IsItem))
            {
                ShowNothing(CalendarStr.Calendar_NoUpcoming.Text(), new Thickness(taken, mark.Top, taken + mark.End, 0));
                return;
            }

            Lay(AgendaBoard.Of(facts, laid, tall));
            return;
        }

        if (_config is CalendarDayConfig)
        {
            // [S-23344] No room for the day's list: what of it comes next.
            Lay(AgendaBoard.Of(DayTimeline.Only(facts, _anchor), laid, tall));
            return;
        }

        var (side, end) = MeterLayout.Edge(new MeterRoom(laid, tall, 0));
        side = _bareGround ? 0 : side;
        var body = new GraphBox(side, end, Math.Max(1, laid - (2 * side)), Math.Max(1, tall - (2 * end)));
        if (_config is CalendarYearConfig)
        {
            var months = new CardPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(taken, mark.Top, 0, 0), Width = laid, Height = tall };
            DrawYear(months, body);
            _content.Children.Add(months);
            return;
        }

        Lay(_config switch
        {
            CalendarStripConfig => WeekBoard.Strip(facts, Range().First, body),
            CalendarWeekConfig week => WeekBoard.Of(facts, WeekDays, week.Style == WeekStyle.Hours, week.Hours, body),
            _ => throw new InvalidOperationException($"{_config.GetType().Name} has no board"),
        });

        void Lay(IReadOnlyList<BoardPart> parts)
        {
            var panel = new BoardPanel(taken, -mark.Top);
            var blocks = new HashSet<object>(parts.OfType<BoardFill>().Select(f => f.Opens).OfType<object>(), ReferenceEqualityComparer.Instance);
            var days = parts.OfType<BoardDay>().ToList();
            foreach (var part in parts)
            {
                var day = DayAt(part, days);
                var element = ElementOf(part, facts, blocks, day);
                panel.Add(part, element);
                if (part is BoardText { Opens: null } or BoardFill { Opens: null })
                {
                    if (part is BoardFill { Of: { } drawnFor })
                    {
                        _lights.Echo(element, CalendarShare.Ties(drawnFor, facts.Scope.Zone, day));
                    }
                    else if (day is { } on)
                    {
                        EchoDay(element, on);
                    }
                    else if (days.Count == 0 && facts.Next is { } next)
                    {
                        // [S-21895] A board without days is the next event's: how long until, its time, its colour.
                        _lights.Echo(element, CalendarShare.Ties(next, facts.Scope.Zone));
                    }
                }
            }

            _content.Children.Add(panel);
        }
    }

    /// <summary>
    /// [S-20827] The mark of a failed sync where no title bar holds it (<see cref="BoardSheet.MarkIn"/>), in a board <paramref name="side"/> in from the
    /// view's sides; the room it takes from the board.
    /// </summary>
    private (double End, double Top) MarkBoard(double width, double height, double side = 0)
    {
        if (!Marked)
        {
            return default;
        }

        // [S-20827] It has its own room at the board's end or over it, so nothing drawn meets it.
        var (end, top) = CalendarForms.MarkAt(width, height);
        if (end > 0 || top > 0)
        {
            MarkAt(side + (top > 0 ? Math.Round((width - KitStatus.Side) / 2) : width - KitStatus.Side - 1),
                top > 0 ? 1 : height < 48 ? Math.Round((height - KitStatus.Side) / 2) : FamilySpace.S1 + 2, width + (2 * side));
        }
        else
        {
            _status.Show([], busy: false, offersAccounts: false);
        }

        return (end, top);
    }

    /// <summary>The day in whose room <paramref name="part"/> stands; null beside them all (the hours at the left).</summary>
    private static DateOnly? DayAt(BoardPart part, IReadOnlyList<BoardDay> days)
    {
        var middle = part.Box.X + (part.Box.Width / 2);
        return days.FirstOrDefault(d => middle >= d.Box.X && middle < d.Box.X + d.Box.Width)?.Day;
    }

    /// <summary>The agenda's lines as its settings have them.</summary>
    private IReadOnlyList<EventLine> ComingLines(BoardFacts facts)
    {
        var agenda = _config as CalendarAgendaConfig ?? new CalendarAgendaConfig();
        return EventRows.Lines(facts.Events, facts.Birthdays, facts.Today, facts.Today.AddDays(agenda.EffectiveAgendaDays - 1), facts.Scope, new EventListing(EachDay: true), agenda.EffectiveAgendaCount);
    }

    private FrameworkElement ElementOf(BoardPart part, BoardFacts facts, HashSet<object> blocks, DateOnly? on)
    {
        switch (part)
        {
            case BoardText text:
                var block = Written(text);
                if (text.Opens is { } named && !blocks.Contains(named))
                {
                    MakeOpenable(block, named, on);
                }
                else
                {
                    // A click on a word is its block's, its day's or nobody's.
                    block.IsHitTestVisible = false;
                    if (text.Opens is { } own)
                    {
                        _lights.Echo(block, CalendarShare.Ties(own, facts.Scope.Zone, on));
                    }
                }

                return block;

            case BoardFill fill:
                var box = new Border
                {
                    Background = fill.Paint == BoardPaint.Calendar ? EventColours.Of(fill.Colour) : Family.Brush(fill.Role),
                    CornerRadius = new CornerRadius(fill.Radius),
                    IsHitTestVisible = fill.Opens is not null,
                };
                if (fill.Opens is { } opened)
                {
                    MakeOpenable(box, opened, on);
                }

                // The shade is the brush's: the element's opacity is the links' ([S-24534]).
                box.Background = Shaded(box.Background, fill.Opacity);
                return box;

            case BoardJoin join:
                return ScheduleParts.Join(join.Row.Near, () => Join(join.Row));

            case BoardMore more:
                var rest = new Border { Background = Family.Brush(more.Said ? ColourRole.Clear : ColourRole.TextTertiary), CornerRadius = new CornerRadius(more.Said ? 0 : FamilyShape.Hairline) };
                if (more.Said)
                {
                    rest.Child = Family.Text(FamilyType.Caption, ColourRole.TextTertiary, "+" + LocaleFormat.Integer(facts.Locale, more.Events.Count));
                }

                ChoosesDay(rest, more.Day, [.. more.Events.Select(e => new DayItem(e, null))]);
                LinkOther(rest, more.Day);
                return rest;

            case BoardDay day:
                var room = new Border { Background = Family.Brush(ColourRole.Clear) };
                ChoosesDay(room, day.Day, CalendarRules.DayItems(facts.Events, facts.Birthdays, day.Day, facts.Scope.Zone));
                if (_config is CalendarWeekConfig)
                {
                    // [S-22927] A day is most of the card's height: lit, it is a pillar behind the events. It says its day and stays as it is.
                    MarkDay(room, day.Day);
                }
                else
                {
                    LinkDay(room, day.Day);
                }

                return room;

            default:
                throw new ArgumentOutOfRangeException(nameof(part), part.GetType().Name, "not a part of a board");
        }
    }

    private static Brush Shaded(Brush brush, double opacity)
        => opacity >= 1 || brush is not SolidColorBrush solid ? brush : new SolidColorBrush(solid.Color) { Opacity = solid.Opacity * opacity };

    /// <summary>[S-21874] Join opens the meeting's link through the host, never in a preview.</summary>
    private void Join(EventRow row)
    {
        if (!_widgetHost.IsPreview && row.Event?.JoinUrl is { } link)
        {
            _widgetHost.Launcher.OpenMeetingLink(link);
        }
    }

    private static TextBlock Written(BoardText text)
    {
        var block = Family.Text(text.Step);
        Family.Figures(block);
        block.TextAlignment = text.Align switch
        {
            BoardAlign.Centre => TextAlignment.Center,
            BoardAlign.End => TextAlignment.Right,
            _ => TextAlignment.Left,
        };
        block.TextWrapping = text.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        block.MaxLines = text.Lines;
        block.TextTrimming = TextTrimming.CharacterEllipsis;
        block.Foreground = Family.Brush(text.Pieces[^1].Role); // the ellipsis takes the text's colour
        foreach (var piece in text.Pieces)
        {
            block.Inlines.Add(Family.Run(text.Step with { SemiBold = piece.Strong || text.Step.SemiBold }, piece.Role, piece.Text));
        }

        return block;
    }

    /// <summary>A board's parts in their boxes, the board <paramref name="side"/> in from the panel's sides and <paramref name="over"/> over its top.</summary>
    private sealed partial class BoardPanel(double side, double over) : PlacedPanel
    {
        private readonly List<(UIElement Element, GraphBox Box)> _placed = [];

        public void Add(BoardPart part, UIElement element) => _placed.Add((element, part.Box with { X = part.Box.X + side, Y = part.Box.Y - over }));

        protected override void Lay(double width, double height)
        {
            foreach (var (element, box) in _placed)
            {
                Put(element, box);
            }
        }
    }
}
