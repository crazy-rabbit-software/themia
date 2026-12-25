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
        var facts = new MeterFacts(names[0], Word(card)) { ShortTitles = names[1..], Tooltip = card.Tooltip };
        if (card.Off is { } reasons)
        {
            return facts with { Bare = true, Role = ColourRole.TextSecondary, Contexts = [.. reasons.SelectMany(Worded)] };
        }

        return facts with
        {
            Role = card.Stale is null ? card.Level?.Colour ?? ColourRole.TextPrimary : ColourRole.TextTertiary,
            Contexts = Line(card),
            Plot = card.Graph is FactHistory { Other: false } history ? history.Plot : null,
            Share = share && (card.Picture ?? card.SmallPicture) is FactRail rail && double.IsFinite(rail.To) ? rail.To : null,
            Level = share,
            Stale = card.From,
            StaleShort = card.Stale is { } at ? LocaleFormat.Time(Strings.Current, at) : string.Empty,
        };
    }

    /// <summary>The one line: what the figure means; else its reason or limit; else the first thing the card has to say of it.</summary>
    private static IReadOnlyList<MeterWording> Line(FactCard card)
    {
        var said = card.Level?.Said is { } word && !word.Ways.Any(card.Figures[0].Says) ? word : null;
        var limit = Figure(card).Limited ? null : card.Limit;
        return (said ?? card.Note ?? limit ?? (card.Line ?? card.Context).FirstOrDefault()) is { } line ? [.. Worded(line)] : [];
    }

    private static IEnumerable<MeterWording> Worded(FactWords words) => words.Ways.Select((way, i) =>
    {
        var text = words.AsIs ? way : FactCard.Capital(way);
        var held = words.Held.Where(h => h.Ways.Count > i).Select(h => h.Ways[i]).Append(text).MaxBy(static t => t.Length)!;
        return new MeterWording(text, FigureTemplate.Of(held));
    });

    /// <summary>The card's figure; an amount of a whole ("419 of 931 GB") as its share, or without the whole, which the line then says.</summary>
    private static FactFigure Figure(FactCard card)
        => card.Figures[0] is { Limited: true } whole 
            ? card.Figures.FirstOrDefault(f => !f.Limited && f.Parts is [{ Unit: "%" or " %" }]) ?? card.Figures.FirstOrDefault(f => !f.Limited && f.Parts[0].Number == whole.Parts[0].Number && f.Parts[^1].Unit.Length > 0) ?? whole
            : card.Figures[0];

    /// <summary>The figure with its unit; one of several numbers ("3h 41m") is all figure. Its small form stands where the whole has no room.</summary>
    private static MeterWord Word(FactCard card)
    {
        var figure = Figure(card);
        var held = figure.Held.Append(figure).MaxBy(static f => f.Text.Length)!;
        var least = card.ShortFigures.LastOrDefault()?.Text;
        return figure.Parts is [var only]
            ? new(only.Number, only.Unit, Least: least, Held: FigureTemplate.Of(held.Parts[0].Number), HeldUnit: held.Parts is [var most] && most.Unit.Length > only.Unit.Length ? most.Unit : null)
            : new(figure.Text, Least: least, Held: FigureTemplate.Of(held.Text));
    }
}
