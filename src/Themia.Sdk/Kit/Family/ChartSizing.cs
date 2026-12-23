namespace Themia.Sdk.Kit;

/// <summary>
/// [S-6755] The one sizing of a history band drawn the card's edge to edge ([S-6754]): the price's and the rate's history,
/// and the forecast's curve under its days. The band (the series' own room, what the chart writes over and under it apart)
/// is <see cref="BandNatural"/> tall in a new card, <see cref="NaturalWidth"/> wide. What a kind's chart keeps free over and under the band is the kind's own, added on top
/// (<see cref="Band"/>'s <c>keeps</c>): the chart only gets longer or taller, the band never shorter.
/// </summary>
public static class ChartSizing
{
    /// <summary>The band at its least: the huge icon's 48, a trend still readable.</summary>
    public const double BandLeast = FamilyShape.IconHuge;

    /// <summary>The band in a new card.</summary>
    public const double BandNatural = 72;

    /// <summary>A new band card's width.</summary>
    public const double NaturalWidth = 280;

    /// <summary>
    /// [S-6755] The sizing of a band chart that is the card's whole box: <see cref="LeastWidth"/>..<see cref="MostWidth"/> wide,
    /// as tall as the band and what its chart keeps free over and under it (<paramref name="keeps"/>), a picture that stretches.
    /// </summary>
    public static WidgetSizing Band(double keeps)
        => WidgetSizing.Of(NaturalWidth, keeps + BandNatural);
}
