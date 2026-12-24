using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Widget.AirQuality;

/// <summary>[S-21234] One fact of the card: its name and its value, the value's wordings longest first.</summary>
public sealed record AirFact(string Name, IReadOnlyList<string> Values)
{
    /// <summary>The name in one word, for a row too narrow for it; null: it is one already.</summary>
    public string? Short { get; init; }
}

/// <summary>
/// [S-21234] The card's facts, the most useful first: about now (the worst pollen, the UV, the second pollen), the highest index
/// ahead, each coming day's worst. What the answer does not hold (no pollen outside Europe, no hours) is left out, and so is what says that nothing changes.
/// </summary>
public sealed record AirFacts(IReadOnlyList<AirFact> Today, AirFact? Peak, IReadOnlyList<AirFact> Days)
{
    /// <summary>The pollen named at most.</summary>
    private const int MostPollen = 2;

    /// <summary>The peak follows the first pollen and the UV: this many of <see cref="Today"/> stand before it.</summary>
    private int BeforePeak { get; init; }

    public static AirFacts Of(AirOutlook air, AirReading reading)
    {
        ArgumentNullException.ThrowIfNull(air);
        ArgumentNullException.ThrowIfNull(reading);
        List<AirFact> pollen = [.. AirQualityRules.Pollen(reading).Take(MostPollen).Select(p => new AirFact(AirText.Pollen(p.Type), [AirText.Level(p.Level)]) { Short = AirText.PollenShort(p.Type) })];
        List<AirFact> today = [.. pollen.Take(1)];
        if (reading.Uv is { } uv)
        {
            today.Add(new AirFact(AirQualityStr.Online_Air_Fact_Uv.Text(), [AirText.Uv(uv), AirText.UvWord(uv)]));
        }

        var before = today.Count;
        today.AddRange(pollen.Skip(1));

        // Good news, so it comes last: the place has a pollen forecast and it names none.
        if (pollen.Count == 0 && AirQualityRules.HasPollen(reading))
        {
            today.Add(new AirFact(AirQualityStr.Online_Air_Fact_Pollen.Text(), [AirText.Level(PollenLevel.None)]));
        }

        // Air that stays as it is says how high it goes in its line, and days that all say one thing say nothing.
        IReadOnlyList<AirFact> days = [.. air.Days.Select(d => new AirFact(AirText.Day(d.Day, air.Now), AirText.Worst(air.Scale, d.Worst)) { Short = AirText.DayShort(d.Day, air.Now) })];
        var alike = AirText.Stays(air) is not null && days.Select(d => d.Values[0]).Distinct(StringComparer.Ordinal).Count() == 1;
        return new AirFacts(
            today,
            AirText.Stays(air) is null && air.Highest is { } top ? new AirFact(AirQualityStr.Online_Air_Fact_Highest.Text(), AirText.Highest(air, top)) { Short = AirQualityStr.Online_Air_Fact_HighestName.Text() } : null,
            alike ? [] : days)
        {
            BeforePeak = before,
        };
    }

    /// <summary>
    /// [S-21235] The facts in one, two or three columns, each cut from its foot by the rows a card has: what holds now is the first
    /// column at every width, the days follow it in one column and are the second in more, so a wider card holds all a narrower one does. With no hours, so no days, what
    /// is known of now is dealt out side by side.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<AirFact>> Columns(int columns)
    {
        IReadOnlyList<AirFact> now = [.. Today.Take(BeforePeak), .. Peak is null ? Array.Empty<AirFact>() : [Peak], .. Today.Skip(BeforePeak)];
        return columns <= 1 ? [[.. now, .. Days]]
            : Days.Count > 0 ? [now, Days]
            : [.. Enumerable.Range(0, columns).Select(c => (IReadOnlyList<AirFact>)[.. now.Where((_, i) => i % columns == c)])];
    }
}
