using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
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

    /// <summary>From this height the days stand under the text on the card's whole width, so no card names its days shorter than a smaller one.</summary>
    private const double DaysUnder = 160;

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

        if (w >= PanelWidth && h >= PanelHeight)
        {
            card.Panel(bar);
        }
        else if (w >= CompactWidth && h >= 100)
        {
            card.Compact(w);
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

        var steps = shown.Steps && draw.Wide(shown.Period, FamilyType.Caption) + FamilySpace.S1 + (2 * FamilyShape.LineButton) <= room;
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
        private readonly ScreenTimeSaid _most = shown.Longest ?? new ScreenTimeSaid(shown.Figures, shown.Compare, shown.Phrase, shown.CompareLines, shown.Facts);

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

            var tall = Math.Min(Math.Floor(height), ScreenTimeBars.Tallest(w));
            ScreenTimeBars.Draw(draw, level ? days : days with { Level = null }, new DipRect(Math.Round(x), Math.Round(y), Math.Floor(width), tall), names: names, times: times, namesBy: namesBy);
            return true;
        }

        /// <summary>The time alone, in the card's middle.</summary>
        public void Alone()
        {
            var words = Figure(CaptionStrong, w - 4);
            draw.Centre(FaceSay.Figure, words, CaptionStrong, FigureRole, w / 2, (h - _caption.LineHeight) / 2, 0, w);
        }

        /// <summary>One line: the period or the name, the time at the end.</summary>
        public void Strip(double wide, double high)
        {
            // Following an app, its icon says whose time it is.
            var lead = shown.App is null ? draw.Wide(shown.ShortPeriod, _caption) : FamilyShape.Icon;
            var tight = wide < 100 || lead + FamilySpace.S1 + FormWide(0, CaptionStrong) > w - (2 * Inset);
            var side = bare ? 0 : tight ? FamilySpace.S1 : Inset;
            var y = (h - _caption.LineHeight) / 2;
            if (wide >= PanelWidth)
            {
                // The larger letters only where they leave the period its room, at either height: a higher card says no less.
                var body = Room(_body, _strong);
                var large = draw.Fit([shown.Period], _caption, body) is not null;
                if (large || shown.App is not null || draw.Fit([shown.Period], _caption, Room(_caption, CaptionStrong)) is not null)
                {
                    var (name, value) = large && high >= 30 ? (_body, _strong) : (_caption, CaptionStrong);
                    var top = (h - name.LineHeight) / 2;
                    var taken = draw.Right(FaceSay.Figure, Figure(value, w / 2), value, FigureRole, w - side, top);
                    var named = draw.Left(FaceSay.Subject, shown.Name, name, ColourRole.TextPrimary, side, top, w - (2 * side) - taken - Inset);

                    // The caption stands on the body's baseline, a DIP under the middle.
                    draw.Left(FaceSay.Period, large ? Say([(shown.Phrase, _most.Phrase), (shown.Period, null)], _caption, body).Words : shown.App is null ? shown.Period : null, _caption, ColourRole.TextSecondary, side + named + Inset, name == _body ? y + 1 : y);
                    return;
                }
            }

            var left = w - (2 * side) - lead - FamilySpace.S1;
            var form = FormAt(CaptionStrong, left);

            // The whole time before the day: a narrower card says it whole already.
            if (FormWide(form, CaptionStrong) > left || (form > 0 && FormWide(0, CaptionStrong) <= w - 4))
            {
                Alone();
                return;
            }

            Whose(shown.ShortPeriod, side, y);
            draw.Right(FaceSay.Figure, Form(form), CaptionStrong, FigureRole, w - side, y);

            double Room(TypeStep name, TypeStep value) => w - (2 * side) - draw.Wide(shown.Name, name) - FigureRoom(value, w / 2) - (2 * Inset);
        }

        /// <summary>A small square: the period over the time; a tall one the usual under them and the days at the foot.</summary>
        public void Small(double high)
        {
            // The least cards let the whole time nearer the edges, as the lower ones do, rather than say its hours alone.
            var spare = w - FormWide(0, CaptionStrong);
            var side = bare ? 0 : w >= 100 ? Inset : spare >= 4 ? Math.Min(FamilySpace.S2, Math.Floor(spare / 2)) : FamilySpace.S2;
            var room = w - (2 * side);
            var tall = high >= 100;
            var line = _caption.LineHeight;
            var y = tall ? (bare ? 0 : Inset) : (h - line - _strong.LineHeight) / 2;
            Whose(draw.Fit([shown.ShortPeriod], _caption, room), side, y);
            var step = FormWide(0, _strong) <= room ? _strong : CaptionStrong;
            draw.Left(FaceSay.Figure, Figure(step, room), step, FigureRole, side, y + line);
            if (!tall)
            {
                return;
            }

            // Judged by the wider inset, which starts at 100 wide: a wider card never loses these lines to it.
            if (shown.CompareLines.Count > 0 && _most.CompareLines.Concat(shown.CompareLines).All(words => draw.Wide(words, _caption) <= w - (2 * Inset)))
            {
                for (var i = 0; i < shown.CompareLines.Count; i++)
                {
                    draw.Left(FaceSay.Compare, shown.CompareLines[i], _caption, ColourRole.TextSecondary, side, y + line + _body.LineHeight + FamilySpace.S1 + (i * line));
                }
            }

            if (high >= DaysUnder)
            {
                var from = y + (3 * line) + _body.LineHeight + FamilySpace.S3;
                var foot = h - (bare ? 0 : Inset);
                var height = Math.Min(foot - from, Scaled(60));
                Days(side, from, room, height, names: false, level: false);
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
            var (phrase, said) = Say([(shown.Phrase, _most.Phrase), (shown.Period, null)], _caption, room);
            draw.Left(FaceSay.Period, phrase, _caption, ColourRole.TextSecondary, _side, top + _body.LineHeight);
            draw.Right(FaceSay.Figure, figure, _strong, FigureRole, End, (h - _strong.LineHeight) / 2);
            var free = Math.Min(120, w - (2 * _side) - Math.Max(named, said) - wide - (2 * Inset));
            if (free >= 48)
            {
                Days(End - wide - Inset - free, (h - 32) / 2, free, 32, names: false, level: false);
            }
        }

        /// <summary>The name, the time and what it means in four lines; the days beside them, or under them in a tall card.</summary>
        public void Compact(double wide)
        {
            var top = bare ? 0 : Inset;
            var foot = h - top;
            var line = _caption.LineHeight;
            var beside = wide >= PanelWidth;
            var room = w - (2 * _side);
            var least = Scaled(84);
            var y = top + line;
            var figureRoom = beside ? room - FamilySpace.S2 - LeastDays : room;
            draw.Left(FaceSay.Figure, Figure(FamilyType.Title, figureRoom), FamilyType.Title, FigureRole, _side, y);
            y += FamilyType.Title.LineHeight;
            if (shown.Reason is { } reason)
            {
                draw.Left(FaceSay.Subject, shown.Name, _caption, ColourRole.TextSecondary, _side, top, room);
                draw.Block(FaceSay.Reason, reason, _caption, ColourRole.TextSecondary, _side, y, room, 2);
                return;
            }

            var words = Math.Max(FigureRoom(FamilyType.Title, figureRoom), draw.Left(FaceSay.Period, draw.Fit([shown.Period, shown.ShortPeriod], _caption, room), _caption, ColourRole.TextSecondary, _side, y));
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
                Days(End - width, top, width, foot - top, namesBy: room - LowFrom(panel, room));
            }
            else if (h >= Scaled(DaysUnder))
            {
                var from = y + (2 * line) + Inset;
                Days(_side, from, room, foot - from);
            }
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
                draw.Left(FaceSay.Figure, shown.Figures[0], big, FigureRole, _side, top);
                draw.Block(FaceSay.Reason, reason, _body, ColourRole.TextSecondary, _side, meansAt, room, 2);
                return;
            }

            // What stands beside the days takes its room only where they keep every whole time over their bars: a narrower card has those.
            var appColumn = Scaled(Column);
            var sideways = specW >= 560 && specH < 260 && Whole(End - Scaled(196) - Inset);
            var columns = specW >= 560 && specH >= 260 && Whole(room - ColumnGap - appColumn);
            var headRoom = sideways ? Scaled(196) - _side : columns ? room - ColumnGap - appColumn : room;

            // Without the bar nothing else says which day it is.
            var compare = (shown.Compare, _most.Compare);
            var (meant, said) = Say(bar ? [compare] : [shown.Compare is null ? (shown.Period, null) : (shown.Phrase, _most.Phrase), compare, (shown.Period, null)], _body, headRoom);
            draw.Left(FaceSay.Compare, meant, _body, ColourRole.TextSecondary, _side, meansAt);

            // Low: the days beside the text, not under it; in the narrowest the time leaves them their room in smaller letters.
            var low = !sideways && !columns && specH < DaysUnder;
            var step = low && shown.Days is not null && !Leaves(big) && Leaves(FamilyType.Title) ? FamilyType.Title : big;
            draw.Left(FaceSay.Figure, Figure(step, headRoom), step, FigureRole, _side, meansAt - step.LineHeight);
            var figure = FigureRoom(step, headRoom);
            bool Leaves(TypeStep size) => room - Math.Max(FigureRoom(size, headRoom), said) - FamilySpace.S2 >= LeastDays;

            if (sideways)
            {
                Sideways(specW, meansAt + _body.LineHeight + FamilySpace.S2, foot, appColumn, headRoom);
                return;
            }

            if (columns)
            {
                Columns(specH, Math.Max(figure, said), underAt, foot, appColumn, headRoom);
                return;
            }

            if (low)
            {
                // In a narrow one only the fact the card 160 high has room for as well.
                Low(Math.Max(figure, said), meansAt + _body.LineHeight + FamilySpace.S2, foot, room, specW >= 280 || Fit(Facts().Take(1).ToList(), 0, said, End));
                return;
            }

            // The facts at the right end of the figure's lines, or the first on a line of its own.
            var all = Facts().Take(specH >= 280 || specW >= 560 ? 2 : 1).ToList();
            var from = underAt - FamilySpace.S1 + FamilySpace.S3;
            if (Beside(all, Math.Max(figure, said), said, meansAt, End))
            {
                // Both ends of the lines are taken.
            }
            else if (specW >= 280 || specH >= 180)
            {
                for (var i = 0; i < all.Count; i++)
                {
                    if (all[i].Wide <= room)
                    {
                        draw.Left(all[i].Says, all[i].Words, _caption, ColourRole.TextSecondary, _side, from - FamilySpace.S3 + FamilySpace.S1);
                        from += _caption.LineHeight;
                    }
                }
            }

            var most = specH < 280 ? 0 : Math.Max(3, (int)((specH - (specW >= 280 ? 210 : 250)) / Row));
            var row = Scaled(Row);

            // The apps leave the days the height of their times.
            var free = Math.Max(0, (int)((h - FamilySpace.S1 - FamilySpace.S2 - from - ScreenTimeBars.TimesHigh) / row));
            var count = Math.Min(shown.Apps.Count, Math.Min(most, free));
            var days = Math.Min((count > 0 ? h - FamilySpace.S1 - (count * row) - FamilySpace.S2 : foot) - from, ScreenTimeBars.Tallest(w));
            var rows = Math.Round(from + days + FamilySpace.S2);
            Days(_side, from, room, days, times: true);
            Apps(shown.Apps.Take(count), _side, rows, room);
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
            => Math.Max(text + FamilySpace.S2, room - (Scaled(148) - Inset) >= Scaled(112) ? Scaled(148) - Inset : 0);

        private void Low(double text, double under, double foot, double room, bool fact)
        {
            // The days start at 148, further where the text is longer, nearer where the card is too narrow for both.
            var (says, words, wide) = Facts().FirstOrDefault();
            var from = LowFrom(text, room);
            var drawn = Days(_side + from, Inset, room - from, foot - Inset);
            if (fact && wide > 0 && wide <= (drawn ? from - FamilySpace.S2 : room))
            {
                draw.Left(says, words, _caption, ColourRole.TextSecondary, _side, under);
            }
        }

        /// <summary>[S-21147] Wide and low: the text, the days, and the apps where the days keep their whole times, side by side.</summary>
        private void Sideways(double specW, double under, double foot, double appColumn, double headRoom)
        {
            var line = Math.Round(_body.LineHeight);
            var y = under;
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
        private void Columns(double specH, double text, double underAt, double foot, double appColumn, double chart)
        {
            var right = _side + chart;
            var meansAt = underAt - FamilySpace.S1 - _body.LineHeight;
            Beside(Facts(), text, text, meansAt, right);
            var from = underAt - FamilySpace.S1 + FamilySpace.S3;
            var month30 = specH >= 380 ? shown.Month : null;
            var bars = Scaled(86);
            var under = month30 is null ? 0 : Inset + _caption.LineHeight + FamilySpace.S1 + bars;
            var days = Math.Min(foot - under - from, ScreenTimeBars.Tallest(w));
            if (month30 is { } month)
            {
                // The month: its title, and its bars 86 high over the two dates.
                var title = from + days + Inset;
                draw.Left(FaceSay.Label, shown.MonthTitle, _caption, ColourRole.TextSecondary, _side, title);
                draw.Right(FaceSay.Label, shown.MonthAverage, _caption, ColourRole.TextSecondary, right, title);
                ScreenTimeBars.Draw(draw, month, new DipRect(_side, Math.Round(title + _caption.LineHeight + FamilySpace.S1), Math.Floor(chart), bars), FaceSay.Month);
            }

            Days(_side, from, chart, days, times: true);
            var x = End - appColumn;
            draw.Left(FaceSay.Label, shown.AppsTitle, _caption, ColourRole.TextSecondary, x, FamilySpace.S2, appColumn);
            Column2(x, FamilySpace.S2 + _caption.LineHeight + FamilySpace.S1, h, appColumn);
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
                apps.Add(new ScreenTimeShownApp(ScreenTimeRules.OtherKey, Str.Screentime_Other.Text(), null, shown.RestTime(named), string.Empty));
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
            int Cut(double shares) => list.Count(a => draw.Wide(a.Name, step) > Names(shares));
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

                var start = x + lead;
                var textAt = top + ((row - step.LineHeight) / 2);
                var role = other ? ColourRole.TextSecondary : ColourRole.TextPrimary;
                var right = x + width;
                draw.Right(FaceSay.App, app.Time, step, role, right, textAt);
                if (share > 0)
                {
                    draw.Right(FaceSay.App, app.Share, _caption, ColourRole.TextSecondary, right - time - FamilySpace.S2, top + ((row - _caption.LineHeight) / 2));
                }

                draw.Left(FaceSay.App, app.Name, step, role, start, textAt, Names(share));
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
