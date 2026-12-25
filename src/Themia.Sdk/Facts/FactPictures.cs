using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>[S-21965] The one picture of a kind, as data. All of them stand in one slot, on one line, with their labels under it.</summary>
public abstract record FactPicture;

/// <summary>A share of a whole: the rail filled from <paramref name="From"/> to <paramref name="To"/>, both ends in words.</summary>
public sealed record FactRail(double To, FactWords? Left = null, FactWords? Right = null, double From = 0) : FactPicture;

/// <summary>A place on a scale and where its two levels begin: the rail filled up to <paramref name="At"/>, a mark at each level.</summary>
/// <param name="Low">The scale's start.</param>
/// <param name="High">Its end.</param>
/// <param name="At">The reading.</param>
/// <param name="Start">What its start is called ("20 °C").</param>
/// <param name="First">The first level, its label ending at its mark ("warm 85").</param>
/// <param name="Second">The second, its label starting at its mark ("95 hot").</param>
public sealed record FactScale(double Low, double High, double At, string Start, FactStop First, FactStop Second) : FactPicture;

/// <summary>A named place: on a scale its value, on a track its share of the width.</summary>
public readonly record struct FactStop(double At, string Label);

/// <summary>Equal steps, each with its word, the present one lit.</summary>
/// <param name="Words">The steps' words, the lowest first.</param>
/// <param name="Now">The present step.</param>
/// <param name="Quiet">The present step is nothing to see (no pollen at all): grey.</param>
public sealed record FactSteps(IReadOnlyList<string> Words, int Now, bool Quiet = false) : FactPicture
{
    /// <summary>[S-22958] Where the value stands on the whole scale, 0..1.</summary>
    public required double At { get; init; }

    /// <summary>[S-22958] The scale's steps, each with its colour.</summary>
    public required IReadOnlyList<GaugeSegment> Regions { get; init; }
}

/// <summary>A stretch of a track in a colour of its own, 0..1; <paramref name="Faint"/>: its lighter step (twilight beside the day).</summary>
public readonly record struct FactStretch(double From, double To, ColourRole Role, bool Faint = false);

/// <summary>A day, or the next one: its stretches, now, and the kind's own moment.</summary>
/// <param name="Stretches">What differs from the rail, drawn in this order.</param>
/// <param name="Now">Where now stands; null: not on it.</param>
/// <param name="Own">The kind's own moment; null: not on it (a sun that does not set).</param>
/// <param name="Labels">The other moments with a name, the more telling first.</param>
public sealed record FactTrack(IReadOnlyList<FactStretch> Stretches, double? Now, FactStop? Own, IReadOnlyList<FactStop> Labels) : FactPicture;

/// <summary>A moon of the cycle: where its date stands, its phase, what is written under it; <paramref name="Own"/>: the kind's own.</summary>
public readonly record struct FactPhase(double At, double Phase, string Label, bool Own = false);

/// <summary>The next phases of the moon by date.</summary>
public sealed record FactCycle(IReadOnlyList<FactPhase> Phases, bool Southern) : FactPicture
{
    /// <summary>[S-22958] How much of the month to the card's own phase is over, 0..1.</summary>
    public required double Over { get; init; }
}

/// <summary>Probes, one tick each, the oldest first: true where one was lost.</summary>
public sealed record FactTicks(IReadOnlyList<bool> Lost, FactWords Left, FactWords Right) : FactPicture
{
    /// <summary>The longer strip under the first on a tall card.</summary>
    public FactTicks? Longer { get; init; }
}

/// <summary>The newest probes as a bare line, <paramref name="Top"/> its height. Only small: the graph is its large form.</summary>
public sealed record FactProbes(IReadOnlyList<double> Values, double Top) : FactPicture;
