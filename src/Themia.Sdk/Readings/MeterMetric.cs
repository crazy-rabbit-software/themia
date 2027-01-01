using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-24835] A metric a system widget can show beside its own reading, for the user to pick.</summary>
/// <param name="Key">What the config keeps.</param>
/// <param name="Name">Its name on the settings page and on the card.</param>
public sealed record MeterMetric(string Key, LocalText Name)
{
    /// <summary>A family's single metrics, as those of its meter; <paramref name="but"/>: the keys left out.</summary>
    public static IReadOnlyList<MeterMetric> Of(IReadOnlyList<MetricKind> kinds, params IReadOnlyList<string> but)
        => [.. kinds.Where(k => !but.Contains(k.Key)).Select(k => new MeterMetric(k.Key, k.Name))];
}

/// <summary>[S-24835] One added metric as the card says it: its name and its figure.</summary>
/// <param name="Names">The longest first.</param>
/// <param name="Figures">The longest first, each with the widest it can become.</param>
public sealed record MeterRow(IReadOnlyList<string> Names, IReadOnlyList<MeterWording> Figures)
{
    /// <summary>[S-24904] "↓" of a direction: with its figure in the title bar; empty: none.</summary>
    public string Arrow { get; init; } = string.Empty;

    /// <summary>The kind's own figure, with the unit it is cut short to in a narrow title bar; null: <see cref="Figures"/> say it.</summary>
    public MeterWord? Own { get; init; }

    /// <summary>What <paramref name="card"/>, the metric's own widget, says, under the name it was picked by; "--" while nothing is read.</summary>
    public static MeterRow Of(string name, FactCard? card)
    {
        if (card is null or { Off: not null })
        {
            return new([name], [FactCard.None]);
        }

        List<MeterWording> figures = [.. card.Figures.Select(static f => new MeterWording(f.Text, Widest(f)))];
        if (card.ShortFigure is { Length: > 0 } small)
        {
            figures.Add(small);
        }

        return new([name, .. card.Names.Where(n => n.Length < name.Length).OrderByDescending(static n => n.Length)], figures);
    }

    private static string Widest(FactFigure figure)
        => figure.Held.Select(static h => FigureTemplate.Of(h.Text)).Append(FigureTemplate.Of(figure.Text)).MaxBy(static t => t.Length)!;
}
