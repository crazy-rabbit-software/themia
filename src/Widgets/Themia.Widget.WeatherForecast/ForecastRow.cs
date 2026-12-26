using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.WeatherForecast;

/// <summary>What a cell of a day holds.</summary>
public enum ForecastCellKind
{
    Text,

    /// <summary>The sky's glyph, its box the size.</summary>
    Sky,

    /// <summary>The day's low to its high on the scale of every held day.</summary>
    Range,

    /// <summary>[S-21218] The old forecast's warning glyph, its box the size.</summary>
    Mark,
}

/// <summary>[S-21212] A part of a day in its day's own DIPs; <paramref name="End"/>: its text ends at the box's right; <paramref name="Middle"/>: it stands in its middle.</summary>
public sealed record ForecastCell(ForecastCellKind Kind, GraphBox Box, bool End = false, bool Middle = false)
{
    public AnswerText? Text { get; init; }

    public TypeStep Step { get; init; }

    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    /// <summary>A range's ends, 0..1.</summary>
    public (double From, double To) Range { get; init; }
}

/// <summary>[S-21211] What a small row says: the steps of its name and its high, their widths, and whether the sky and the low stand.</summary>
public readonly record struct ForecastSmall(TypeStep Name, TypeStep High, double NameWidth, double HighWidth, bool Sky, bool Low);

/// <summary>
/// [S-21212] How wide each part is on every row, whatever is scrolled to. The table's columns ([S-24474]) are as wide as the widest they ever say in this language,
/// never as the days held now say it; the small rows' parts are the widest over the held days.
/// </summary>
public sealed record ForecastWidths(double Name, double SmallName, double SmallHigh, double SmallLow, double LeastName, double LeastHigh, double Chance, double Amount, double Low, double High, double Coldest, double Warmest)
{
    /// <summary>The columns' least: "Today", "75%", "2.6 mm", "-6°", "13°".</summary>
    public const double NameLeast = 40, ChanceLeast = 36, AmountLeast = 48, LowLeast = 24, HighLeast = 26;

    public static ForecastWidths Of(ForecastWeek week, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(measure);
        double Widest(Func<ForecastDay, AnswerText> text, TypeStep step, double least = 0)
            => Math.Max(CardForms.Of(least), week.Days.Select(d => Math.Ceiling(measure(text(d), step))).DefaultIfEmpty(0).Max());
        double Column(IEnumerable<string> said, TypeStep step, double least) => Math.Max(CardForms.Of(least), said.Max(s => Math.Ceiling(measure(s, step))));
        IEnumerable<string> names = Enumerable.Range(0, 8).Select(i => WeatherReport.DayLabel(week.Locale, week.Today.AddDays(i), week.Today));
        string[] degrees = [WeatherReport.Degrees(-88), WeatherReport.Degrees(108)];
        var (coldest, warmest) = ForecastCurve.Scale(week.Days.SelectMany(d => new[] { d.Low, d.High }));
        return new ForecastWidths(
            Column(names, AnswerType.Strong, NameLeast),
            Widest(d => ForecastRow.Name(week, d), AnswerType.CaptionStrong),
            Widest(d => WeatherReport.Degrees(d.High), AnswerType.CaptionStrong),
            Widest(d => WeatherReport.Degrees(d.Low), AnswerType.Caption),
            Widest(d => ForecastRow.Name(week, d), AnswerType.Least),
            Widest(d => WeatherReport.Degrees(d.High), AnswerType.Least),
            Column([WeatherReport.Chance(week.Locale, 100)], FamilyType.Body, ChanceLeast),
            Column([WeatherReport.Precipitation(week.Locale, 8.8), WeatherReport.Precipitation(week.Locale, 288)], FamilyType.Body, AmountLeast),
            Column(degrees, FamilyType.Body, LowLeast),
            Column(degrees, AnswerType.Strong, HighLeast),
            coldest,
            warmest);
    }

    /// <summary>The low and the high after it, as a row without a bar has them.</summary>
    public double Both => Low + FamilySpace.S1 + High;

    /// <summary>The same in a narrow row.</summary>
    public double SmallBoth => SmallLow + FamilySpace.S1 + SmallHigh;

    /// <summary>[S-21212] What a row <paramref name="width"/> wide holds: the low, the chance, the bar between low and high, the sky in words, the rain's amount.</summary>
    public (bool Low, bool Chance, bool Bar, bool Said, bool Amount) Holds(double width, bool bare)
    {
        const double gap = FamilySpace.S3;
        var room = width - (2 * CardForms.Side(bare)) - Name - FamilyShape.Icon - (2 * gap);
        var parts = Chance + Low + High + (3 * gap);
        var words = CardForms.Of(ForecastRow.WordsLeast) + gap;
        bool Stands(double from, double more) => width + LayoutMath.Tolerance >= CardForms.Of(from) && room >= parts + more + ForecastRow.BarLeast;
        var bar = Stands(ForecastRow.BarFrom, 0);
        var said = bar && Stands(ForecastRow.WordsFrom, words);

        // The low ends beside the high, so its column may reach into the room after the sky.
        return (room + gap - FamilySpace.S1 >= Both, room >= Chance + gap + Both, bar, said, said && Stands(ForecastRow.AmountFrom, words + Amount + gap));
    }

    /// <summary>[S-21213] Whether a column <paramref name="width"/> wide says all that one <paramref name="whole"/> wide says.</summary>
    public bool SaysAsMuch(double width, double whole, bool bare) => Holds(width, bare) == Holds(whole, bare);

    /// <summary>
    /// [S-21211] What a row <paramref name="width"/> wide holds where it is too narrow for the table: its name and its high, before them the sky, then the
    /// low; on Caption, else on the legible floor where that keeps the sky. Null: not even the name and the high stand.
    /// </summary>
    public ForecastSmall? Narrow(double width, bool bare)
    {
        // An odd width has a DIP more at its sides' last step: it is not counted, or a wider row would say less.
        var room = Math.Min(width - (2 * ForecastRow.Side(ForecastForm.Narrow, width, bare)), bare ? width : Math.Max(ForecastRow.NarrowRoom, width - (2 * FamilySpace.Inset))) + LayoutMath.Tolerance;
        const double sky = FamilyShape.Icon + (2 * FamilySpace.S1);
        var caption = new ForecastSmall(AnswerType.Caption, AnswerType.CaptionStrong, SmallName, SmallHigh, Sky: true, Low: true);
        var least = new ForecastSmall(AnswerType.Least with { SemiBold = false }, AnswerType.Least, LeastName, LeastHigh, Sky: true, Low: false);
        return SmallName + sky + SmallBoth <= room ? caption
            : SmallName + sky + SmallHigh <= room ? caption with { Low = false }
            : LeastName + sky + LeastHigh <= room ? least
            : SmallName + FamilySpace.S1 + SmallHigh <= room ? caption with { Sky = false, Low = false }
            : LeastName + FamilySpace.S1 + LeastHigh <= room ? least with { Sky = false }
            : null;
    }
}

/// <summary>[S-21212] [S-21214] A day's parts in each form: which its width holds and where they stand. Pure; whole DIPs.</summary>
public static class ForecastRow
{
    /// <summary>From these widths a row has the bar between low and high, the sky in words, the rain's amount.</summary>
    public const double BarFrom = 260, WordsFrom = 380, AmountFrom = 450;

    /// <summary>The range bar's least and, once the words can take the rest, its most; the words' least.</summary>
    public const double BarLeast = 32, BarMost = 120, WordsLeast = 92;

    public static string Name(ForecastWeek week, ForecastDay day) => WeatherReport.DayLabel(week.Locale, day.Day, week.Today);

    /// <summary>The chance of a wet day; a dry one says nothing.</summary>
    public static string Chance(ForecastWeek week, ForecastDay day) => WeatherWords.IsWet(day) ? WeatherReport.Chance(week.Locale, day.PrecipitationChance) : string.Empty;

    /// <summary>The amount of a wet day; a dry one says nothing.</summary>
    public static string Amount(ForecastWeek week, ForecastDay day) => WeatherWords.IsWet(day) ? WeatherReport.Precipitation(week.Locale, day.Precipitation) : string.Empty;

    /// <summary>What a day's parts keep from its sides; a narrow row's grow to the card's inset only with what its parts leave.</summary>
    public static double Side(ForecastForm form, double width, bool bare) => form switch
    {
        ForecastForm.Today => 0,
        ForecastForm.Grid => FamilySpace.Inset,
        ForecastForm.Narrow when !bare => Math.Clamp(Math.Floor((width - NarrowRoom) / 2), FamilySpace.S1, FamilySpace.Inset),
        _ => CardForms.Side(bare),
    };

    /// <summary>The room of a narrow row's parts from 84 to 100 wide.</summary>
    internal const double NarrowRoom = 76;

    /// <summary>The parts of <paramref name="day"/> in a box of <paramref name="form"/>; <paramref name="old"/>: its figures are quiet ([S-21186]);
    /// <paramref name="marked"/>: it carries the warning glyph; <paramref name="kept"/>: in room of its own after this width ([S-21218]).</summary>
    public static IReadOnlyList<ForecastCell> Of(ForecastForm form, ForecastWeek week, ForecastDay day, double width, double height, bool bare, ForecastWidths widths, AnswerMeasure measure, bool old = false, bool marked = false, bool kept = false)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(day);
        ArgumentNullException.ThrowIfNull(widths);
        ArgumentNullException.ThrowIfNull(measure);
        var lay = new Layer(week, day, width, height, widths, measure, marked && !kept);
        var side = Side(form, width, bare);
        switch (form)
        {
            case ForecastForm.Today: lay.Today(); break;
            case ForecastForm.Narrow when widths.Narrow(width, bare) is { } small: lay.Narrow(side, small); break;
            case ForecastForm.Narrow: lay.Today(); break;
            case ForecastForm.Table: lay.Table(bare); break;
            case ForecastForm.Grid: lay.Cell(); break;
        }

        if (marked && kept)
        {
            lay.Mark(width - side + (form == ForecastForm.Narrow ? FamilySpace.S1 : FamilySpace.S2));
        }

        var name = Name(week, day);
        return !old ? lay.Cells : [.. lay.Cells.Select(c => c.Text is null || c.Text.Words == name ? c : c with { Text = c.Text.Quiet(), Role = ColourRole.TextSecondary })];
    }

    private sealed class Layer(ForecastWeek week, ForecastDay day, double width, double height, ForecastWidths widths, AnswerMeasure measure, bool marked)
    {
        private readonly bool _today = day.Day == week.Today;

        public List<ForecastCell> Cells { get; } = [];

        private void Text(AnswerText text, TypeStep step, ColourRole role, double x, double wide, bool end = false)
        {
            if (text.Runs.Count > 0)
            {
                // A card lower than its line writes it smaller.
                var share = Math.Min(1, height / step.LineHeight);
                step = share < 1 ? step with { FontSize = step.FontSize * share, LineHeight = step.LineHeight * share } : step;
                Cells.Add(new(ForecastCellKind.Text, new GraphBox(x, Middle(step.LineHeight), wide, Math.Ceiling(step.LineHeight)), end) { Text = text, Step = step, Role = role });
            }
        }

        private void Sky(double x) => Cells.Add(new(ForecastCellKind.Sky, new GraphBox(x, Middle(FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon)));

        public void Mark(double x) => Cells.Add(new(ForecastCellKind.Mark, new GraphBox(x, Middle(FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon)));

        private double Middle(double size) => CardForms.Middle(height, size);

        /// <summary>
        /// [S-21211] Today under each other in the middle: under 40 wide the sky comes first, from there the high; then the other of the two, then the
        /// name, as far as the card holds them whole. An old one's mark stands beside the sky, under it, or small beside the high.
        /// </summary>
        public void Today()
        {
            var narrow = width < CardForms.Of(HighFrom);
            var room = width - (2 * (narrow ? 2 : FamilySpace.LeastInset));

            // One step for all held days: days under each other are written alike.
            var high = AnswerType.Fit([WeatherReport.Degrees(day.High)], room, widths.SmallHigh <= room ? [AnswerType.CaptionStrong, AnswerType.Least] : [AnswerType.Least], measure);
            var least = AnswerType.Least with { SemiBold = false };
            var name = AnswerType.Fit([Name(week, day)], room, widths.SmallName <= room ? [AnswerType.Caption, least] : [least], measure);
            var left = height + LayoutMath.Tolerance;
            bool Takes(double tall)
            {
                var holds = tall <= left;
                left -= holds ? tall : 0;
                return holds;
            }

            double Tall((AnswerText Text, TypeStep Step, double Width)? said) => Math.Ceiling(said!.Value.Step.LineHeight);
            var glyph = Math.Clamp(Math.Floor(Math.Min(width, height)) - (2 * FamilySpace.S1), 1, FamilyShape.Icon);
            var (reads, sky, under) = (false, false, false);
            var beside = (2 * FamilyShape.Icon) + 2 <= room;
            if (high is not null && !narrow)
            {
                reads = Takes(Math.Min(height, Tall(high)));
            }

            sky = Takes(glyph);
            under = marked && sky && !beside && Takes(FamilyShape.Icon);
            reads = reads || (high is not null && Takes(Tall(high)));
            var named = name is not null && reads && sky && left >= Tall(name) + (2 * FamilySpace.LeastInset) && Takes(Tall(name));
            var y = Math.Max(0, Math.Round(left / 2));
            if (sky)
            {
                var both = marked && beside;
                var x = Math.Round((width - glyph - (both ? FamilyShape.Icon + 2 : 0)) / 2);
                Cells.Add(new(ForecastCellKind.Sky, new GraphBox(x, y, glyph, glyph)));
                if (both)
                {
                    Cells.Add(new(ForecastCellKind.Mark, new GraphBox(x + glyph + 2, y, FamilyShape.Icon, FamilyShape.Icon)));
                }

                y += glyph;
            }

            if (under)
            {
                Cells.Add(new(ForecastCellKind.Mark, new GraphBox(Math.Round((width - FamilyShape.Icon) / 2), y, FamilyShape.Icon, FamilyShape.Icon)));
                y += FamilyShape.Icon;
            }

            if (named)
            {
                Cells.Add(new(ForecastCellKind.Text, new GraphBox(0, y, width, Tall(name)), Middle: true) { Text = name!.Value.Text, Step = name.Value.Step, Role = ColourRole.TextSecondary });
                y += Tall(name);
            }

            if (!reads)
            {
                return;
            }

            if (marked && !sky)
            {
                // One line of 20: both at their least.
                var step = AnswerType.Least;
                var wide = Math.Ceiling(measure(high!.Value.Text, step));
                if (ScaleFloor.Glyph + 2 + wide <= room)
                {
                    var x = Math.Round((width - ScaleFloor.Glyph - 2 - wide) / 2);
                    Cells.Add(new(ForecastCellKind.Mark, new GraphBox(x, Middle(ScaleFloor.Glyph), ScaleFloor.Glyph, ScaleFloor.Glyph)));
                    Text(high.Value.Text, step, ColourRole.TextPrimary, x + ScaleFloor.Glyph + 2, wide);
                    return;
                }
            }

            Cells.Add(new(ForecastCellKind.Text, new GraphBox(0, y, width, Math.Min(height, Tall(high))), Middle: true) { Text = high!.Value.Text, Step = high.Value.Step });
        }

        /// <summary>From this width a card of today alone says its high before its sky.</summary>
        private const double HighFrom = 40;

        /// <summary>[S-21211] [S-21218] The name, the sky, the high and the low; the mark stands in the low's place, or in a row without one in the name's.</summary>
        public void Narrow(double side, ForecastSmall says)
        {
            var right = width - side;
            var end = says.Low ? widths.SmallBoth : says.HighWidth;
            if (marked && !says.Low)
            {
                Mark(side);
            }
            else
            {
                Text(Name(week, day), _today ? says.Name with { SemiBold = true } : says.Name, ColourRole.TextPrimary, side, says.NameWidth);
            }

            if (says.Sky)
            {
                Sky(side + says.NameWidth + Math.Floor((right - side - says.NameWidth - end - FamilyShape.Icon) / 2));
            }

            LowHigh(says.Low, AnswerType.Caption, says.High, right, widths.SmallLow, says.HighWidth);
        }

        /// <summary>The high ending at <paramref name="right"/>, the low before it, as beside a bar; the mark stands in the low's place, so no high moves.</summary>
        private void LowHigh(bool says, TypeStep quiet, TypeStep strong, double right, double low, double high)
        {
            if (says && marked)
            {
                Mark(right - high - 2 - FamilyShape.Icon);
            }
            else if (says)
            {
                Text(WeatherReport.Degrees(day.Low), quiet, ColourRole.TextSecondary, right - high - FamilySpace.S1 - low, low, end: true);
            }

            Text(WeatherReport.Degrees(day.High), strong, ColourRole.TextPrimary, right - high, high, end: true);
        }

        public void Table(bool bare)
        {
            var side = CardForms.Side(bare);
            const double gap = FamilySpace.S3;
            var x = side;
            Text(Name(week, day), _today ? AnswerType.Strong : FamilyType.Body, ColourRole.TextPrimary, x, widths.Name);
            x += widths.Name + gap;
            Sky(x);
            x += FamilyShape.Icon + gap;
            var right = width - side;
            var room = right - x;
            var chance = widths.Chance + gap;
            var ends = widths.Low + gap + gap + widths.High;

            var words = CardForms.Of(WordsLeast) + gap;
            var amount = widths.Amount + gap;
            var (low, chanced, barred, said, measured) = widths.Holds(width, bare);
            if (!barred)
            {
                if (chanced)
                {
                    Text(Chance(week, day), FamilyType.Body, ColourRole.TextPrimary, x, widths.Chance, end: true);
                }

                if (marked && !low)
                {
                    // No low to give way: the mark stands for the name, as in a small row.
                    Cells.RemoveAt(0);
                    Mark(side);
                }

                LowHigh(low, FamilyType.Body, AnswerType.Strong, right, widths.Low, widths.High);
                return;
            }

            var bar = room - chance - ends - (said ? words : 0) - (measured ? amount : 0);
            if (said)
            {
                // Once the amount stands the bar grows no more than it needs and the words take the rest.
                var more = measured ? Math.Max(0, bar - CardForms.Of(BarMost)) : 0;
                bar -= more;
                var wide = words - gap + more;
                AnswerText[] skies = [WeatherReport.Describe(week.Locale, day.Code), WeatherWords.Brief(week.Locale, day.Code)];
                if (AnswerType.Fit(skies, wide, [FamilyType.Body, AnswerType.Caption], measure) is { } sky)
                {
                    Text(sky.Text, sky.Step, ColourRole.TextSecondary, x, wide);
                }

                x += wide + gap;
            }

            Text(Chance(week, day), FamilyType.Body, ColourRole.TextPrimary, x, widths.Chance, end: true);
            x += chance;
            if (measured)
            {
                Text(Amount(week, day), FamilyType.Body, ColourRole.TextPrimary, x, widths.Amount, end: true);
                x += amount;
            }

            if (marked)
            {
                Mark(x + widths.Low - FamilyShape.Icon);
            }
            else
            {
                Text(WeatherReport.Degrees(day.Low), FamilyType.Body, ColourRole.TextSecondary, x, widths.Low, end: true);
            }

            x += widths.Low + gap;
            var range = day is { Low: { } from, High: { } to } ? WeatherReport.RangeBar(from, to, widths.Coldest, widths.Warmest) : (0, 0);
            Cells.Add(new(ForecastCellKind.Range, new GraphBox(x, Middle(FamilyShape.Track), bar, FamilyShape.Track)) { Range = range });
            Text(WeatherReport.Degrees(day.High), AnswerType.Strong, ColourRole.TextPrimary, right - widths.High, widths.High, end: true);
        }

        /// <summary>[S-21214] Four parts in the middle of the cell, 4 between them.</summary>
        public void Cell()
        {
            var y = FamilySpace.S1;
            if (marked)
            {
                Cells.Add(new(ForecastCellKind.Mark, new GraphBox(width - FamilySpace.S1 - FamilyShape.Icon, y, FamilyShape.Icon, FamilyShape.Icon)));
            }

            Line(Name(week, day), _today ? AnswerType.CaptionStrong : AnswerType.Caption);
            y += FamilySpace.S1;
            Cells.Add(new(ForecastCellKind.Sky, new GraphBox(Math.Floor((width - FamilyShape.IconLarge) / 2), y, FamilyShape.IconLarge, FamilyShape.IconLarge)));
            y += FamilyShape.IconLarge + FamilySpace.S1;
            Line(WeatherWords.HighLow(day), FamilyType.Body);
            Line(Chance(week, day), AnswerType.Caption);

            void Line(AnswerText text, TypeStep step)
            {
                var tall = Math.Ceiling(step.LineHeight);
                if (text.Runs.Count > 0)
                {
                    Cells.Add(new(ForecastCellKind.Text, new GraphBox(0, y, width, tall), Middle: true) { Text = text, Step = step });
                }

                y += tall;
            }
        }
    }
}
