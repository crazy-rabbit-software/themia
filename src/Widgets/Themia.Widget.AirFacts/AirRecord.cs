using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Time;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Facts;

namespace Themia.Widget.AirFacts;

/// <summary>
/// [S-22401] What each kind of the air facts says on the one card (<see cref="FactCard"/>): its number and the word for it, why that matters, the
/// days ahead. Which of it a box holds is the card's. Pure: the answers, the clock and the scale in, the record out.
/// </summary>
/// <param name="Kind">The reading.</param>
/// <param name="Air">The air answer.</param>
/// <param name="Hours">The place's coming hours; null: not asked for, or not there.</param>
/// <param name="Scale">The index's scale at the place.</param>
/// <param name="Now">The moment.</param>
/// <param name="Zone">The clock the times are said in.</param>
public sealed record AirRecord(AirFactKind Kind, AirReading Air, AirHours? Hours, AirQualityScale Scale, DateTimeOffset Now, TimeZoneInfo Zone)
{
    /// <summary>The hours a graph covers, on a card under 560 wide and from there; the setting's ([S-21973]).</summary>
    public (int Span, int Wide) Spans { get; init; } = (MetricHours.Air.Automatic, MetricHours.Air.Wide);

    /// <summary>The rows of days to come.</summary>
    private const int Ahead = 3;

    private static Locale Said => Strings.Current;

    private static FactClass Class(AirFactKind kind) => AirKinds.Of(kind.ToString()).Class;

    /// <summary>[S-22408] The card without a reading, <paramref name="why"/> its context.</summary>
    public static FactCard Unread(AirFactKind kind, AirQualityScale scale, string? why)
        => FactCard.Unread(Class(kind), AirWords.Names(kind, scale), AirWords.Tags(kind, scale), why is { Length: > 0 } ? [(FactWords)why] : []);

    /// <summary>The record.</summary>
    public FactCard Card()
    {
        if (AirFactRules.Now(Kind, Air, Scale) is not { } value)
        {
            // [S-22408] Pollen is forecast in Europe alone; any other reading left out has no known reason.
            var pollen = Kind == AirFactKind.Pollen || AirFactRules.Pollen(Kind) is not null;
            return Unread(Kind, Scale, (pollen ? AirFactsStr.AirFacts_Off_Europe : AirFactsStr.AirFacts_Off_Missing).Text());
        }

        return Kind switch
        {
            AirFactKind.Index => Index(value),
            AirFactKind.Uv => Uv(value),
            AirFactKind.Pollen => Pollens(value),
            _ => AirFactRules.Pollen(Kind) is { } type ? Pollen(type, value) : Dust(value),
        };
    }

    private string Number(double value) => AirFactRules.Number(Said, Kind, value);

    /// <summary>[S-22410] The widest a reading gets: two digits of UV, three of anything else.</summary>
    private string Widest => LocaleFormat.Integer(Said, Kind == AirFactKind.Uv ? 10 : 200);

    private FactCard Plain(FigureKind figure, params IReadOnlyList<FactFigure> figures)
        => new(Class(Kind), AirWords.Names(Kind, Scale), figures) { Tags = AirWords.Tags(Kind, Scale), Kind = figure, Ages = true };

    /// <summary>
    /// [S-22402] A step and its number: the word is the figure and the number stands beside it ("Fair 25"); in a box too narrow for both the
    /// number stays, and the word is said under it where a line is free. No larger box loses the number a smaller one says.
    /// </summary>
    private FactCard Stepped(FactLevel level, FactSteps steps, string number, string unit)
    {
        // [S-22410] Its room is every step's word with a number of three digits; where the table has short words, the same with those.
        FactFigure Whole(string word, string count) => FactFigure.Of(word + " " + count, unit);
        FactFigure Room(string word, Func<FactWords, string> pick) => Whole(word, number) with { Held = [.. level.Held.Select(h => Whole(pick(h), Widest))] };
        List<FactFigure> figures = [Room(level.Word!, h => h.Ways[0])];
        if (level.Held.Any(h => h.Ways.Count > 1))
        {
            figures.Add(Room(level.Short ?? level.Word!, h => h.Ways[^1]));
        }

        return Plain(FigureKind.Text, figures) with
        {
            ShortFigures = [FactFigure.Of(number, unit) with { Held = [FactFigure.Of(Widest, unit)] }],
            // Without a unit the short figure is the least one already: said twice, the plan keeps it for the dot alone.
            Dot = unit.Length > 0 ? FactFigure.Of(number) with { Held = [FactFigure.Of(Widest)] } : null,
            Level = level,
            SmallPicture = steps,
        };
    }

    // ---- the index ---------------------------------------------------------------------------------------

    private FactCard Index(double index)
    {
        var points = AirAhead.Points(Kind, Hours, Scale, index, Now, Zone);
        var card = Stepped(FactLevels.Air(Said, Scale, index), FactSegments.Air(Said, Scale, index), Number(index), string.Empty);

        // [S-22403] How long the band holds and what follows, by the rule the air card reads too.
        var outlook = AirOutlook.Of(Scale, Math.Round(index, MidpointRounding.AwayFromZero), Hours, Now, Zone);
        var context = new List<FactWords>();
        if (AirWords.Holds(outlook) is { } holds)
        {
            context.Add(holds);
        }

        if (AirWords.Follows(outlook) is { } follows)
        {
            context.Add(follows);
        }

        card = card with { Context = context };
        if (points.Count == 0)
        {
            // Without its hours a large card has no course to draw: there it draws the bands, as the other steps do.
            return card with { Picture = card.SmallPicture };
        }

        var rows = new List<FactLine>();
        if (HourCourse.Highest(points.Skip(1)) is { } top && top.At != points[^1].At && Number(top.Value) != Number(index))
        {
            rows.Add(Row([AirFactsStr.AirFacts_Row_Highest.Text(), AirFactsStr.AirFacts_Row_HighestShort.Text()], AirWords.Highest(Number(top.Value), top.At, Today))
                with { Held = AirFactsStr.AirFacts_Say_HighestLeast.Format(("index", Widest), ("day", HeldTime.Weekday(Said, NameWidth.Short))) });
        }

        rows.AddRange(Coming(points, index).Select(day => DayRow(day.Day, AirWords.Distinct(
        [
            AirFactsStr.AirFacts_Say_DayWorst.Format(("band", Band(day.High.Value)), ("index", Number(day.High.Value))),
            AirFactsStr.AirFacts_Say_DayWorstShort.Format(("band", Band(day.High.Value)), ("index", Number(day.High.Value))),
            AirFactsStr.AirFacts_Say_DayWorstShort.Format(("band", BandShort(day.High.Value)), ("index", Number(day.High.Value))),
        ])) with { Held = HeldTime.Widest(card.Level!.Held.Select(word => word.Ways[^1]).Select(band => AirFactsStr.AirFacts_Say_DayWorstShort.Format(("band", band), ("index", Widest)))) }));

        // The line in the colour of what is not fine: from where the third band begins.
        var fine = AirQualityRules.Breakpoints(Scale)[1];
        return card with
        {
            Rows = rows,
            Graph = Course(points, index, 1.5 * fine, fine / 2, new FactLimit(fine, FactLevels.AirWords(Said, Scale)[(int)AirBand.Third], Warns: true)),
        };
    }

    private string Band(double index) => FactLevels.Air(Said, Scale, index).Word!;

    private string BandShort(double index) => FactLevels.Air(Said, Scale, index).Short ?? Band(index);

    // ---- a pollutant -------------------------------------------------------------------------------------

    private FactCard Dust(double value)
    {
        var guide = AirFactRules.Guide(Kind)!.Value;
        var points = AirAhead.Points(Kind, Hours, Scale, value, Now, Zone);

        // [S-22405] Held against the guide only over the time the guide is for; with one reading alone the card names the guide and judges nothing.
        var mean = AirAhead.Mean(Kind, points);
        string bare = AirFactsStr.AirFacts_Say_Guide.Format(("limit", LocaleFormat.Number(guide, 0)));
        string least = AirFactsStr.AirFacts_Say_GuideLeast.Format(("limit", LocaleFormat.Number(guide, 0)));
        FactWords Against(double over) => new(FactLevels.Guide(Said, over, guide).Word!, bare);
        var against = mean is { } held ? new FactWords([.. Against(held).Ways]) { Held = [Against(0), Against(2 * guide)] } : new FactWords(bare);
        var (note, noted) = Next(points, value, mean > guide ? guide : null);
        IReadOnlyList<FactWords> all = note is null ? [against] : [against, note];
        var card = Plain(FigureKind.Number, FactFigure.Of(Number(value), AirFactRules.Dust) with { Held = [FactFigure.Of(Widest, AirFactRules.Dust)] }) with
        {
            Dot = FactFigure.Of(Number(value)) with { Held = [FactFigure.Of(Widest)] },
            Note = note,

            // From 130 high the guide stands first and what comes after it.
            NoteInContext = false,
            Context = [against],
            ContextTall = all,
            Tile = all,
            Line = all,
            Stack = [new(bare, least)],
        };
        if (points.Count == 0)
        {
            return card;
        }

        var rows = new List<FactLine>();
        var most = AirFactsStr.AirFacts_Say_Up.Format(("value", Widest));
        var days = AirAhead.Days(points);
        if (days[0].Day == Today)
        {
            // The hour the note names is not said again: then the row says where the day goes after it.
            var high = days[0].High;
            var rises = Number(high.Value) != Number(value) && high.Value > value;
            if (rises && high.At != noted)
            {
                rows.Add(Row([AirFactsStr.AirFacts_Row_LaterToday.Text(), Str.Common_Today.Text()], UpTo(high)) with { Held = most });
            }
            else if (HourCourse.Lowest(points.Skip(1).Where(p => AirAhead.On(p.At) == Today && (!rises || p.At > high.At))) is { } after
                && after.Value < (rises ? high.Value : value) && Number(after.Value) != Number(rises ? high.Value : value) && after.At != noted)
            {
                rows.Add(Row([AirFactsStr.AirFacts_Row_LaterToday.Text(), Str.Common_Today.Text()], AirWords.Distinct(
                [
                    AirFactsStr.AirFacts_Say_DownAt.Format(("value", Number(after.Value)), ("time", AirWords.Time(Said, after.At))),
                    AirFactsStr.AirFacts_Say_Down.Format(("value", Number(after.Value))),
                ])) with { Held = AirFactsStr.AirFacts_Say_Down.Format(("value", Widest)) });
            }
        }

        rows.AddRange(Coming(points, value).Select(day => DayRow(day.Day, UpTo(day.High)) with { Held = most }));
        var (top, step) = Kind switch { AirFactKind.Pm25 => (30, 10), AirFactKind.Pm10 => (60, 20), _ => (130, 50) };
        var word = (Kind == AirFactKind.Ozone ? AirFactsStr.AirFacts_Say_GuideEight : AirFactsStr.AirFacts_Say_GuideDay).Format(("limit", LocaleFormat.Number(guide, 0)));
        return card with { Rows = rows, Graph = Course(points, value, top, step, new FactLimit(guide, word)) };
    }

    /// <summary>[S-22404] What comes: back under its guide where it is over it, else its highest ahead, else how low it goes; none where it stays as it is.</summary>
    private (FactWords? Say, DateTimeOffset? At) Next(IReadOnlyList<HourValue> points, double value, double? over)
    {
        if (points.Count == 0)
        {
            return (null, null);
        }

        if (over is { } guide && AirAhead.Under(Kind, points, guide) is { } day)
        {
            return (AirWords.Back(day, Today), null);
        }

        var ahead = points.Skip(1).ToList();
        var (high, low) = (HourCourse.Highest(ahead)!.Value, HourCourse.Lowest(ahead)!.Value);
        var up = high.Value > value && Number(high.Value) != Number(value);
        if (!up && (low.Value >= value || Number(low.Value) == Number(value)))
        {
            return (null, null);
        }

        var to = up ? high : low;
        if (to.At == ahead[^1].At)
        {
            // [S-22360] The hours end before it turns: which way it goes is known, how far is not.
            return ((up ? AirFactsStr.AirFacts_Say_Rising : AirFactsStr.AirFacts_Say_Falling).Text(), null);
        }

        return (AirWords.Peak(Number(to.Value), Widest, to.At, Today, down: !up), to.At);
    }

    private IReadOnlyList<string> UpTo(HourValue high) =>
    [
        AirFactsStr.AirFacts_Say_UpAt.Format(("value", Number(high.Value)), ("time", AirWords.Time(Said, high.At))),
        AirFactsStr.AirFacts_Say_Up.Format(("value", Number(high.Value))),
    ];

    // ---- the UV index ------------------------------------------------------------------------------------

    private FactCard Uv(double index)
    {
        var steps = FactSegments.Uv(Said, index);
        var card = Stepped(FactLevels.Uv(Said, index), steps, Number(index), string.Empty);
        var (cream, shade) = (From(i => FactLevels.UvStep(i) >= UvLevel.Moderate), From(i => FactLevels.UvStep(i) >= UvLevel.VeryHigh));
        var level = (UvLevel)steps.Now;

        // [S-22407] What to do about it, by the WHO's advice for each step, and where the next advice begins.
        FactWords advice = level switch
        {
            UvLevel.Low => new(AirFactsStr.AirFacts_Uv_None.Text(), AirFactsStr.AirFacts_Uv_NoneShort.Text()),
            UvLevel.Moderate or UvLevel.High => new(AirFactsStr.AirFacts_Uv_Cream.Text(), AirFactsStr.AirFacts_Uv_CreamShort.Text()),
            _ => new(AirFactsStr.AirFacts_Uv_Shade.Text()),
        };
        IReadOnlyList<FactLine> rows = level switch
        {
            UvLevel.Low => [Row([AirFactsStr.AirFacts_Row_Cream.Text(), AirFactsStr.AirFacts_Row_CreamShort.Text()], [Begins(cream)])],
            UvLevel.Moderate or UvLevel.High => [Row([AirFactsStr.AirFacts_Row_Shade.Text(), AirFactsStr.AirFacts_Row_ShadeShort.Text()], [Begins(shade)])],
            _ => [],
        };
        return card with { Picture = steps, Context = [advice], Rows = rows };
    }

    // ---- pollen ------------------------------------------------------------------------------------------

    private FactCard Pollen(PollenType type, double grains)
    {
        var steps = FactSegments.Pollen(Said, type, grains);
        var (moderate, high) = (From(i => AirQualityRules.Level(type, i) >= PollenLevel.Moderate), From(i => AirQualityRules.Level(type, i) >= PollenLevel.High));
        List<string> others = AirQualityRules.Pollen(Air).Where(p => p.Type != type).Take(1).SelectMany(p => new[]
        {
            AirFactsStr.AirFacts_Say_PollenLevel.Format(("pollen", AirWords.Pollen(p.Type)), ("level", LevelWithin(p.Level))),
            AirWords.Pollen(p.Type),
        }).ToList();
        var other = Row([AirFactsStr.AirFacts_Row_Other.Text(), AirFactsStr.AirFacts_Row_OtherShort.Text()],
            others.Count > 0 ? others : [AirFactsStr.Online_Air_PollenNone.Text()]) with { Keeps = true };
        var most = Row([AirFactsStr.AirFacts_Row_High.Text(), FactLevels.PollenWords(Said)[(int)PollenLevel.High]], [Begins(high)]);
        var next = steps.Now == (int)PollenLevel.High ? most : Row([AirFactsStr.AirFacts_Row_Moderate.Text(), FactLevels.PollenWords(Said)[(int)PollenLevel.Moderate]], [Begins(moderate)]);
        if (steps.Quiet)
        {
            return None(steps, type) with
            {
                Context = [new(AirFactsStr.AirFacts_Say_Trace.Text(), AirFactsStr.AirFacts_Say_TraceShort.Text())],
                Rows = [other, next, most],
            };
        }

        var level = (PollenLevel)steps.Now;
        var card = Stepped(FactLevels.Pollen(Said, type, grains), steps, Number(grains), AirFactRules.Grains);
        FactWords from = AirFactsStr.AirFacts_Say_HighFrom.Format(("count", LocaleFormat.Integer(high)));
        return card with
        {
            Picture = steps,
            Context = level == PollenLevel.High ? [] : [from],
            Rows = [other, next],
        };
    }

    private FactCard Pollens(double grains)
    {
        var ranked = AirQualityRules.Pollen(Air);
        if (ranked.Count == 0)
        {
            return None(FactSegments.Pollen(Said, PollenType.Grass, 0), PollenType.Grass) with { Context = [new(AirFactsStr.AirFacts_Say_NoPollen.Text(), AirFactsStr.Online_Air_PollenNone.Text())] };
        }

        var worst = ranked[0].Type;
        var name = AirWords.Pollen(worst);
        var steps = FactSegments.Pollen(Said, worst, grains);
        var card = Stepped(FactLevels.Pollen(Said, worst, grains), steps, Number(grains), AirFactRules.Grains);
        FactWords who = ranked.Count == 1
            ? new(AirFactsStr.AirFacts_Say_Only.Format(("pollen", name)), name)
            : new(AirFactsStr.AirFacts_Say_Then.Format(("pollen", name), ("next", AirWords.Pollen(ranked[1].Type))), name);
        List<FactLine> rows = [];
        if (ranked[0].Level < PollenLevel.High)
        {
            var high = LocaleFormat.Integer(From(i => AirQualityRules.Level(worst, i) >= PollenLevel.High));
            rows.Add(Row([name], [.. new[] { high + AirFactRules.Grains, high }.Select(count => AirFactsStr.AirFacts_Row_HighFrom.Format(("count", count)))]));
        }

        rows.AddRange(ranked.Skip(1).Select(p =>
        {
            var (word, count) = (FactLevels.Pollen(Said, p.Type, Air.Pollen[p.Type]).Word!, Number(Air.Pollen[p.Type]) + AirFactRules.Grains);
            return Row([AirWords.Pollen(p.Type)], [AirFactsStr.AirFacts_Say_LevelCount.Format(("level", word), ("count", count)), word]) with { Keeps = true };
        }));
        if (Air.Pollen.Count > ranked.Count)
        {
            rows.Add(Row([AirFactsStr.AirFacts_Row_Others.Text(), AirFactsStr.AirFacts_Row_OthersShort.Text()], [FactLevels.PollenWords(Said)[0]]) with { Keeps = true });
        }

        return card with { Picture = steps, Context = [who], Rows = rows };
    }

    /// <summary>No pollen: a step like the others, its word and its number, the segment grey.</summary>
    private FactCard None(FactSteps steps, PollenType type) => Stepped(FactLevels.Pollen(Said, type, 0), steps, Number(0), AirFactRules.Grains) with { Picture = steps };

    private static string LevelWithin(PollenLevel level) => (level switch
    {
        PollenLevel.High => AirFactsStr.AirFacts_Say_LevelHigh,
        PollenLevel.Moderate => AirFactsStr.AirFacts_Say_LevelModerate,
        _ => AirFactsStr.AirFacts_Say_LevelLow,
    }).Text();

    // ---- what they share ---------------------------------------------------------------------------------

    private DateOnly Today => AirAhead.On(TimeZoneInfo.ConvertTime(Now, Zone));

    /// <summary>The next days, or none where each of them is written as <paramref name="now"/> is: steady air is said once, not once a day.</summary>
    private IReadOnlyList<AirSpan> Coming(IReadOnlyList<HourValue> points, double now)
    {
        List<AirSpan> days = [.. AirAhead.Days(points).Where(d => d.Day > Today).Take(Ahead)];
        return days.All(d => Number(d.High.Value) == Number(now)) ? [] : days;
    }

    /// <summary>The first whole number at which <paramref name="holds"/> says yes: where a level begins, read off the rule that has it.</summary>
    private static int From(Func<int, bool> holds) => Enumerable.Range(0, 1001).First(holds);

    private static string Begins(int from) => AirFactsStr.AirFacts_Say_From.Format(("count", LocaleFormat.Integer(from)));

    private FactLine DayRow(DateOnly day, IReadOnlyList<string> values) => Row(AirWords.Distinct([AirWords.Day(day, Today), AirWords.Weekday(day)]), values)
        with { HeldNames = [HeldTime.Widest([Str.Common_Tomorrow.Text(), HeldTime.Weekday(Said)]), HeldTime.Weekday(Said, NameWidth.Short)] };

    private static FactLine Row(IReadOnlyList<string> names, IReadOnlyList<string> values)
        => new(new FactRow(names[0], [.. values.Select(FactValue.Plain)]) { Shorter = [.. names.Skip(1)] });

    /// <summary>[S-22404] The hours ahead on the kind's fixed scale, from 0 to <paramref name="top"/>, widened by whole <paramref name="step"/>s; it starts at the reading.</summary>
    private FactCourse? Course(IReadOnlyList<HourValue> points, double value, double top, double step, FactLimit limit)
    {
        FactCourse? Of(int span)
        {
            var (values, words) = FactHours.Of(Said, Hours!.Hours, h => TimeZoneInfo.ConvertTime(h.At, Zone),
                h => h.At <= Now && h.At > Now.AddHours(-1) ? value : AirFactRules.Hourly(Kind, h, Scale), Now, span);
            if (values.Count == 0)
            {
                return null;
            }

            var (low, high) = FactCourse.Scale(values, 0, top, step);
            var peak = Enumerable.Range(1, values.Count - 1).Where(i => double.IsFinite(values[i])).DefaultIfEmpty(1).MaxBy(i => values[i]);
            return new FactCourse(values, low, high)
            {
                Now = Str.Answer_Now.Text(),
                Hours = words,
                Limit = limit,
                Peaks = peak > 1 && peak < values.Count - 1 && double.IsFinite(values[peak]) ? [new FactPeak(peak, Number(values[peak]))] : [],
            };
        }

        return points.Count == 0 || Of(Spans.Span) is not { } course ? null
            : Spans.Wide == Spans.Span ? course : course with { Longer = Of(Spans.Wide) };
    }
}
