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

/// <summary>[S-21212] The widest each part is over all held days: every row's columns stand at one place, whatever is scrolled to.</summary>
public sealed record ForecastWidths(double Name, double SmallName, double Both, double SmallBoth, double SmallHigh, double SmallLow, double Chance, double Amount, double Low, double High, double Coldest, double Warmest)
{
    /// <summary>[S-21211] The rows under a stack, the days after today: the name and the high on Caption.</summary>
    public (double Name, double High) Next { get; init; }

    /// <summary>[S-21211] The same on the legible floor, for the narrowest card.</summary>
    public (double Name, double High) Least { get; init; }

    /// <summary>The columns' least: "Today", "75%", "2.6 mm", "-6°", "13°".</summary>
    public const double NameLeast = 40, ChanceLeast = 36, AmountLeast = 48, LowLeast = 24, HighLeast = 26;

    public static ForecastWidths Of(ForecastWeek week, AnswerMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(measure);
        double Widest(Func<ForecastDay, AnswerText> text, TypeStep step, double least = 0)
            => Math.Max(CardForms.Of(least), week.Days.Select(d => Math.Ceiling(measure(text(d), step))).DefaultIfEmpty(0).Max());
        var (coldest, warmest) = ForecastCurve.Scale(week.Days.SelectMany(d => new[] { d.Low, d.High }));
        return new ForecastWidths(
            Widest(d => ForecastRow.Name(week, d), AnswerType.Strong, NameLeast),
            Widest(d => ForecastRow.Name(week, d), AnswerType.CaptionStrong),
            Widest(WeatherWords.HighLow, FamilyType.Body),
            Widest(WeatherWords.HighLow, AnswerType.Caption),
            Widest(d => WeatherReport.Degrees(d.High), AnswerType.CaptionStrong),
            Widest(d => WeatherReport.Degrees(d.Low), AnswerType.Caption),
            Widest(d => ForecastRow.Chance(week, d), FamilyType.Body, ChanceLeast),
            Widest(d => ForecastRow.Amount(week, d), FamilyType.Body, AmountLeast),
            Widest(d => WeatherReport.Degrees(d.Low), FamilyType.Body, LowLeast),
            Widest(d => WeatherReport.Degrees(d.High), AnswerType.Strong, HighLeast),
            coldest,
            warmest)
        {
            Next = Stacked(AnswerType.Caption, AnswerType.CaptionStrong),
            Least = Stacked(QuietLeast, AnswerType.Least),
        };

        (double, double) Stacked(TypeStep name, TypeStep high) => (
            week.Days.Skip(1).Select(d => Math.Ceiling(measure(ForecastRow.Name(week, d), name))).DefaultIfEmpty(0).Max(),
            Widest(d => WeatherReport.Degrees(d.High), high));
    }

    /// <summary>[S-21212] What a row <paramref name="width"/> wide holds: the bar between low and high, the sky in words, the rain's amount.</summary>
    public (bool Bar, bool Said, bool Amount) Holds(double width, bool bare)
    {
        const double gap = FamilySpace.S3;
        var room = width - (2 * CardForms.Side(bare)) - Name - FamilyShape.Icon - (2 * gap);
        var parts = Chance + Low + High + (3 * gap);
        var words = CardForms.Of(ForecastRow.WordsLeast) + gap;
        bool Stands(double from, double more) => width + LayoutMath.Tolerance >= CardForms.Of(from) && room >= parts + more + ForecastRow.BarLeast;
        var bar = Stands(ForecastRow.BarFrom, 0);
        var said = bar && Stands(ForecastRow.WordsFrom, words);
        return (bar, said, said && Stands(ForecastRow.AmountFrom, words + Amount + gap));
    }

    /// <summary>[S-21213] Whether a column <paramref name="width"/> wide says all that one <paramref name="whole"/> wide says.</summary>
    public bool SaysAsMuch(double width, double whole, bool bare) => Holds(width, bare) == Holds(whole, bare);

    /// <summary>[S-21211] Whether a narrow card <paramref name="width"/> wide holds a day's name beside its high.</summary>
    public bool Stacks(double width, bool bare) => Holds(Next, width, bare) || Holds(Least, width, bare);

    /// <summary>The steps and the widths of a narrow card's rows: Caption, else the legible floor.</summary>
    public (TypeStep Name, TypeStep High, double NameWidth, double HighWidth) Rows(double width, bool bare)
        => Holds(Next, width, bare) ? (AnswerType.Caption, AnswerType.CaptionStrong, Next.Name, Next.High) : (QuietLeast, AnswerType.Least, Least.Name, Least.High);

    private static TypeStep QuietLeast => AnswerType.Least with { SemiBold = false };

    private static bool Holds((double Name, double High) row, double width, bool bare)
        => row.Name + FamilySpace.S1 + row.High <= width - (2 * ForecastRow.StackSide(bare)) + LayoutMath.Tolerance;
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

    /// <summary>What a narrow card's rows keep from its sides, its stack's own.</summary>
    public static double StackSide(bool bare) => bare ? 0 : FamilySpace.S2;

    /// <summary>The parts of <paramref name="day"/> in a box of <paramref name="form"/>; <paramref name="old"/>: its figures are quiet ([S-21186]).</summary>
    public static IReadOnlyList<ForecastCell> Of(ForecastForm form, ForecastWeek week, ForecastDay day, double width, double height, bool bare, ForecastWidths widths, AnswerMeasure measure, bool old = false)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(day);
        ArgumentNullException.ThrowIfNull(widths);
        ArgumentNullException.ThrowIfNull(measure);
        var lay = new Layer(week, day, width, height, widths, measure);
        switch (form)
        {
            case ForecastForm.Stack: lay.Stack(StackSide(bare), widths.Rows(width, bare)); break;
            case ForecastForm.Narrow: lay.Narrow(CardForms.Side(bare)); break;
            case ForecastForm.Table: lay.Table(bare); break;
            case ForecastForm.Grid: lay.Cell(); break;
        }

        // The day's name comes first and stays.
        return !old ? lay.Cells : [.. lay.Cells.Select((c, i) => i == 0 || c.Text is null ? c : c with { Text = c.Text.Quiet(), Role = ColourRole.TextSecondary })];
    }

    private sealed class Layer(ForecastWeek week, ForecastDay day, double width, double height, ForecastWidths widths, AnswerMeasure measure)
    {
        private readonly bool _today = day.Day == week.Today;

        public List<ForecastCell> Cells { get; } = [];

        private void Text(AnswerText text, TypeStep step, ColourRole role, double x, double wide, bool end = false)
        {
            if (text.Runs.Count > 0)
            {
                Cells.Add(new(ForecastCellKind.Text, new GraphBox(x, Middle(step.LineHeight), wide, Math.Ceiling(step.LineHeight)), end) { Text = text, Step = step, Role = role });
            }
        }

        private void Sky(double x) => Cells.Add(new(ForecastCellKind.Sky, new GraphBox(x, Middle(FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon)));

        private double Middle(double size) => CardForms.Middle(height, size);

        public void Stack(double side, (TypeStep Name, TypeStep High, double NameWidth, double HighWidth) row)
        {
            Text(Name(week, day), row.Name, ColourRole.TextSecondary, side, row.NameWidth);
            Text(WeatherReport.Degrees(day.High), row.High, ColourRole.TextPrimary, width - side - row.HighWidth, row.HighWidth, end: true);
        }

        public void Narrow(double side)
        {
            var room = width - (2 * side) - widths.SmallName;
            Text(Name(week, day), _today ? AnswerType.CaptionStrong : AnswerType.Caption, ColourRole.TextPrimary, side, widths.SmallName);
            var whole = room >= FamilySpace.S1 + widths.SmallBoth;
            var end = whole ? widths.SmallBoth : widths.SmallHigh;
            Text(whole ? WeatherWords.HighLow(day) : WeatherReport.Degrees(day.High), whole ? AnswerType.Caption : AnswerType.CaptionStrong, ColourRole.TextPrimary, width - side - end, end, end: true);
            var between = room - end;
            if (between >= FamilyShape.Icon + (2 * FamilySpace.S1))
            {
                Sky(side + widths.SmallName + Math.Floor((between - FamilyShape.Icon) / 2));
            }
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
            var (barred, said, measured) = widths.Holds(width, bare);
            if (!barred)
            {
                if (room >= chance + widths.Both)
                {
                    Text(Chance(week, day), FamilyType.Body, ColourRole.TextPrimary, x, widths.Chance, end: true);
                }

                Text(WeatherWords.HighLow(day), FamilyType.Body, ColourRole.TextPrimary, right - widths.Both, widths.Both, end: true);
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

            Text(WeatherReport.Degrees(day.Low), FamilyType.Body, ColourRole.TextSecondary, x, widths.Low, end: true);
            x += widths.Low + gap;
            var range = day is { Low: { } low, High: { } high } ? WeatherReport.RangeBar(low, high, widths.Coldest, widths.Warmest) : (0, 0);
            Cells.Add(new(ForecastCellKind.Range, new GraphBox(x, Middle(FamilyShape.Track), bar, FamilyShape.Track)) { Range = range });
            Text(WeatherReport.Degrees(day.High), AnswerType.Strong, ColourRole.TextPrimary, right - widths.High, widths.High, end: true);
        }

        /// <summary>[S-21214] Four parts in the middle of the cell, 4 between them.</summary>
        public void Cell()
        {
            var y = FamilySpace.S1;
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
