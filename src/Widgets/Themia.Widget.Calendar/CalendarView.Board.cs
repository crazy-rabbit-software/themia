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
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Schedule;
using Themia.Widget.Calendar;
using Themia.Widget.Calendar.Boards;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21880] The day, the week and the agenda's small forms: pure boards (<see cref="DayBoard"/>, <see cref="WeekBoard"/>,
/// <see cref="AgendaBoard"/>) say every part and its box, and this draws them. A part that is an event opens it, lights it in the other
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
        return new BoardFacts(Events, Birthdays, new EventScope(
            _clock(),
            TimeZoneInfo.Local,
            Strings.Current,
            e => showColors ? MarkOf(e) : null,
            e => names is not null && names.TryGetValue(e.AccountId, out var name) ? name : string.Empty), _ruler.Wide) { Marked = Marked };
    }

    /// <summary>[S-21888] The title bar's figure, there where it stands beside the title and every button; a week's overlap before it where that fits too.</summary>
    private IReadOnlyList<EventPiece> BoardFigure()
    {
        if (_shape.Form != CalendarForm.Headed)
        {
            return [];
        }

        // By the widest a figure gets, so that it does not come and go with the hours.
        var facts = Facts();
        var most = _ruler.Wide(ScheduleWords.ToCome(Strings.Current, new TimeSpan(23, 45, 0)), FamilyType.Caption);
        double Wide(IReadOnlyList<EventPiece> pieces) => Math.Max(most, pieces.Sum(p => _ruler.Wide(p.Text, FamilyType.Caption with { SemiBold = p.Strong })));
        IReadOnlyList<IReadOnlyList<EventPiece>> wordings = _config switch
        {
            CalendarDayConfig => [DayBoard.Figure(facts, _anchor)],
            CalendarWeekConfig => [WeekBoard.Figure(facts, Range().First, overlap: true), WeekBoard.Figure(facts, Range().First, overlap: false)],
            _ => [AgendaBoard.Figure(facts)],
        };
        return wordings.FirstOrDefault(w => CalendarForms.Figured(_card.Width, WidestTitle, Wide(w), _problems.Count > 0)) ?? [];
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

        // [S-20055] A transparent card took its sides back: the view stands over the card by them, so a board that keeps none (a small one,
        // whose line is centred) is laid in the card itself. Without a head it stands over its top and foot by what a board keeps there.
        var taken = Math.Max(0, -Margin.Left);
        var small = width - (2 * taken) < BoardSheet.Of(100) || height < BoardSheet.Of(30) || (_config is CalendarWeekConfig && WeekBoard.Small(width, height));
        var side = small ? taken : 0;
        var over = _bareGround && !small && Head.Visibility != Visibility.Visible ? BoardSheet.Over(height) : default;
        var room = MarkBoard(width - (2 * side), height, side);
        var (laid, tall) = (width - (2 * side) - room.End, height + over.Top + over.Foot - room.Top);
        facts = facts with { Marked = facts.Marked && room == default };
        if (_config is CalendarAgendaConfig && !ComingLines(facts).Any(l => l.IsItem))
        {
            ShowNothing(CalendarStr.Calendar_NoUpcoming.Text(), new Thickness(side, room.Top, side + room.End, 0));
            return;
        }

        var parts = _config switch
        {
            CalendarDayConfig => DayBoard.Of(facts, _anchor, laid, tall, Head.Visibility == Visibility.Visible ? double.PositiveInfinity : CalendarForms.Reach(_config, WidestTitle, _problems.Count > 0, _card.Width)),
            CalendarWeekConfig week => WeekBoard.Of(facts, Range().First, week.Style == WeekStyle.Hours, laid, tall, figured: Head.Phrase is not null),
            _ => AgendaBoard.Of(facts, ComingLines(facts), laid, tall),
        };
        var panel = new BoardPanel(side, over.Top - room.Top);
        var blocks = new HashSet<object>(parts.OfType<BoardFill>().Select(f => f.Opens).OfType<object>(), ReferenceEqualityComparer.Instance);
        foreach (var part in parts)
        {
            panel.Add(part, ElementOf(part, facts, blocks));
        }

        _content.Children.Add(panel);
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

        var (mark, end, top) = BoardSheet.MarkIn(width, height);
        if (mark.Width > 0)
        {
            var corner = end <= 0 && top <= 0;
            MarkAt(side + mark.X, _bareGround && corner ? 0 : mark.Y, width + (2 * side));
        }
        else
        {
            _status.Show([], busy: false, offersAccounts: false);
        }

        return (end, top);
    }

    /// <summary>The agenda's lines as its settings have them.</summary>
    private IReadOnlyList<EventLine> ComingLines(BoardFacts facts)
    {
        var agenda = _config as CalendarAgendaConfig ?? new CalendarAgendaConfig();
        return EventRows.Lines(facts.Events, facts.Birthdays, facts.Today, facts.Today.AddDays(agenda.EffectiveAgendaDays - 1), facts.Scope, new EventListing(), agenda.EffectiveAgendaCount);
    }

    private FrameworkElement ElementOf(BoardPart part, BoardFacts facts, HashSet<object> blocks)
    {
        switch (part)
        {
            case BoardText text:
                var block = Written(text);
                if (text.Opens is { } named && !blocks.Contains(named))
                {
                    MakeOpenable(block, named);
                }
                else
                {
                    // A click on a word is its block's, its day's or nobody's.
                    block.IsHitTestVisible = false;
                    if (text.Opens is { } own)
                    {
                        LinkEvent(block, own);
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
                    MakeOpenable(box, opened);
                }

                // The shade is the fill's own: the element's opacity is the links' (S-3623).
                box.Background = Shaded(box.Background, fill.Opacity);
                return box;

            case BoardTrack track:
                var rail = new DayTrackView();
                rail.Show(track.Track, track.Mark, track.Axis, track.Over);
                return rail;

            case BoardRow row:
                return RowOf(row);

            case BoardJoin join:
                return ScheduleParts.Join(join.Row.Near, () => Join(join.Row));

            case BoardDay day:
                var room = new Border { Background = Family.Brush(ColourRole.Clear) };
                ChoosesDay(room, day.Day, CalendarRules.DayItems(facts.Events, facts.Birthdays, day.Day, facts.Scope.Zone));
                LinkDay(room, day.Day);
                return room;

            default:
                throw new ArgumentOutOfRangeException(nameof(part), part.GetType().Name, "not a part of a board");
        }
    }

    private static Brush Shaded(Brush brush, double opacity)
        => opacity >= 1 || brush is not SolidColorBrush solid ? brush : new SolidColorBrush(solid.Color) { Opacity = solid.Opacity * opacity };

    /// <summary>[S-21872] An event's row: the click on it opens it, its Join the meeting.</summary>
    private Border RowOf(BoardRow row)
    {
        var view = new EventRowView { Folds = row.Folds };
        view.Show(row.Row, row.Joins ? Join : null);
        var element = new Border { Child = view, Background = Family.Brush(ColourRole.Clear), CornerRadius = new CornerRadius(FamilyShape.Radius) };
        if (row.Row.Event is { } item)
        {
            MakeOpenable(element, item);
            if (Openable(item))
            {
                _hovers.Add(Fluent.Hover(element));
            }
        }

        return element;
    }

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
