using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Schedule;
using Themia.Widget.Calendar;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21820] What the cards of the month, the year and the week strip share: a part's words in its box, the lists of events and of what lasts whole
/// days, today's round, and the figure in the title bar. Where a part stands is its kind's rule (<see cref="MonthCard"/>, <see cref="YearCard"/>,
/// <see cref="StripCard"/>).
/// </summary>
internal sealed partial class CalendarView
{
    /// <summary>One piece of a line: its words, their colour, and whether they are strong.</summary>
    private readonly record struct Said(string Text, ColourRole Role = ColourRole.TextPrimary, bool Strong = false);

    private static double Unit => CardForms.Grown;

    /// <summary>[S-21870] What a row of events is said with here: the calendars' colours where more than one tells them apart, and their accounts' names.</summary>
    private EventScope CardScope()
    {
        var colours = ShowColors;
        return new EventScope(_clock(), TimeZoneInfo.Local, Strings.Current,
            e => colours ? CalendarRules.ResolveColor(CalendarRules.ColorKey(e.AccountId, e.CalendarId), e.SourceIndex, _config.CalendarColors) : null,
            e => _feed.Data?.Labels.GetValueOrDefault(e.AccountId));
    }

    /// <summary>[S-20827] Whether a failed sync's mark stands in the card itself: there is no head to hold it.</summary>
    private bool Marked => _problems.Count > 0 && _shape.Form != CalendarForm.Headed;

    /// <summary>[S-20827] Stand the mark on the card's face: <paramref name="x"/> and <paramref name="y"/> its top left corner in the card.</summary>
    private void MarkAt(double x, double y, double width)
    {
        // The status hangs from the view's top, the card's inset under the card's edge; the frame hides it on a card without a head.
        KitStatus.Holds(_frame, true);
        _status.StandAt(y - FamilySpace.ContentTop, width - x - KitStatus.Side);
        _status.Show(_problems, busy: false, Screen.OffersAccounts);
    }

    /// <summary>[S-20827] The mark of a failed sync in the corner of a card that keeps its whole width beside it.</summary>
    private GraphBox? _corner;

    /// <summary>Whether everything of the card stands clear of <paramref name="mark"/> with at most a line cut short.</summary>
    private bool StandsBeside(GraphBox mark, double width, double height) => _config switch
    {
        Themia.Core.Model.CalendarYearConfig { DrawsNumbers: var numbers } => CalendarBar.Beside(YearCard.Of(width, height, 0, numbers).Parts, mark) is not null,
        Themia.Core.Model.CalendarStripConfig => CalendarBar.Beside(StripCard.Of(width, height, 0).Parts, mark) is not null,
        _ => CalendarBar.Beside(MonthCard.Of(width, height, 0, 6).Parts, mark) is not null,
    };

    /// <summary>[S-20820] The card of the month, the year or the strip in <paramref name="width"/> by <paramref name="height"/>, its bar beside that.</summary>
    private void DrawCard(double width, double height)
    {
        HideList();
        var whole = _card.Height + FamilySpace.ContentTop;
        var headed = _shape.Form == CalendarForm.Headed;
        var band = headed ? Math.Max(0, whole - height) : 0;

        _corner = null;
        var (at, view) = (0d, width);
        if (_bareGround && !headed)
        {
            (at, width) = CalendarBar.OnNoCard(width);
        }

        // [S-20827] Without a bar the mark of a failed sync has its own room at the card's end or top.
        if (Marked)
        {
            var (end, top) = CalendarForms.MarkAt(width, height);
            _corner = end > 0 && height >= 40 ? new GraphBox(width - KitStatus.Side - 1, FamilySpace.S1, KitStatus.Side, KitStatus.Side) : null;
            if (_corner is { } corner && StandsBeside(corner, width, height))
            {
                MarkAt(at + corner.X, corner.Y, view);
            }
            else if (end > 0 || top > 0)
            {
                _corner = null;
                MarkAt(at + (end > 0 ? width - KitStatus.Side - 1 : (width - KitStatus.Side) / 2), end > 0 && height >= 40 ? FamilySpace.S1 : end > 0 ? (height - KitStatus.Side) / 2 : 1, view);
                (width, height) = (width - end, height - top);
                _content.Margin = new Thickness(0, top, end, 0);
            }
        }

        var panel = new CardPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(at, 0, 0, 0), Width = width, Height = Math.Max(0, headed ? whole - band : height) };
        var all = headed ? whole : height;
        switch (_config)
        {
            case Themia.Core.Model.CalendarYearConfig:
                DrawYear(panel, width, all, band);
                break;

            case Themia.Core.Model.CalendarStripConfig:
                DrawStrip(panel, width, all, band);
                break;

            default:
                DrawMonth(panel, width, all, band);
                break;
        }

        _content.Children.Add(panel);
    }

    // ---- words -----------------------------------------------------------------------------------------

    /// <summary>[S-21837] A name in one line of <paramref name="room"/>: whole where it stands, else cut as an event's row cuts one.</summary>
    private string Named(string name, TypeStep step, double room)
        => _ruler.Wide(name, step) <= room ? name : EventRowLayout.Cut(name, step, room, _ruler.Wide);

    /// <summary>The first of <paramref name="sayings"/> that stands whole in <paramref name="width"/> on <paramref name="step"/>, else the last.</summary>
    private string Fitting(TypeStep step, double width, params string[] sayings)
        => sayings.FirstOrDefault(s => _ruler.Wide(s, step) <= width) ?? sayings[^1];

    /// <summary>The part on the smaller step where <paramref name="whole"/> stands in it only so: a sentence is whole and small before it is short.</summary>
    private CardPart<T> Stepped<T>(CardPart<T> part, string whole)
        where T : struct, Enum
    {
        if (part.Step is not { } step || step == FamilyType.Caption || _ruler.Wide(whole, step with { SemiBold = true }) <= part.Box.Width || _ruler.Wide(whole, StrongCaption) > part.Box.Width)
        {
            return part;
        }

        var low = Math.Floor((part.Box.Height - FamilyType.Caption.LineHeight) / 2);
        return part with { Step = FamilyType.Caption, Box = part.Box with { Y = part.Box.Y + low, Height = FamilyType.Caption.LineHeight } };
    }

    private static TypeStep StrongCaption => FamilyType.Caption with { SemiBold = true };

    /// <summary>A part's line, or its lines: <paramref name="pieces"/> on the part's step.</summary>
    private static void Say<T>(CardPanel panel, CardPart<T> part, params Said[] pieces)
        where T : struct, Enum
        => panel.Stand(Line(part.Step ?? FamilyType.Caption, part.Side, part.Lines, pieces), part.Box);

    private static TextBlock Line(TypeStep step, PartSide side, int lines, params Said[] pieces)
    {
        var block = Family.Text(step);
        Family.Figures(block);
        block.IsHitTestVisible = false;
        block.TextAlignment = side switch { PartSide.Middle => TextAlignment.Center, PartSide.End => TextAlignment.Right, _ => TextAlignment.Left };
        if (lines > 1)
        {
            block.TextWrapping = TextWrapping.WrapWholeWords;
            block.MaxLines = lines;
        }

        foreach (var piece in pieces.Where(p => p.Text.Length > 0))
        {
            block.Inlines.Add(Family.Run(step with { SemiBold = piece.Strong }, piece.Role, piece.Text));
        }

        return block;
    }

    /// <summary>A template's words with the figure in them strong: "<b>3h</b> today", "in <b>3 days</b>".</summary>
    private static Said[] Figured(string whole, string figure, ColourRole rest = ColourRole.TextSecondary)
    {
        var at = figure.Length > 0 ? whole.IndexOf(figure, StringComparison.Ordinal) : -1;
        return at < 0
            ? [new Said(whole, Strong: true)]
            : [new Said(whole[..at], rest), new Said(figure, Strong: true), new Said(whole[(at + figure.Length)..], rest)];
    }

    private static string Number(int n) => LocaleFormat.Digits(Strings.Current, n.ToString(CultureInfo.InvariantCulture));

    private static string WeekText(DateOnly day) => CalendarStr.Calendar_Week.Format(("number", Number(WeekOfYear.Of(day, RegionFormat.Current))));

    // ---- the title bar's figure --------------------------------------------------------------------------

    /// <summary>
    /// [S-21827] [S-21888] What the bar says of its period, its phrase: a board's or a card's, the fullest wording that has room beside the title and every
    /// button. The title is a date, never cut for it: the phrase has no figure that would outlast its letters ([S-22488]).
    /// </summary>
    private void ShowFigure(bool ready)
    {
        Head.PhraseFigure = HeadPhrase.NoFigure;
        Head.Phrase = !ready || _shape.Form != CalendarForm.Headed ? null
            : Boarded ? HeadPhrase.Of(new ItemFact([.. BoardFigure().Select(p => new ItemRun(p.Text, p.Role, p.Strong))]))
            : HeadPhrase.Wordings(Figure(), HeadPhrase.NoFigure).Words.FirstOrDefault(w =>
                CalendarForms.Figured(_card.Width, WidestTitle, _ruler.Wide(w.Text, FamilyType.Caption), _problems.Count > 0));
    }

    /// <summary>[S-21827] What a card's bar says: the week of its day, of a year the days left too, of a strip its booked hours.</summary>
    private ItemFact? Figure()
    {
        var today = Today;
        switch (_config)
        {
            case Themia.Core.Model.CalendarYearConfig:
                return _anchor.Year != today.Year ? null
                    : ItemFact.Of(CalendarStr.Calendar_WeekAndLeft.Format(("week", WeekText(today)), ("left", CalendarStr.Calendar_DaysLeft.Plural(WeekOfYear.DaysLeft(today)))));

            case Themia.Core.Model.CalendarStripConfig:
                var (first, last) = Range();
                var booked = Booked(first, last);
                return booked <= TimeSpan.Zero ? null : ItemFact.Of(CardWords.Booked(Strings.Current, booked));

            default:
                return (SelectedInView ? _selected : InView(today) ? today : null) is { } day ? ItemFact.Of(WeekText(day)) : null;
        }
    }

    /// <summary>[S-21860] The time booked from <paramref name="first"/> to <paramref name="last"/>.</summary>
    private TimeSpan Booked(DateOnly first, DateOnly last)
    {
        var (from, to) = CalendarRules.FetchWindow(first, last, TimeZoneInfo.Local);
        return BusyTime.Booked(Events, from, to);
    }

    // ---- days --------------------------------------------------------------------------------------------

    /// <summary>[S-572] Today's round behind its number, centred on <paramref name="middle"/>, the line of its step high.</summary>
    private void Round(CardPanel panel, string number, TypeStep step, double middle, double top)
    {
        var width = Math.Max(step.LineHeight, _ruler.Wide(number, step with { SemiBold = true }) + FamilySpace.S2);
        var text = Line(step, PartSide.Middle, 1, new Said(number, ColourRole.TextOnAccent, true));
        panel.Stand(new Border { Child = text, Background = Accent(), CornerRadius = Family.Round(width, step.LineHeight), IsHitTestVisible = false },
            Math.Round(middle - (width / 2)), top, width, step.LineHeight);
    }

    /// <summary>[S-3620] A day's whole cell: the click chooses it, the pointer on it lights it here and on the view.</summary>
    private Border DayTarget(DateOnly day, IReadOnlyList<DayItem> items, bool lit = true)
    {
        var cell = new Border { Background = Family.Brush(ColourRole.Clear), CornerRadius = Family.Radius };
        if (lit)
        {
            Action? rest = null;
            if (_selected == day)
            {
                rest = () => ItemFill.Paint(cell, ItemRole.Chip, ItemState.Selected);
                rest();
            }

            LinkDay(cell, day, rest: rest);
        }
        else
        {
            PublishDay(cell, day);
        }

        ChoosesDay(cell, day, items);
        return cell;
    }

    /// <summary>[S-2284] A click on a day chooses it (the selected day, [S-3620]); its hover lists the day.</summary>
    private void ChoosesDay(FrameworkElement element, DateOnly day, IReadOnlyList<DayItem> items)
    {
        if (items.Count > 0)
        {
            ToolTipService.SetToolTip(element, DayTooltip(day, items));
        }

        // [S-2004] The click is the widget's own: it never reaches the card.
        element.Tapped += (_, args) =>
        {
            args.Handled = true;
            ToggleDay(day);
        };
        WidgetItems.Mark(element); // [S-814]
    }

    private const double PastShade = DayTrack.OverShade;

    private Border Bar(Brush fill, double shade, double radius = 1) => new() { Background = fill, Opacity = shade, CornerRadius = new CornerRadius(radius), IsHitTestVisible = false };

    /// <summary>The colour of the calendar at <paramref name="source"/>, by one of its events; the accent where one tells nothing apart.</summary>
    private Brush SourceBrush(int source)
        => ShowColors && Events.FirstOrDefault(e => e.SourceIndex == source) is { } e ? ColorOf(e) : Accent();

    /// <summary>The first entry of whole days on <paramref name="items"/>' day that the user did not decline.</summary>
    private static CalendarEvent? WholeDay(IReadOnlyList<DayItem> items) => items.Select(i => i.Event).FirstOrDefault(e => e is { AllDay: true, Declined: false });

    /// <summary>[S-21824] [S-21835] A small month's days as squares: what lasts whole days in its colour, a birthday to come quiet, today in the accent within a ring.</summary>
    private void Squares(CardPanel panel, int year, int month, double x, double y, double design, double gap, IReadOnlyDictionary<DateOnly, IReadOnlyList<DayItem>> byDay)
    {
        var today = Today;
        var scale = XamlRoot?.RasterizationScale ?? 1;
        var square = DaySquare.On(design, gap, scale);
        var side = square.Side;
        (x, y) = (DaySquare.At(x, scale), DaySquare.At(y, scale));
        var line = CalendarSizing.WholeLine(FamilyShape.Hairline, scale);
        var ring = square.Gap;
        var cells = CalendarFit.MiniMonth(year, month, _config.EffectiveWeekStart);
        for (var i = 0; i < cells.Count; i++)
        {
            if (cells[i] is not { } day)
            {
                continue;
            }

            var items = byDay.TryGetValue(day, out var held) ? held : [];
            var (left, top) = (x + (i % 7 * square.Pitch), y + (i / 7 * square.Pitch));
            var mark = day == today ? Accent()
                : WholeDay(items) is { } entry ? MarkOf(new DayItem(entry, null), ShowColors)
                : day > today && items.Any(b => b.IsBirthday) ? Family.Brush(ColourRole.TextSecondary) : null;
            var face = new Border
            {
                CornerRadius = new CornerRadius(FamilyShape.Stroke),
                Background = mark ?? Family.Brush(ColourRole.Track),
                Opacity = mark is not null && day < today ? PastShade : 1,
                IsHitTestVisible = false,
            };
            panel.Stand(face, left, top, side, side);
            if (day == today || day == _selected)
            {
                panel.Stand(new Border
                {
                    BorderBrush = Family.Brush(ColourRole.TextPrimary),
                    BorderThickness = new Thickness(line),
                    CornerRadius = Family.Radius,
                    IsHitTestVisible = false,
                }, left - ring, top - ring, side + (2 * ring), side + (2 * ring));
            }

            panel.Stand(DayTarget(day, items, lit: false), left, top, square.Pitch, square.Pitch);
        }
    }

    // ---- lists -------------------------------------------------------------------------------------------

    /// <summary>[S-21828] A list in <paramref name="box"/>: its lines from the box's top at their one height, the last cut by the foot, the rest scrolled to.</summary>
    private void List(CardPanel panel, GraphBox box, IReadOnlyList<(FrameworkElement Line, double Height)> lines)
    {
        var list = new CardLinesView(lines, box.Width, box.Height);
        _hovers.Add(list);
        panel.Stand(list, box);
    }

    private double HeadingHeight => 30 * Unit;

    /// <summary>A heading over rows: its words strong (<paramref name="brief"/> where they do not stand whole), a day's date after them, what it counts at the end.</summary>
    private (FrameworkElement Line, double Height) Heading(double width, string text, string unit = "", string end = "", string brief = "")
    {
        var head = new CardPanel();
        var inner = width - (2 * FamilySpace.Inset);
        text = brief.Length > 0 ? Fitting(FamilyType.BodyStrong, inner, text, brief) : text;
        var top = Math.Round((HeadingHeight - FamilyType.Body.LineHeight) / 2);
        var ends = end.Length > 0 ? _ruler.Wide(end, FamilyType.Caption) + 1 : 0;
        var named = _ruler.Wide(unit.Length > 0 ? $"{text} {unit}" : text, FamilyType.BodyStrong);
        if (ends > 0 && named + FamilySpace.S2 + ends > inner)
        {
            // The date gives way before the count does.
            (named, unit) = (_ruler.Wide(text, FamilyType.BodyStrong), string.Empty);
        }

        var counted = ends > 0 && named + FamilySpace.S2 + ends <= inner;
        head.Stand(Line(FamilyType.Body, PartSide.Start, 1, new Said(text, Strong: true), new Said(unit.Length > 0 ? " " + unit : string.Empty, ColourRole.TextSecondary)),
            FamilySpace.Inset, top, counted ? inner - ends - FamilySpace.S2 : inner, FamilyType.Body.LineHeight);
        if (counted)
        {
            head.Stand(Line(FamilyType.Caption, PartSide.End, 1, new Said(end, ColourRole.TextSecondary)),
                width - FamilySpace.Inset - ends, top + 2, ends, FamilyType.Caption.LineHeight);
        }

        return (head, HeadingHeight);
    }

    /// <summary>[S-21828] The events of <paramref name="from"/> and the days after it, each <paramref name="row"/> high, in a list <paramref name="width"/> wide and <paramref name="high"/> high; what lasts whole days after it up to <paramref name="wholeTo"/> stands in a list of its own. Where the card itself has <paramref name="told"/> how today stands, an empty list of today says nothing.</summary>
    private List<(FrameworkElement Line, double Height)> EventLines(double width, double row, double high, DateOnly from, DateOnly until, bool gaps, bool heading, DateOnly? wholeTo = null, bool days = true, bool told = false)
    {
        var scope = CardScope();
        var said = EventRows.Lines(Events, Birthdays, from, until, scope, new EventListing(TodayHeading: heading, Gaps: gaps), most: 40)
            .Where(l => l.Kind != EventLineKind.AllDay || l.Day == from || wholeTo is not { } last || l.Day > last)
            .ToList();
        var lines = new List<(FrameworkElement, double)>();
        for (var i = 0; i < said.Count; i++)
        {
            var line = said[i];
            switch (line)
            {
                case { Kind: EventLineKind.Heading }:
                    // What lasts whole days may stand in a list of its own: its day alone says nothing.
                    if (days && i + 1 < said.Count && said[i + 1].Kind != EventLineKind.Heading)
                    {
                        lines.Add(Heading(width, line.Text, line.Unit, line.End, LocaleFormat.Date(Strings.Current, line.Day, DateStyle.MonthDayShort)));
                    }

                    break;

                case { Kind: EventLineKind.Free }:
                    var free = new CardPanel();
                    var start = EventRowView.TextStart(width, row);
                    free.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(line.Text, ColourRole.TextTertiary)), start, 2, Math.Max(0, width - start - FamilySpace.Inset), FamilyType.Caption.LineHeight);
                    lines.Add((free, EventRowLayout.QuietLine));
                    break;

                case { Row: { } shown }:
                    var folds = FoldsNext(shown, width, high);
                    lines.Add((EventElement(shown, folds), folds ? EventRowLayout.Regular : row));
                    break;
            }
        }

        if (lines.Count == 0 && !(told && from == Today))
        {
            lines.Add(Nothing(from == Today));
        }

        return lines;
    }

    /// <summary>A list with nothing in it: "Free today" as every smaller card says it, of another day that nothing is planned.</summary>
    private static (FrameworkElement, double) Nothing(bool today)
    {
        var none = new CardPanel();
        none.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(today ? CalendarStr.Calendar_FreeToday.Text() : CalendarStr.Calendar_NothingPlanned.Text(), ColourRole.TextSecondary)), FamilySpace.Inset, 7, 400, FamilyType.Caption.LineHeight);
        return (none, 30 * Unit);
    }

    /// <summary>[S-21828] Whether the next event's name takes a second line, in a row of 60: in a list of 180 to 259 wide with the room for it, where one line would cut it.</summary>
    private bool FoldsNext(EventRow shown, double width, double high)
        => shown.Next && width >= EventRowLayout.TimesFrom && width < EventRowLayout.JoinFrom && high >= EventRowLayout.Regular
            && _ruler.Wide(shown.Name, FamilyType.BodyStrong) + 1 > width - EventRowView.TextStart(width, EventRowLayout.Dense) - FamilySpace.Inset;

    private Border EventElement(EventRow shown, bool folds)
    {
        var view = new EventRowView { Folds = folds };
        view.Show(shown, r =>
        {
            if (!_widgetHost.IsPreview && r.Event?.JoinUrl is { } link)
            {
                _widgetHost.Launcher.OpenMeetingLink(link);
            }
        });
        var item = new Border { Child = view };
        ItemMark.Mark(item);
        ItemFill.Paint(item, ItemRole.Row);
        if (shown.Event is { } e)
        {
            MakeOpenable(item, e);
        }
        else
        {
            LinkOther(item);
        }

        return item;
    }

    private static double ComingRow => 40 * Unit;

    /// <summary>[S-21829] What lasts whole days as a row: its first and last day before its colour, its name, and how far off it is and how long.</summary>
    private (FrameworkElement Line, double Height) ComingElement(ComingItem item, double width, double dates)
    {
        var (locale, today) = (Strings.Current, Today);
        var over = item.Last < today;
        var row = new CardPanel();
        var (first, last) = (LocaleFormat.Date(locale, item.First, DateStyle.MonthDayShort), LocaleFormat.Date(locale, item.Last, DateStyle.MonthDayShort));
        var bar = FamilySpace.Inset + dates + FamilySpace.S1;
        var x = bar + 10;
        var room = Math.Max(0, width - x - FamilySpace.Inset);
        row.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(first, over ? ColourRole.TextTertiary : ColourRole.TextPrimary)), FamilySpace.Inset, 3 * Unit, dates, FamilyType.Caption.LineHeight);
        if (item.Days > 1)
        {
            row.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(last, over ? ColourRole.TextTertiary : ColourRole.TextSecondary)), FamilySpace.Inset, 21 * Unit, dates, FamilyType.Caption.LineHeight);
        }

        row.Stand(Bar(MarkOf(item.Item, ShowColors), over ? PastShade : 1), bar, 5 * Unit, FamilyShape.Stroke, 30 * Unit);
        var name = NameOf(item);
        var when = over ? ComingRules.Ago(locale, item, today) : WhenOf(item);
        if (item.Item.Birthday is { } born && _ruler.Wide(name, FamilyType.Body) > room)
        {
            (name, when) = (born.Name, Fitting(FamilyType.Caption, room, CalendarStr.Calendar_BirthdayWhen.Format(("when", when)), when));
        }

        // How long it lasts stands whole after how far off it is, or not at all.
        var facts = item.Days > 1 ? Fitting(FamilyType.Caption, room, when + ScheduleWords.Dot + Str.Schedule_Days.Plural(item.Days), when) : when;
        row.Stand(Line(FamilyType.Body, PartSide.Start, 1, new Said(Named(name, FamilyType.Body, room), over ? ColourRole.TextTertiary : ColourRole.TextPrimary)), x, 2 * Unit, room, FamilyType.Body.LineHeight);
        row.Stand(Line(FamilyType.Caption, PartSide.Start, 1, new Said(facts, over ? ColourRole.TextTertiary : ColourRole.TextSecondary)), x, 21 * Unit, room, FamilyType.Caption.LineHeight);
        var element = new Border { Child = row };
        ItemMark.Mark(element);
        ItemFill.Paint(element, ItemRole.Row);
        if (item.Item.Event is { } e)
        {
            MakeOpenable(element, e);
        }
        else
        {
            LinkOther(element);
        }

        return (element, ComingRow);
    }

    /// <summary>[S-21829] Rows of what lasts whole days, each group of them under its heading (none: null): one column of days for all, so their colours stand in one line.</summary>
    private List<(FrameworkElement Line, double Height)> ComingLines(double width, params (string? Heading, IReadOnlyList<ComingItem> Items)[] groups)
    {
        var locale = Strings.Current;
        var dates = groups.SelectMany(g => g.Items).SelectMany(i => new[] { i.First, i.Last })
            .Select(d => _ruler.Wide(LocaleFormat.Date(locale, d, DateStyle.MonthDayShort), FamilyType.Caption))
            .Append(Math.Round(40 * Unit)).Max();
        List<(FrameworkElement, double)> lines = [];
        foreach (var (heading, items) in groups.Where(g => g.Items.Count > 0))
        {
            if (heading is not null)
            {
                lines.Add(Heading(width, heading));
            }

            lines.AddRange(items.Select(i => ComingElement(i, width, dates)));
        }

        return lines;
    }

    private static string NameOf(ComingItem item)
        => item.Item.Birthday is { } born ? ScheduleWords.Birthday(Strings.Current, born, item.First) : Title(item.Item.Event!);

    /// <summary>[S-21831] How far off <paramref name="item"/> is: "in 3 days", "tomorrow", "Today" for a day's own, "now" for a trip under way.</summary>
    private string WhenOf(ComingItem item)
        => item.Days == 1 && item.First == Today ? Str.Common_Today.Text() : ScheduleWords.Day(Strings.Current, item.First, Today);
}
