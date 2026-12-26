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
/// [S-21820] What the cards of the month and the year share: a part's words in its box, a day's room, the months as squares, and the figure in the title bar. Where a part stands is its kind's rule (<see cref="MonthCard"/>, <see cref="MonthGrid"/>, <see cref="YearCard"/>).
/// </summary>
internal sealed partial class CalendarView
{
    /// <summary>One piece of a line: its words, their colour, and whether they are strong.</summary>
    private readonly record struct Said(string Text, ColourRole Role = ColourRole.TextPrimary, bool Strong = false);

    private static double Unit => CardForms.Grown;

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
    private static bool StandsBeside(GraphBox mark, double width, double height)
        => CalendarBar.Beside(MonthCard.Of(width, height, 0).Parts, mark) is not null;

    /// <summary>[S-20820] The card of the month in <paramref name="width"/> by <paramref name="height"/>, its bar beside that.</summary>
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
        DrawMonth(panel, width, all, band);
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
            : Boarded ? BoardPhrase() is { Length: > 0 } said ? HeadPhrase.Of(ItemFact.Of(said)) : null
            : HeadPhrase.Wordings(Figure(), HeadPhrase.NoFigure).Words.FirstOrDefault(w =>
                CalendarForms.Figured(_card.Width, WidestTitle, _ruler.Wide(w.Text, FamilyType.Caption), _problems.Count > 0));
    }

    /// <summary>[S-21827] What the month's bar says: the week of its day.</summary>
    private ItemFact? Figure()
        => (SelectedInView ? _selected : InView(Today) ? Today : null) is { } day ? ItemFact.Of(WeekText(day)) : null;

    // ---- days --------------------------------------------------------------------------------------------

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
            MarkDay(cell, day);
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
            panel.Stand(EchoDay(face, day), left, top, side, side);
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

    private static string NameOf(ComingItem item)
        => item.Item.Birthday is { } born ? ScheduleWords.Birthday(Strings.Current, born, item.First) : Title(item.Item.Event!);

    /// <summary>[S-21831] How far off <paramref name="item"/> is: "in 3 days", "tomorrow", "Today" for a day's own, "now" for a trip under way.</summary>
    private string WhenOf(ComingItem item)
        => item.Days == 1 && item.First == Today ? Str.Common_Today.Text() : ScheduleWords.Day(Strings.Current, item.First, Today);
}
