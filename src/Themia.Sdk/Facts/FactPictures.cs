using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>[S-21965] The one picture of a kind, as data: where its fact stands.</summary>
public abstract record FactPicture;

/// <summary>[S-22958] A place among steps, each with its colour.</summary>
/// <param name="At">Where the value stands on the whole scale, 0..1.</param>
/// <param name="Regions">The scale's steps.</param>
public sealed record FactSteps(double At, IReadOnlyList<GaugeSegment> Regions) : FactPicture;

/// <summary>A stretch of a track in a colour of its own, 0..1; <paramref name="Faint"/>: its lighter step (twilight beside the day).</summary>
public readonly record struct FactStretch(double From, double To, ColourRole Role, bool Faint = false);

/// <summary>A day, or the next one: its stretches and now.</summary>
/// <param name="Stretches">What differs from the empty day, drawn in this order.</param>
/// <param name="Now">Where now stands; null: not on it.</param>
public sealed record FactTrack(IReadOnlyList<FactStretch> Stretches, double? Now) : FactPicture;

/// <summary>[S-22958] How much of the month to the card's own phase is over, 0..1.</summary>
public sealed record FactCycle(double Over) : FactPicture;
