using Themia.Core.Astronomy;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-22950] A graph that is no history of a load: what is expected, a place on a scale, a day, a month. It stands where a meter's bars, gauge or bar do, in their margins, whatever the style.</summary>
public abstract record MeterPicture;

/// <summary>One bar of <see cref="MeterColumns"/>: its value, not a number where none is known, and its colour.</summary>
/// <param name="Quiet">Nothing there (a dry quarter of an hour): a stub at the foot, so the time it stands for is seen.</param>
public readonly record struct MeterColumn(double Value, ColourRole Role = ColourRole.Accent, bool Quiet = false);

/// <summary>[S-22951] A bar a step of time, now the first: the coming hours, the coming quarters of an hour.</summary>
/// <param name="Bars">Now, then what comes after it.</param>
/// <param name="Low">What stands at the foot.</param>
/// <param name="High">What stands at the top.</param>
public sealed record MeterColumns(IReadOnlyList<MeterColumn> Bars, double Low, double High) : MeterPicture
{
    /// <summary>[S-22951] Whether no step of it is known: there is nothing to draw.</summary>
    public bool Empty => !Bars.Any(b => b.Quiet || double.IsFinite(b.Value));

    /// <summary>Whether its values are never near nothing (<see cref="Apart"/>): steps drawn as one are then their mean, else the highest of them.</summary>
    public bool Floats { get; init; }

    /// <summary>
    /// [S-24222] The whole time in <paramref name="count"/> bars or fewer: neighbouring steps are one bar where there is no room for a bar each. So a longer
    /// time is never the same bars as a shorter one, its end left out.
    /// </summary>
    public MeterColumns Joined(int count)
    {
        var each = (int)Math.Ceiling((double)Bars.Count / Math.Max(1, count));
        return each < 2 ? this : this with { Bars = [.. Bars.Chunk(each).Select(Join)] };
    }

    private MeterColumn Join(MeterColumn[] steps)
    {
        MeterColumn[] known = [.. steps.Where(s => !s.Quiet && double.IsFinite(s.Value))];
        return known.Length == 0 ? steps.FirstOrDefault(s => s.Quiet, steps[0])
            : known.MaxBy(s => s.Value) is var most && Floats ? most with { Value = known.Average(s => s.Value) } : most;
    }

    /// <summary>The place of a graph that is not here yet: under a title bar it stays free, a card without one says the value until it comes.</summary>
    public static MeterColumns Awaited { get; } = new([], 0, 1);

    /// <summary>The scale of values that are never near nothing (a temperature, the air's pressure): the lowest has <see cref="Foot"/> of the height, so the bars tell them apart.</summary>
    public static MeterColumns Apart(IReadOnlyList<MeterColumn> bars)
    {
        ArgumentNullException.ThrowIfNull(bars);
        double[] known = [.. bars.Select(b => b.Value).Where(double.IsFinite)];
        if (known.Length == 0)
        {
            return new(bars, 0, 1);
        }

        // Values that hardly differ are drawn level, not as mountains.
        var (low, high) = (known.Min(), known.Max());
        var span = Math.Max(high - low, 3);
        return new(bars, low - (span * Foot / (1 - Foot)), low + span) { Floats = true };
    }

    private const double Foot = 0.3;
}

/// <summary>
/// [S-22952] One thick bar, or with <paramref name="Arched"/> the gauge's band: filled up to a share, or [S-23390] with <see cref="Held"/> a scale
/// that is never filled, every step in its colour, and a point on it.
/// </summary>
/// <param name="Share">How far, 0..1.</param>
/// <param name="Regions">The scale's steps, each with its colour.</param>
/// <param name="Role">The colour of what is filled; null: each region's own (WR-43).</param>
public sealed record MeterLevel(double Share, IReadOnlyList<GaugeSegment> Regions, ColourRole? Role = null, bool Arched = false) : MeterPicture
{
    /// <summary>[S-23390] The step the value is in, at full strength, its place a point; null: it is filled up to the share.</summary>
    public int? Held { get; init; }
}

/// <summary>A stretch of a <see cref="MeterStrip"/>, 0..1, in its colour.</summary>
/// <param name="Faint">The lighter step of its colour (twilight beside the day).</param>
public readonly record struct MeterSpell(double From, double To, ColourRole Role, bool Faint = false);

/// <summary>[S-22953] A day on one thick bar, its stretches on the track, the later over the earlier, and a mark at now.</summary>
/// <param name="Now">Where now stands; null: at the bar's start, which needs no mark.</param>
public sealed record MeterStrip(IReadOnlyList<MeterSpell> Spells, double? Now) : MeterPicture;

/// <summary>[S-22954] The moon from tonight to the next turn of it: discs in equal steps of time.</summary>
/// <param name="Phase">Tonight's, 0..1 from new to new.</param>
/// <param name="To">The turn's: 0.5 the full moon, 1 the new one.</param>
/// <param name="Southern">Seen from the southern half.</param>
public sealed record MeterMoons(double Phase, double To, bool Southern = false) : MeterPicture;

/// <summary>[S-22950] A picture's shapes in its box, each where it stands in the picture's own.</summary>
public sealed record MeterDrawn(GraphBox Box, IReadOnlyList<BarPiece> Pieces) : MeterPart(Box);

/// <summary>[S-22954] One moon.</summary>
public sealed record MeterMoon(GraphBox Box, double Phase, bool Southern) : MeterPart(Box);

/// <summary>[S-22950] Where a picture's shapes stand in a box <c>width</c> by <c>height</c>, in whole DIPs. Pure.</summary>
public static class MeterPictures
{
    /// <summary>The least a bar takes with its gap; under it neighbouring steps share one ([S-24222]).</summary>
    private const double LeastPitch = 5.5;

    /// <summary>The now mark's width, what it stands over the bar's edges, and what is free beside it.</summary>
    internal const double Mark = 5, Over = 3, Beside = 3;

    /// <summary>How strong a faint stretch is beside a whole one.</summary>
    public const double Faint = 0.4;

    /// <summary>The most moons a row has.</summary>
    private const int Moons = 7;

    /// <summary>[S-24222] How many bars <paramref name="all"/> steps are in <paramref name="width"/>: one each, else one for every two of them, every three, and so on.</summary>
    public static int Count(int all, double width)
    {
        var most = Math.Max(1, (int)Math.Floor((width + MeterBars.Gap) / LeastPitch));
        var each = (int)Math.Ceiling((double)all / most);
        return each < 2 ? all : (int)Math.Ceiling((double)all / each);
    }

    /// <summary>Few wide bars stand further apart than many narrow ones.</summary>
    private static double Gap(int count, double width) => (width / count) switch { < 12 => MeterBars.Gap, < 24 => 2 * MeterBars.Gap, _ => 3 * MeterBars.Gap };

    /// <summary>Where the bar at <paramref name="index"/> of <paramref name="count"/> begins over <paramref name="width"/>.</summary>
    public static double From(int index, int count, double width) => Math.Round(index * (width + Gap(count, width)) / count);

    /// <summary>Where that bar ends.</summary>
    public static double Until(int index, int count, double width) => Math.Max(From(index, count, width) + 1, From(index + 1, count, width) - Gap(count, width));

    public static IReadOnlyList<BarPiece> Of(MeterColumns columns, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Bars.Count == 0 || width < 1 || height < 1)
        {
            return [];
        }

        var count = Count(columns.Bars.Count, width);
        columns = columns.Joined(count);

        var gap = Gap(count, width);
        double At(int i) => From(i, count, width);
        var pieces = new List<BarPiece>(count);
        for (var i = 0; i < count; i++)
        {
            var bar = columns.Bars[i];
            if (!double.IsFinite(bar.Value))
            {
                continue;
            }

            var share = Math.Clamp((bar.Value - columns.Low) / Math.Max(columns.High - columns.Low, 1e-9), 0, 1);
            var tall = bar.Quiet ? MeterBars.Least : Math.Clamp(Math.Round(share * height), MeterBars.Least, Math.Max(MeterBars.Least, height));
            pieces.Add(new(new(At(i), height - tall, Math.Max(1, At(i + 1) - gap - At(i)), tall), bar.Quiet ? ColourRole.TextDisabled : bar.Role));
        }

        return pieces;
    }

    public static IReadOnlyList<BarPiece> Of(MeterStrip strip, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(strip);
        if (width < 1 || height < 1)
        {
            return [];
        }

        var (track, radius) = (new GraphBox(0, 0, width, height), Math.Min(height / 2, FamilySpace.S3));
        double[] ends = [.. strip.Spells.SelectMany(s => new[] { s.From, s.To }).Append(0).Append(1).Where(double.IsFinite).Select(e => Math.Clamp(e, 0, 1)).Distinct().Order()];
        var pieces = new List<BarPiece>();
        double? middle = strip.Now is { } now && double.IsFinite(now) ? Math.Round(Math.Clamp((now * width) - (Mark / 2), 0, Math.Max(0, width - Mark))) : null;
        for (var i = 1; i < ends.Length; i++)
        {
            var (from, to) = (Math.Round(ends[i - 1] * width), Math.Round(ends[i] * width));
            var at = (ends[i - 1] + ends[i]) / 2;
            var spell = strip.Spells.Where(s => s.From <= at && at <= s.To).Select(s => (MeterSpell?)s).LastOrDefault();
            var (role, strength) = spell is { } own ? (own.Role, own.Faint ? Faint : 1) : (ColourRole.Track, 1);

            // Nothing lies under the mark: it stands free on any ground.
            foreach (var (left, right) in middle is { } mark ? new[] { (from, Math.Min(to, mark - Beside)), (Math.Max(from, mark + Mark + Beside), to) } : [(from, to)])
            {
                if (right > left)
                {
                    pieces.Add(new(BarPiece.Part(track, left, right), role, strength) { Track = track, Radius = radius });
                }
            }
        }

        if (middle is { } x)
        {
            pieces.Add(new(new(x, -Over, Mark, height + (2 * Over)), ColourRole.TextPrimary) { Radius = Mark / 2 });
        }

        return pieces;
    }

    /// <summary>
    /// The moons in a row, or a column on a high card, tonight's first and the turn's last, as large as the box lets them be: as many as fill it, but never two for one day;
    /// where there is room for one, tonight's.
    /// </summary>
    public static IReadOnlyList<MeterMoon> Of(MeterMoons moons, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(moons);
        if (width < 1 || height < 1)
        {
            return [];
        }

        // On a card higher than wide they stand under each other.
        if (height > width)
        {
            return [.. Of(moons, height, width).Select(m => m with { Box = new(m.Box.Y, m.Box.X, m.Box.Width, m.Box.Height) })];
        }

        const double Gap = FamilySpace.S2;
        var room = Math.Clamp((int)Math.Ceiling(((width + Gap) / (height + Gap)) - 0.1), 1, Moons);
        var days = Math.Max(0, moons.To - moons.Phase) * MoonPhase.SynodicMonth;
        var count = Math.Clamp((int)Math.Round(days) + 1, 1, room);
        var size = Math.Floor(Math.Min(height, (width - (Gap * (count - 1))) / count));
        var step = count == 1 ? 0 : (moons.To - moons.Phase) / (count - 1);
        return
        [
            .. Enumerable.Range(0, count).Select(i =>
            {
                var x = count == room && count > 1 ? i * (width - size) / (count - 1) : ((i + 0.5) * width / count) - (size / 2);
                var phase = moons.Phase + (i * step);
                return new MeterMoon(new(Math.Round(x), Math.Round((height - size) / 2), size, size), phase - Math.Floor(phase), moons.Southern);
            }),
        ];
    }
}
