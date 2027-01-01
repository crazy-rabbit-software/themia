using System.Globalization;
using System.Text;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-22611] A system widget of one fact on the meters' card (WR-181: "the system widgets should also be designed in a simple way. show minimal
/// information as well. no bloat."): its name, its figure and one line, a graph only of the fact itself. Pure.
/// </summary>
public static class FactMeter
{
    /// <summary>What the card can call itself, the longest first; a drive's bare letter, which would cut "Free on System (C:)" before its end, is not one of them.</summary>
    public static IEnumerable<string> Names(FactCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.Names.Concat(card.Tags.Where(t => !card.Names[0].EndsWith($" ({t})", StringComparison.Ordinal))).Distinct();
    }

    public static MeterFacts Of(FactCard card, bool share = false)
    {
        ArgumentNullException.ThrowIfNull(card);
        string[] names = [.. Names(card)];
        var facts = new MeterFacts(names[0], Word(card)) { ShortTitles = names[1..], Meaning = names[0], Tooltip = card.Tooltip };
        if (card.Off is { } reasons)
        {
            return facts with { Bare = true, Role = ColourRole.TextSecondary, Contexts = [.. reasons.SelectMany(Worded)] };
        }

        var picture = Picture(card);
        return facts with
        {
            Picture = picture,
            Worded = picture is not null,
            Role = card.Stale is null ? card.Level?.Colour ?? ColourRole.TextPrimary : ColourRole.TextTertiary,
            Contexts = Line(card),
            Plot = (card.Graph as FactHistory)?.Plot,
            Share = share && card.Share is { } part && double.IsFinite(part) ? part : null,
            Level = share,
            Stale = card.From,
            StaleShort = card.Stale is { } at ? LocaleFormat.Time(Strings.Current, at) : string.Empty,
        };
    }

    /// <summary>
    /// [S-22958] The graph of a fact of the sky (WR-181: a graph only of the fact itself): where it stands on its scale, its place in the day or
    /// the month, else its coming hours; null: it has none, or a history the meters draw themselves.
    /// </summary>
    private static MeterPicture? Picture(FactCard card) => (card.Picture, card.Graph) switch
    {
        (FactSteps steps, _) => Level(steps),
        (FactTrack track, _) => new MeterStrip([.. track.Stretches.Select(s => new MeterSpell(s.From, s.To, s.Role, s.Faint))], track.Now is > 0 ? track.Now : null),
        (FactCycle cycle, _) => new MeterLevel(cycle.Over, [], ColourRole.Moon),
        (_, FactCourse course) => Columns(course),
        _ => card.Ages && card.AwaitsGraph ? MeterColumns.Awaited : null,
    };

    /// <summary>[S-22952] A place among steps, each in its own colour: the bar filled up to it.</summary>
    public static MeterLevel Level(FactSteps steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        return new(steps.At, steps.Regions);
    }

    /// <summary>[S-23390] A place among steps as a point on the bar, or <paramref name="arched"/> on the gauge: the air quality's alone.</summary>
    /// <param name="step">The step it stands in, which is lit.</param>
    public static MeterLevel Point(FactSteps steps, int step, bool arched)
    {
        ArgumentNullException.ThrowIfNull(steps);
        return new(steps.At, steps.Regions, Arched: arched) { Held = step };
    }

    /// <summary>[S-22951] The hours from now on; the course's first is the one before.</summary>
    public static MeterColumns Columns(FactCourse course)
    {
        List<MeterColumn> bars = [.. course.Values.Skip(1).Select(v => new MeterColumn(v, course.Likely is { } likely && !(v >= likely) ? ColourRole.TextTertiary : ColourRole.Accent))];
        if (course.Floats)
        {
            return MeterColumns.Apart(bars);
        }

        // The hours fill the graph (WR-180); only next to nothing is drawn small, so a breath of wind is no storm.
        var most = bars.Select(b => b.Value).Where(double.IsFinite).DefaultIfEmpty(0).Max();
        return new(bars, course.Low, course.Share ? course.High : Math.Max(most, course.High / 4));
    }

    /// <summary>The one line: the card's own; else what the figure means; else its reason or limit; else the first thing the card has to say of it.</summary>
    private static IReadOnlyList<MeterWording> Line(FactCard card)
    {
        var said = card.Level?.Said is { } word && !word.Ways.Any(card.Figures[0].Says) ? word : null;
        var limit = Figure(card).Limited ? null : card.Limit;
        return (card.Says ?? said ?? card.Note ?? limit ?? card.Line ?? card.Context.FirstOrDefault()) is { } line ? [.. Worded(line)] : [];
    }

    private static IEnumerable<MeterWording> Worded(FactWords words) => words.Ways.Select((way, i) =>
    {
        var text = words.AsIs ? way : FactCard.Capital(way);
        var held = words.Held.Where(h => h.Ways.Count > i).Select(h => h.Ways[i]).Append(text).MaxBy(static t => t.Length)!;
        return new MeterWording(text, FigureTemplate.Of(held));
    });

    /// <summary>Whether <paramref name="share"/> is a number with its percent sign behind it, which stands for the amount beside it; a language that writes the sign first keeps the amount.</summary>
    public static bool Leads(FactFigure share)
    {
        ArgumentNullException.ThrowIfNull(share);
        return share.Parts is [{ Unit: "%" or " %" }];
    }

    /// <summary>The card's figure; an amount of a whole ("419 of 931 GB") as its share, or without the whole, which the line then says.</summary>
    private static FactFigure Figure(FactCard card)
        => card.Figures[0] is { Limited: true } whole 
            ? card.Figures.FirstOrDefault(f => !f.Limited && Leads(f)) ?? card.Figures.FirstOrDefault(f => !f.Limited && f.Parts[0].Number == whole.Parts[0].Number && f.Parts[^1].Unit.Length > 0) ?? whole
            : card.Figures[0];

    /// <summary>The figure with its unit; one of several numbers ("3h 41m") is all figure. Its small form stands where the whole has no room.</summary>
    private static MeterWord Word(FactCard card)
    {
        var figure = Figure(card);
        var held = figure.Held.Append(figure).MaxBy(static f => f.Text.Length)!;
        return figure.Parts is [var only]
            ? new(only.Number, only.Unit, Least: card.ShortFigure, Held: FigureTemplate.Of(held.Parts[0].Number), HeldUnit: held.Parts is [var most] && most.Unit.Length > only.Unit.Length ? most.Unit : null)
            : new(figure.Text, Least: card.ShortFigure, Held: FigureTemplate.Of(held.Text));
    }
}
