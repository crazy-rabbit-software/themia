using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;

namespace Themia.Widget.ScreenTime;

/// <summary>What stands at the title bar's end: words, or the app followed (its name, or its icon alone where the name has no room), then the steps.</summary>
public sealed record ScreenTimeBarEnd(string? Words, ScreenTimeShownApp? App, bool Steps);

/// <summary>
/// [S-21144]..[S-21149] The one rule for what the screen-time card says in a box and where: from the time alone in the smallest
/// to the days, the apps and the month in the largest. Boxes are the spec's, in DIP of the whole card at the text size 100 %;
/// a larger text size asks for a larger card. Pure: no part of it knows how anything is drawn.
/// </summary>
public static class ScreenTimeArrangement
{
    /// <summary>[S-21145] A new card's size.</summary>
    public static readonly SizeDip Natural = new(300, 130);

    /// <summary>[S-21145] The least card with a title bar.</summary>
    public const double PanelWidth = 180, PanelHeight = 130;

    /// <summary>The body's room under the bar from which the card keeps one.</summary>
    public static HeadItem Least => new(Scaled(PanelWidth), Scaled(PanelHeight) - HeadLayout.NaturalBand, Own: true);

    /// <summary>[S-21148] The app column of a wide card, and what stands between it and the chart.</summary>
    private const double Column = 236, ColumnGap = 16;

    /// <summary>An app's line.</summary>
    private const double Row = 30;

    /// <summary>From here a square card has the room of "Usually 23h 59m" on one line.</summary>
    private const double CompactWidth = 120;
    /// <summary>The columns of an app's line: its share, its time.</summary>
    private const double ShareColumn = 30, TimeColumn = 46;

    /// <summary>The least room worth the days.</summary>
    private const double LeastDays = 40;

    /// <summary>From this height a small card has the days under its text, without their names.</summary>
    private const double DaysUnder = 160;

    /// <summary>From this height the days stand under the text on the card's whole width and are named; a lower panel has them beside it.</summary>
    private const double NamedUnder = 200;

    /// <summary>The days beside the text of a low panel: where they start, and the width they keep before they move out to it.</summary>
    private const double LowStart = 148, LowDays = 140;

    /// <summary>The sign of the usual's mark before the words that name it, and what parts them.</summary>
    private const double Sign = FamilySpace.S3, SignGap = FamilySpace.S2 - 2;

    private const double Inset = FamilySpace.Inset;

    private static double Scaled(double length) => Math.Round(length * FamilyType.TextScale);

    private static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>
    /// The face of <paramref name="shown"/> in the body, <paramref name="width"/> by <paramref name="height"/>. <paramref name="bar"/>: the title
    /// bar stands over it (or under it), so the body names neither the widget nor, twice, its period. <paramref name="bare"/>: the card is
    /// transparent and the content reaches its sides.
    /// </summary>
    public static ScreenTimeFace Arrange(ScreenTimeShown shown, double width, double height, bool bar, bool bare, FaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var draw = new FaceDraw(measure);
        var card = new Card(draw, shown, Math.Floor(width), Math.Floor(height), bare);
        var (w, h) = (width / FamilyType.TextScale, (height + (bar ? HeadLayout.NaturalBand : 0)) / FamilyType.TextScale);
        if (!(width > 0) || !(height > 0))
        {
            return ScreenTimeFace.Empty;
        }

        if (w >= PanelWidth && h >= PanelHeight && card.Paneled())
        {
            card.Panel(bar);
        }
        else if (w >= CompactWidth && h >= 100)
        {
            card.Compact(w, h);
        }
        else if (w >= 100 && h is >= 50 and < 100)
        {
            card.Line2();
        }
        else if (w >= 60 && h >= 50)
        {
            card.Small(h);
        }
        else if (w < 50 || h >= 50)
        {
            card.Alone();
        }
        else
        {
            card.Strip(w, h);
        }

        return draw.Done();
    }

    /// <summary>[S-21144] What a figure keeps free at both sides together, 1.5 at each: nearer, it touches the card's rim.</summary>
    private const double Clear = 3;

    /// <summary>
    /// [S-21144] The time in the least cards, where no form has the room of its widest: the first of <paramref name="forms"/> that fits whole now, its
    /// unit before a bare number, then nearer the edges, then in plain letters, then in the family's least (9), and none where a number would be cut
    /// ("109" cut short reads as another time): the kind's glyph stands there. Letters the app enlarged (<paramref name="scale"/> over 1) go back to
    /// their own size before that. A widget's own scale leaves the least card a body of 19 or 16, judged as a card of that size.
    /// </summary>
    internal static (string? Words, TypeStep Step) Smallest(IReadOnlyList<string> forms, double width, TypeStep caption, double scale, Func<string, TypeStep, double> wide)
    {
        var strong = caption with { SemiBold = true };
        var own = scale > 1 ? caption with { FontSize = caption.FontSize / scale, LineHeight = caption.LineHeight / scale } : caption;
        var least = new TypeStep(ScaleFloor.Text, 12, false);

        // Whole DIP, as the drawing rounds them.
        var fits = new (TypeStep Step, double Room)[] { (strong, width - FamilySpace.S1), (strong, width - Clear), (caption, width - Clear), (own, width - Clear), (least, width - Clear) }
            .SelectMany(t => forms.Where(f => Math.Ceiling(wide(f, t.Step)) <= t.Room).Select(f => (Words: f, t.Step)))
            .ToList();
        if (fits.Count == 0)
        {
            return (null, least);
        }

        return fits[0].Words == forms[^1] && forms[^1].Length == 1 && fits.FindIndex(f => f.Words != forms[^1] && f.Step != least) is var unit and >= 0 ? fits[unit] : fits[0];
    }

    /// <summary>[S-21145] The title bar's end in a card <paramref name="width"/> wide beside a title <paramref name="title"/> wide.</summary>
    public static ScreenTimeBarEnd Bar(ScreenTimeShown shown, double width, double title, FaceMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var draw = new FaceDraw(measure);
        var room = width - (2 * Inset) - title - (2 * FamilySpace.S2);
        if (shown.App is { } app)
        {
            // In the place of the day and its steps: the keys still step it.
            return new ScreenTimeBarEnd(FamilyShape.Icon + FamilySpace.S1 + draw.Wide(app.Name, FamilyType.Caption) <= room ? app.Name : null, app, false);
        }

        // By the widest a day is called, so a step back never takes the steps from under the pointer.
        var steps = shown.Steps && (shown.Longest?.Periods ?? []).Append(shown.Period).Max(p => draw.Wide(p, FamilyType.Caption)) + FamilySpace.S1 + (2 * FamilyShape.LineButton) <= room;
        return new ScreenTimeBarEnd(shown.Period, null, steps);
    }

    /// <summary>One card being laid out.</summary>
    private sealed class Card(FaceDraw draw, ScreenTimeShown shown, double w, double h, bool bare)
    {
        /// <summary>The forms of a time under an hour at their widest.</summary>
        private readonly IReadOnlyList<string> _minutes = ScreenTimeShown.Forms(59 * 60);

        private readonly TypeStep _caption = FamilyType.Caption;
        private readonly TypeStep _body = FamilyType.Body;
        private readonly TypeStep _strong = FamilyType.BodyStrong;
        private readonly double _side = bare ? 0 : Inset;

        /// <summary>The words at their longest: they choose the parts and the sizes, so a card stands still while its time counts up.</summary>
        private readonly ScreenTimeSaid _most = shown.Longest ?? new ScreenTimeSaid([], [], shown.Figures, shown.Compare, shown.Phrase, shown.CompareLines, shown.Facts);

        private ColourRole FigureRole => shown.Reason is null ? ColourRole.TextPrimary : ColourRole.TextTertiary;

        private double End => w - _side;

        /// <summary>The form of the time a room has, 0 the whole: the first whose widest wording fits, the last where none does.</summary>
        private int FormAt(TypeStep step, double room)
        {
            var at = 0;
            while (at < _most.Figures.Count - 1 && FormWide(at, step) > room)
            {
                at++;
            }

            return at;
        }

        /// <summary>The widest a form gets: the longest time's, or under an hour its minutes'.</summary>
        private double FormWide(int form, TypeStep step)
            => Math.Max(draw.Wide(Form(form), step), Math.Max(draw.Wide(_most.Figures[form], step), shown.Longest is null ? 0 : draw.Wide(_minutes[Math.Max(0, form - 1)], step)));

        /// <summary>The time shown in that form; under an hour it has no hours alone, its minutes are the whole.</summary>
        private string Form(int form) => shown.Figures[form == _most.Figures.Count - 1 ? shown.Figures.Count - 1 : form == 0 || shown.Figures.Count < _most.Figures.Count ? 0 : form];

        /// <summary>The time in the longest form the room has.</summary>
        private string Figure(TypeStep step, double room) => Form(FormAt(step, room));

        /// <summary>The first of <paramref name="steps"/> that holds the whole time in <paramref name="room"/>, the last where none does.</summary>
        private TypeStep Largest(TypeStep[] steps, double room) => steps.FirstOrDefault(s => FormWide(0, s) <= room, steps[^1]);

        /// <summary>The room the time takes in that form at its longest.</summary>
        private double FigureRoom(TypeStep step, double room) => FormWide(FormAt(step, room), step);

        /// <summary>The first of <paramref name="words"/> whose longest form has the room, and what that takes; none where none has.</summary>
        private (string? Words, double Wide) Say(IEnumerable<(string? Words, string? Most)> words, TypeStep step, double room)
        {
            foreach (var (say, most) in words)
            {
                if (say is not null && Math.Max(draw.Wide(say, step), draw.Wide(most ?? say, step)) is var wide && wide <= room)
                {
                    return (say, wide);
                }
            }

            return (null, 0);
        }

        /// <summary>What the period is called in <paramref name="room"/>, by the widest it can be, and what that takes; for a card that records nothing, why.</summary>
        private (string? Words, double Wide) Named(TypeStep step, double room, bool whole = true)
        {
            if (!shown.Idle && shown.Reason is { } reason && draw.Fit([reason, .. shown.ShortReasons], step, room) is { } why)
            {
                return (why, draw.Wide(why, step));
            }

            foreach (var (words, most) in new[] { (shown.Period, _most.Periods), (shown.ShortPeriod, _most.ShortPeriods) }.Skip(whole ? 0 : 1))
            {
                if (most.Append(words).Max(p => draw.Wide(p, step)) is var wide && wide <= room)
                {
                    return (words, wide);
                }
            }

            return (null, 0);
        }

        /// <summary>The facts, each with the room it takes at its longest.</summary>
        private List<(FaceSay Says, string Words, double Wide)> Facts()
            => [.. shown.Facts.Zip(_most.Facts, (f, most) => (f.Says, f.Words, Math.Max(draw.Wide(f.Words, _caption), draw.Wide(most.Words, _caption))))];

        /// <summary>The bars of the days in a box, where there are any and the box is worth it.</summary>
        private bool Days(double x, double y, double width, double height, bool names = true, bool level = true, bool times = false, double namesBy = double.PositiveInfinity)
        {
            if (shown.Days is not { } days || width < LeastDays || height < 24)
            {
                return false;
            }

            var tall = Math.Min(Math.Floor(height), ScreenTimeBars.Tallest(width));
            ScreenTimeBars.Draw(draw, level ? days : days with { Level = null }, new DipRect(Math.Round(x), Math.Round(y), Math.Floor(width), tall), names: names, times: times, namesBy: namesBy);
            return true;
        }

        /// <summary>The time alone, in the card's middle.</summary>
        public void Alone()
        {
            var form = FormAt(CaptionStrong, w - FamilySpace.S1);
            if (form == 0 || form < _most.Figures.Count - 1)
            {
                draw.Centre(FaceSay.Figure, Form(form), CaptionStrong, FigureRole, w / 2, (h - CaptionStrong.LineHeight) / 2, 0, w);
                return;
            }

            var (words, step) = Smallest(shown.Figures, w, _caption, FamilyType.TextScale, draw.Wide);
            if (words is null)
            {
                // Inside the least inset, and no smaller than a glyph is legible.
                var side = Math.Min(Math.Min(w, h), Math.Clamp(Math.Min(w, h) - (2 * (FamilySpace.S1 / 2)), ScaleFloor.Glyph, FamilyShape.Icon));
                draw.Glyph(Glyphs.Hours, (w - side) / 2, (h - side) / 2, side);
                return;
            }

            // The whole card is its box, so no rounding of the drawn width cuts it.
            draw.Whole(FaceSay.Figure, words, step, FigureRole, (h - step.LineHeight) / 2, w);
        }

        /// <summary>One line: the period or the name, the time at the end.</summary>
        public void Strip(double wide, double high)
        {
            // Following an app, its icon says whose time it is.
            var lead = shown.App is not null ? FamilyShape.Icon : _most.ShortPeriods.Append(shown.ShortPeriod).Max(p => draw.Wide(p, _caption));
            var tight = wide < 100 || lead + FamilySpace.S1 + FormWide(0, CaptionStrong) > w - (2 * Inset);
            var side = bare ? 0 : tight ? FamilySpace.S1 : Inset;
            var y = (h - _caption.LineHeight) / 2;
            if (wide >= PanelWidth && FormWide(0, CaptionStrong) <= w / 2)
            {
                // The larger letters only where they leave the period its room, at either height: a higher card says no less.
                var body = Room(_body, _strong);
                var small = Named(_caption, Room(_caption, CaptionStrong)).Words;
                var large = FormWide(0, _strong) <= w / 2 && Named(_caption, body).Words is { } said && (shown.Reason is null || said == small);
                if (large || shown.App is not null || small is not null)
                {
                    var (name, value) = large && high >= 30 ? (_body, _strong) : (_caption, CaptionStrong);
                    var top = (h - name.LineHeight) / 2;
                    var taken = draw.Right(FaceSay.Figure, Figure(value, w / 2), value, FigureRole, w - side, top);
                    var named = draw.Left(FaceSay.Subject, shown.Name, name, ColourRole.TextPrimary, side, top, w - (2 * side) - taken - Inset);

                    // The caption stands on the body's baseline, a DIP under the middle.
                    var at = name == _body ? y + 1 : y;
                    var told = draw.Left(FaceSay.Period, large ? Meant(body).Words : shown.App is null ? small : null, _caption, ColourRole.TextSecondary, side + named + Inset, at);

                    // By the larger letters at either height, as the period is.
                    var spared = Math.Max(0, draw.Wide(shown.Name, _body) - named) + Math.Max(0, draw.Wide(Figure(_strong, w / 2), _strong) - taken);
                    Idle(side + named + Inset + told, at, w - side - taken - Inset - spared);
                    return;
                }
            }

            var left = w - (2 * side) - lead - FamilySpace.S1;
            var form = FormAt(CaptionStrong, left);

            // The whole time before the day, in every language: beside a shorter one the day would leave again in a wider card.
            if (form > 0 || FormWide(form, CaptionStrong) > left)
            {
                Alone();
                return;
            }

            Whose(Named(_caption, left + lead - FormWide(form, CaptionStrong), whole: false).Words, side, y);
            draw.Right(FaceSay.Figure, Form(form), CaptionStrong, FigureRole, w - side, y);

            double Room(TypeStep name, TypeStep value) => w - (2 * side) - draw.Wide(shown.Name, name) - FigureRoom(value, w / 2) - (2 * Inset);
        }

        /// <summary>The period with what it is compared with, else the period alone, in <paramref name="room"/>.</summary>
        private (string? Words, double Wide) Meant(double room)
        {
            var phrase = shown.Reason is null ? Say([(shown.Phrase, _most.Phrase)], _caption, room) : default;
            return phrase.Words is null ? Named(_caption, room) : phrase;
        }

        /// <summary>[S-21152] Why an idle card shows nothing, on the period's line behind it, where both have the room up to <paramref name="end"/>.</summary>
        private void Idle(double period, double y, double end)
        {
            var from = period + Inset;
            if (shown.Idle && shown.Reason is { } reason && draw.Fit([reason, .. shown.ShortReasons], _caption, end - from) is { } why)
            {
                draw.Left(FaceSay.Reason, why, _caption, ColourRole.TextSecondary, from, y);
            }
        }

        /// <summary>
        /// A small square: the period over the time; a tall one the usual under them and the days at the foot. From 100 wide a tall one starts
        /// with whose time it is, the period under it.
        /// </summary>
        public void Small(double high)
        {
            // The least cards let the whole time nearer the edges, as the lower ones do, rather than say its hours alone.
            var spare = w - FormWide(FormAt(CaptionStrong, w - FamilySpace.S1), CaptionStrong);
            var side = bare ? 0 : w >= 100 && FormWide(0, _strong) <= w - (2 * Inset) ? Inset : spare >= 4 ? Math.Min(FamilySpace.S2, Math.Floor(spare / 2)) : FamilySpace.S2;
            var room = w - (2 * side);
            var tall = high >= 100;
            var line = _caption.LineHeight;

            // Under a title bar, which names the card, the line goes to the days.
            var titled = tall && w >= 100 && (shown.Reason is not null || high <= Math.Ceiling(h / FamilyType.TextScale));

            // Titled it has five lines, which the least such card holds nearer its edges.
            var y = titled ? Math.Clamp(Math.Floor((h - (4 * line) - _strong.LineHeight) / 2), 0, bare ? 0 : Inset) : tall ? (bare ? 0 : Inset) : (h - line - _strong.LineHeight) / 2;
            if (titled)
            {
                draw.Left(FaceSay.Subject, shown.Name, _caption, ColourRole.TextSecondary, side, y, room);
            }
            else
            {
                Whose(Named(_caption, w - side - Math.Min(side, FamilySpace.S1), whole: false).Words, side, y);
            }

            var step = FormWide(0, _strong) <= room ? _strong : CaptionStrong;
            var form = FormAt(step, room);
            if (form > 0 && form == _most.Figures.Count - 1)
            {
                // As the lowest card says it: with its unit while the time has the room, nearer the edges.
                var (words, least) = Smallest(shown.Figures, w, _caption, FamilyType.TextScale, draw.Wide);
                draw.Left(FaceSay.Figure, words, least, FigureRole, Math.Max(0, Math.Min(side, Math.Floor((w - draw.Wide(words ?? string.Empty, least)) / 2))), y + line);
            }
            else
            {
                draw.Left(FaceSay.Figure, Form(form), step, FigureRole, side, y + line);
            }

            if (!tall)
            {
                return;
            }

            var under = y + line + _strong.LineHeight;
            if (titled && !shown.Idle && shown.Reason is { } reason)
            {
                draw.Block(FaceSay.Reason, reason, _caption, ColourRole.TextSecondary, side, under, room, 3);
                return;
            }

            if (titled)
            {
                // Nearer the far edge than the rest, as a narrower card has it.
                draw.Left(FaceSay.Period, Named(_caption, w - side - Math.Min(side, FamilySpace.S1)).Words, _caption, ColourRole.TextSecondary, side, under);
                under += line;
                if (shown.Idle && shown.Reason is { } idle)
                {
                    // The least such card has two lines left, which the shortest sentence takes.
                    var lines = Math.Min(3, (int)((h - under) / line));
                    draw.Block(FaceSay.Reason, lines < 3 ? shown.ShortReasons[^1] : idle, _caption, ColourRole.TextSecondary, side, under, room, lines);
                    return;
                }
            }

            // Judged by the wider inset, which starts at 100 wide: a wider card never loses these lines to it.
            if (shown.CompareLines.Count > 0 && _most.CompareLines.Concat(shown.CompareLines).All(words => draw.Wide(words, _caption) <= w - (2 * Inset)))
            {
                for (var i = 0; i < shown.CompareLines.Count; i++)
                {
                    draw.Left(FaceSay.Compare, shown.CompareLines[i], _caption, ColourRole.TextSecondary, side, under + (titled ? 0 : FamilySpace.S1) + (i * line));
                }
            }

            if (high >= DaysUnder)
            {
                var from = under + (2 * line) + (titled ? FamilySpace.S2 : FamilySpace.S3);
                Days(side, from, room, h - (bare ? 0 : Inset) - from, names: false, level: false);
            }
        }

        /// <summary>Two lines: the name over the period, the time at the end, the days before it where there is room.</summary>
        public void Line2()
        {
            var figure = shown.Figures[0];
            var wide = FormWide(0, _strong);
            if (draw.Wide(shown.Name, _body) + Inset + wide > w - (2 * _side) && draw.Wide(ScreenTimeShown.Title, _body) + Inset + wide > w - (2 * _side))
            {
                Small(50);
                return;
            }

            var top = (h - _body.LineHeight - _caption.LineHeight) / 2;
            var room = w - (2 * _side) - wide - Inset;
            var named = draw.Left(FaceSay.Subject, shown.Name, _body, ColourRole.TextPrimary, _side, top, room);

            // The usual only where it leaves the days their room: a narrower card has them already.
            var (phrase, said) = Meant(room);
            if (shown.Days is not null && room - Math.Max(named, said) - Inset < 48)
            {
                var (period, called) = Named(_caption, room - Inset - 48);
                (phrase, said) = period is null ? Named(_caption, room) : (period, called);
            }

            Idle(_side + draw.Left(FaceSay.Period, phrase, _caption, ColourRole.TextSecondary, _side, top + _body.LineHeight), top + _body.LineHeight, _side + room);
            draw.Right(FaceSay.Figure, figure, _strong, FigureRole, End, (h - _strong.LineHeight) / 2);
            var free = Math.Min(120, w - (2 * _side) - Math.Max(named, said) - wide - (2 * Inset));
            if (free >= 48)
            {
                Days(End - wide - Inset - free, (h - 32) / 2, free, 32, names: false, level: false);
            }
        }

        /// <summary>The name, the time and what it means in four lines; the days beside them, or under them in a tall card.</summary>
        public void Compact(double wide, double high)
        {
            // A long language's time or usual that has no room here in one line stays as the square card says it: a wider card never says less.
            var inner = w - (2 * _side);
            if (shown.Reason is { } idle
                ? shown.Idle && draw.Fit([idle, .. shown.ShortReasons], _caption, inner) is null
                : FormWide(0, FamilyType.Title) > inner || (shown.Compare is not null && Say([(shown.Compare, _most.Compare)], _caption, inner).Words is null))
            {
                Small(high);
                return;
            }

            var top = bare ? 0 : Inset;
            var foot = h - top;
            var line = _caption.LineHeight;
            var beside = wide >= PanelWidth && high < PanelHeight;
            var room = w - (2 * _side);
            var least = Scaled(84);
            var y = top + line;
            draw.Left(FaceSay.Figure, Figure(FamilyType.Title, room), FamilyType.Title, FigureRole, _side, y);
            y += FamilyType.Title.LineHeight;
            if (shown.Reason is { } reason)
            {
                draw.Left(FaceSay.Subject, shown.Name, _caption, ColourRole.TextSecondary, _side, top, room);
                if (shown.Idle)
                {
                    draw.Left(FaceSay.Period, Named(_caption, room).Words, _caption, ColourRole.TextSecondary, _side, y);
                    y += line;
                }

                // One line in the least card, which the shortest sentence has.
                var lines = Math.Min(2, (int)((foot - y) / line));
                draw.Block(FaceSay.Reason, lines < 2 && shown.Idle ? draw.Fit([reason, .. shown.ShortReasons], _caption, room) ?? shown.ShortReasons[^1] : reason, _caption, ColourRole.TextSecondary, _side, y, room, Math.Max(1, lines));
                return;
            }

            // The longer name of the day only where it leaves the days beside it their room.
            var (period, called) = beside ? Named(_caption, room - FamilySpace.S2 - LeastDays) : default;
            (period, called) = period is null ? Named(_caption, room) : (period, called);
            draw.Left(FaceSay.Period, period, _caption, ColourRole.TextSecondary, _side, y);
            var words = Math.Max(FigureRoom(FamilyType.Title, room), called);
            words = Math.Max(words, draw.Left(FaceSay.Compare, Say([(shown.Compare, _most.Compare)], _caption, room).Words, _caption, ColourRole.TextSecondary, _side, y + line));
            words = Math.Max(words, beside && _most.Compare is { } most ? draw.Wide(most, _caption) : 0);

            // The days stand beside the name too: an app's long one is cut where they have 80 left.
            words = Math.Max(words, draw.Left(FaceSay.Subject, shown.Name, _caption, ColourRole.TextSecondary, _side, top, beside && shown.App is not null ? Math.Max(Math.Max(words, least), room - Scaled(80) - FamilySpace.S2) : room));
            if (beside)
            {
                var from = _side + Math.Max(Scaled(96), words + FamilySpace.S2);
                var width = Math.Min(Scaled(364), End - from);

                // The names a panel this wide has room for beside its larger text: it is higher, and says no less.
                var panel = Math.Max(FormWide(0, FamilyType.Big28), _most.Compare is { } usual ? draw.Wide(usual, _body) : 0);

                // Where the panel's text leaves its days no room beside it, they stand under it unnamed: this card names none either.
                var text = Math.Max(FormWide(0, FamilyType.Title), _most.Compare is { } usually ? draw.Wide(usually, _body) : 0);
                Days(End - width, top, width, foot - top, names: room - text - FamilySpace.S2 >= LeastDays, namesBy: Math.Max(LeastDays, room - LowFrom(panel, room)));
            }
            else if (high >= DaysUnder)
            {
                var from = Math.Max(y + (2 * line) + FamilySpace.S1, Math.Min(y + (2 * line) + Inset, foot - 24));
                Days(_side, from, room, foot - from, names: h >= Scaled(NamedUnder));
            }
        }

        /// <summary>Whether the panel's lines hold the whole time and the usual: a long language's narrowest stays as the lower card says it.</summary>
        public bool Paneled()
        {
            var room = w - (2 * _side);
            return shown.Reason is not null || (FormWide(0, _strong) <= room && (shown.Compare is null || Say([(shown.Compare, _most.Compare)], _caption, room).Words is not null));
        }

        /// <summary>[S-21146] The panel under its title bar: the time, what it means, the days, then the apps and the month.</summary>
        public void Panel(bool bar)
        {
            // The spec counts from the card's top, over the bar; a hidden bar leaves its room to the panel.
            var foot = h - (bare ? 0 : Inset);
            var room = w - (2 * _side);
            const double top = FamilySpace.S1;
            var big = FamilyType.Big28;
            var meansAt = top + big.LineHeight;
            var underAt = meansAt + _body.LineHeight + FamilySpace.S1;
            var specW = w / FamilyType.TextScale;
            var specH = (h + HeadLayout.NaturalBand) / FamilyType.TextScale;

            if (shown.Reason is { } reason)
            {
                var zero = Largest([big, FamilyType.Title, _strong, CaptionStrong], room);
                draw.Left(FaceSay.Figure, shown.Figures[0], zero, FigureRole, _side, meansAt - zero.LineHeight);
                if (!bar && shown.Idle)
                {
                    draw.Left(FaceSay.Period, Named(_body, room).Words, _body, ColourRole.TextSecondary, _side, meansAt);
                    meansAt += _body.LineHeight;
                }

                draw.Block(FaceSay.Reason, reason, _body, ColourRole.TextSecondary, _side, meansAt, room, 2);
                return;
            }

            // What stands beside the days takes its room only where they keep every whole time over their bars: a narrower card has those.
            var appColumn = Scaled(Column);
            var sideways = specW >= 560 && specH < 260 && Whole(End - Scaled(196) - Inset) && Facts().Take(1).All(f => f.Wide <= Scaled(196) - _side) && FormWide(0, big) <= Scaled(196) - _side;
            var columns = specW >= 560 && specH >= 260 && Whole(room - ColumnGap - appColumn) && FormWide(0, big) <= room - ColumnGap - appColumn
                && appColumn - FamilyShape.Icon - (2 * FamilySpace.S2) - FormWide(0, _body) >= 96;
            var headRoom = sideways ? Scaled(196) - _side : columns ? room - ColumnGap - appColumn : room;

            // Low: the days beside the text, not under it; in the narrowest the time leaves them their room in smaller letters.
            var low = !sideways && !columns && specH < NamedUnder;

            // Without the bar nothing else says which day it is: in one phrase, in a low card, whose words stand beside the days, on a line of its own.
            var compare = (shown.Compare, _most.Compare);
            var period = (shown.Period, HeldTime.Widest(_most.Periods.Append(shown.Period)));
            var means = _body;
            var (meant, said) = Say(bar || (low && shown.Compare is not null) ? [compare] : [shown.Compare is null ? period : (shown.Phrase, _most.Phrase), compare], _body, headRoom);
            if (meant is null && shown.Compare is not null)
            {
                // In the letters a lower card says it in, before it is not said.
                (meant, said) = Say([compare], _caption, headRoom);
                means = meant is null ? _body : _caption;
            }

            if (meant is null && !bar && !low)
            {
                (meant, said) = Say([period], _body, headRoom);
            }

            // [S-21143] The words that say the usual are the legend of its mark, where they have the room of its sign too.
            var signed = shown.Days?.Level is > 0 && meant is not null && shown.Compare is not null && said + Sign + SignGap <= headRoom
                && (!low || said + Sign + SignGap + FamilySpace.S2 <= LowFrom(0, room));
            var indent = signed ? Sign + SignGap : 0;
            said += indent;
            if (signed)
            {
                var thick = shown.Days!.Across ? FamilyShape.Hairline : FamilyShape.Stroke;
                draw.Line(_side, Math.Round(meansAt + (_body.LineHeight / 2)) - (thick / 2), Sign, thick, shown.Days.Across);
            }

            draw.Left(FaceSay.Compare, meant, means, ColourRole.TextSecondary, _side + indent, meansAt);

            // The largest letters that say the whole time and, low, leave the days their room beside it; once larger, no wider card's are smaller.
            var step = FormWide(0, big) <= headRoom && (!low || shown.Days is null || Leaves(big)) ? big : Largest([FamilyType.Title, _strong, CaptionStrong], headRoom);
            draw.Left(FaceSay.Figure, Figure(step, headRoom), step, FigureRole, _side, meansAt - step.LineHeight);
            var figure = FigureRoom(step, headRoom);
            bool Leaves(TypeStep size) => room - Math.Max(FormWide(0, size), said) - FamilySpace.S2 >= LeastDays;

            // Without the bar the period has its own line in a card too narrow for the phrase.
            var named = bar || meant is null || meant != shown.Compare;

            if (sideways)
            {
                Sideways(specW, named, meansAt + _body.LineHeight + FamilySpace.S2, foot, appColumn, headRoom);
                return;
            }

            if (columns)
            {
                Columns(specH, Math.Max(figure, said), said, named, underAt, foot, appColumn, headRoom);
                return;
            }

            if (low)
            {
                Low(Math.Max(figure, said), Math.Max(FormWide(0, big), said), meansAt + _body.LineHeight, foot, room, named, Leaves(step));
                return;
            }

            // The facts at the right end of the figure's lines, or the first on a line of its own: a second line would take a low card's times over its bars.
            var all = Facts().Take(2).ToList();
            all = specH >= 280 || (specW >= 560 && Fit(all, Math.Max(figure, said), said, _side + room)) ? all : [.. all.Take(1)];
            var from = Said(all, named, Math.Max(figure, said), said, underAt, room);

            var most = specH < 280 ? 0 : Math.Max(3, (int)((specH - (specW >= 280 ? 210 : 250)) / Row));
            var row = Scaled(Row);

            // The apps leave the days the height of their times.
            // Counted with every line the text may take, so none goes for one that a wider card has room for.
            var longest = Math.Max(said, bar ? 0 : draw.Wide(_most.Phrase ?? string.Empty, _body));
            var lined = Fit(all, Math.Max(figure, longest), longest, _side + room) ? 0 : all.Count;
            var under = underAt + (((named ? 0 : 1) + lined) * _caption.LineHeight) + FamilySpace.S2;
            var free = Math.Max(0, (int)((h - FamilySpace.S1 - FamilySpace.S2 - under - ScreenTimeBars.TimesHigh) / row));
            var count = Math.Min(shown.Apps.Count, Math.Min(most, free));
            var days = Math.Min((count > 0 ? h - FamilySpace.S1 - (count * row) - FamilySpace.S2 : foot) - from, ScreenTimeBars.Tallest(room));
            var rows = Math.Round(from + days + FamilySpace.S2);
            Days(_side, from, room, days, times: true);
            Apps(shown.Apps.Take(count), _side, rows, room);
        }

        /// <summary>
        /// Under the figure's lines from <paramref name="underAt"/>: the period where nothing named it yet, then the facts that found no room at the
        /// lines' right end. Returns where the days start.
        /// </summary>
        private double Said(List<(FaceSay Says, string Words, double Wide)> facts, bool named, double text, double means, double underAt, double room)
        {
            var y = underAt;
            if (!named)
            {
                Line(FaceSay.Period, Named(_caption, room).Words);
            }

            if (!Beside(facts, text, means, underAt - FamilySpace.S1 - _body.LineHeight, _side + room))
            {
                foreach (var (says, words, wide) in facts)
                {
                    if (wide <= room)
                    {
                        Line(says, words);
                    }
                }
            }

            return y + FamilySpace.S2;

            void Line(FaceSay says, string? words)
            {
                draw.Left(says, words, _caption, ColourRole.TextSecondary, _side, y);
                y += _caption.LineHeight;
            }
        }

        /// <summary>Whether days <paramref name="width"/> wide have their whole times over them; a month's bars have none to lose.</summary>
        private bool Whole(double width) => shown.Days is not { Bars.Count: <= 7 } || Math.Floor(width) >= ScreenTimeBars.WholeTimesFrom(draw);

        /// <summary>The facts right-aligned beside the figure's two lines, the last one on the line of what it means; false where they do not fit.</summary>
        private bool Beside(List<(FaceSay Says, string Words, double Wide)> facts, double text, double means, double meansAt, double right)
        {
            if (!Fit(facts, text, means, right))
            {
                return false;
            }

            for (var i = 0; i < facts.Count; i++)
            {
                draw.Right(facts[i].Says, facts[i].Words, _caption, ColourRole.TextSecondary, right, meansAt + FamilySpace.S1 - (Math.Round(_body.LineHeight) * (facts.Count - 1 - i)));
            }

            return true;
        }

        private bool Fit(List<(FaceSay Says, string Words, double Wide)> facts, double text, double means, double right)
            => !facts.Where((fact, i) => fact.Wide > right - _side - Inset - (i == facts.Count - 1 ? means : text)).Any();

        /// <summary>Where the days start beside a text <paramref name="text"/> wide in a low panel.</summary>
        private static double LowFrom(double text, double room)
            => Math.Max(text + FamilySpace.S2, Math.Min(Scaled(LowStart) - Inset, room - Scaled(LowDays)));

        /// <summary>
        /// The days beside a text <paramref name="text"/> wide, named as beside the largest one (<paramref name="largest"/>), so none is named less in a
        /// wider card; under it, unnamed, where the text leaves them no room (<paramref name="leaves"/> false: a long language's narrowest).
        /// </summary>
        private void Low(double text, double largest, double under, double foot, double room, bool named, bool leaves)
        {
            if (!leaves)
            {
                if (!named)
                {
                    draw.Left(FaceSay.Period, Named(_caption, room).Words, _caption, ColourRole.TextSecondary, _side, under);
                    under += _caption.LineHeight;
                }

                Days(_side, under + FamilySpace.S1, room, foot - under - FamilySpace.S1, names: false);
                return;
            }

            under += FamilySpace.S2;

            // The days start at 148, further where the text is longer, nearer where the card is too narrow for both: they never narrow as it widens.
            var (says, words, wide) = Facts().FirstOrDefault();
            var from = LowFrom(text, room);
            var drawn = Days(_side + from, Inset, room - from, foot - Inset, namesBy: Math.Max(LeastDays, room - LowFrom(largest, room)));
            var beside = drawn ? from - FamilySpace.S2 : room;
            if (!named)
            {
                draw.Left(FaceSay.Period, Named(_caption, beside).Words, _caption, ColourRole.TextSecondary, _side, under);
                under += _caption.LineHeight;
            }

            if (wide > 0 && wide <= beside && under + _caption.LineHeight <= foot)
            {
                draw.Left(says, words, _caption, ColourRole.TextSecondary, _side, under);
            }
        }

        /// <summary>[S-21147] Wide and low: the text, the days, and the apps where the days keep their whole times, side by side.</summary>
        private void Sideways(double specW, bool named, double under, double foot, double appColumn, double headRoom)
        {
            var line = Math.Round(_body.LineHeight);
            var y = under;
            if (!named)
            {
                draw.Left(FaceSay.Period, Named(_caption, headRoom).Words, _caption, ColourRole.TextSecondary, _side, y);
                y += line;
            }

            foreach (var (says, words, wide) in Facts())
            {
                if (y + _caption.LineHeight <= foot && wide <= headRoom)
                {
                    draw.Left(says, words, _caption, ColourRole.TextSecondary, _side, y);
                    y += line;
                }
            }

            var from = _side + headRoom + Inset;
            var apps = specW >= 700 && Whole(End - from - appColumn - ColumnGap);
            Days(from, Inset, End - from - (apps ? appColumn + ColumnGap : 0), foot - Inset, times: true);
            if (apps)
            {
                Column2(End - appColumn, FamilySpace.S1, h, appColumn);
            }
        }

        /// <summary>[S-21148] Large: the days under the figure, the month under them, every app in a column at the right.</summary>
        private void Columns(double specH, double text, double means, bool named, double underAt, double foot, double appColumn, double chart)
        {
            var right = _side + chart;
            var from = Said(Facts(), named, text, means, underAt, chart);
            var month30 = specH >= 380 ? shown.Month : null;

            // The month has a third of the room, the week the rest.
            var title30 = Inset + _caption.LineHeight + FamilySpace.S1;
            var bars = Math.Max(Scaled(86), Math.Round((foot - from - title30) / 3));
            var under = month30 is null ? 0 : title30 + bars;
            var days = Math.Min(foot - under - from, ScreenTimeBars.Tallest(chart));
            if (month30 is { } month)
            {
                // The month: its title, and its bars over the two dates.
                var title = from + days + Inset;
                draw.Left(FaceSay.Label, shown.MonthTitle, _caption, ColourRole.TextSecondary, _side, title);
                draw.Right(FaceSay.Label, shown.MonthAverage, _caption, ColourRole.TextSecondary, right, title);
                ScreenTimeBars.Draw(draw, month, new DipRect(_side, Math.Round(title + _caption.LineHeight + FamilySpace.S1), Math.Floor(chart), bars), FaceSay.Month);
            }

            Days(_side, from, chart, days, times: true);

            // From the same height as in a lower card, which has no line to spare for a heading: a higher one names no app fewer.
            Column2(End - appColumn, FamilySpace.S1, h, appColumn);
        }

        /// <summary>The apps that fit from <paramref name="y"/> down, whole; the last line the rest of them, so the lines add up to the total.</summary>
        private void Column2(double x, double y, double foot, double width)
        {
            var row = Scaled(Row);
            var lines = (int)((foot - FamilySpace.S1 - y) / row);
            var named = ScreenTimeRules.ListNamed(lines, shown.Apps.Count);
            var apps = shown.Apps.Take(named).ToList();
            if (named < shown.Apps.Count && lines > 1)
            {
                apps.Add(new ScreenTimeShownApp(ScreenTimeRules.OtherKey, Str.WidgetsC_ScreenTime_MoreApps.Plural(shown.Apps.Count - named), null, shown.RestTime(named), string.Empty));
            }

            Apps(apps, x, y, width);
        }

        /// <summary>[S-21149] Apps as lines of 30: icon, name, share, time.</summary>
        private void Apps(IEnumerable<ScreenTimeShownApp> apps, double x, double y, double width)
        {
            var list = apps.ToList();
            if (list.Count == 0)
            {
                return;
            }

            var small = width < Scaled(200);
            var step = small ? _caption : _body;
            var time = Math.Max(small ? 0 : TimeColumn, Math.Max(FormWide(0, step), list.Max(a => draw.Wide(a.Time, step))));
            var lead = shown.Pictured ? FamilyShape.Icon + FamilySpace.S2 : 0;
            var share = width < Scaled(220) ? 0 : Math.Max(ShareColumn, draw.Wide(ScreenTimeLook.Percent(1, 1), _caption));

            // The share leaves before a name is cut for it.
            double Names(double shares) => width - lead - time - FamilySpace.S2 - (shares > 0 ? shares + FamilySpace.S2 : 0);
            int Cut(double shares) => list.Count(a => a.Key != ScreenTimeRules.OtherKey && draw.Wide(a.Name, step) > Names(shares));
            share = share > 0 && Cut(share) > Cut(0) ? 0 : share;
            var row = Scaled(Row);
            for (var i = 0; i < list.Count; i++)
            {
                var app = list[i];
                var other = app.Key == ScreenTimeRules.OtherKey;
                var top = y + (i * row);
                if (!other && shown.Pictured)
                {
                    draw.Icon(app.Key, app.Path, x, top + ((row - FamilyShape.Icon) / 2));
                }

                var start = other ? x : x + lead;
                var textAt = top + ((row - step.LineHeight) / 2);
                var role = other ? ColourRole.TextSecondary : ColourRole.TextPrimary;
                var right = x + width;
                draw.Right(FaceSay.App, app.Time, step, role, right, textAt);
                if (share > 0)
                {
                    draw.Right(FaceSay.App, app.Share, _caption, ColourRole.TextSecondary, right - time - FamilySpace.S2, top + ((row - _caption.LineHeight) / 2));
                }

                draw.Left(FaceSay.App, app.Name, step, role, start, textAt, other ? width - time - FamilySpace.S2 : Names(share));
            }
        }

        /// <summary>Whose time a small card shows: the day's, or the app's by its icon.</summary>
        private void Whose(string? period, double x, double y)
        {
            if (shown.App is { } app)
            {
                draw.Icon(app.Key, app.Path, x, y);
            }
            else
            {
                draw.Left(FaceSay.Period, period, _caption, ColourRole.TextSecondary, x, y);
            }
        }
    }
}
