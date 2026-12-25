using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>A stretch of the band as drawn, its ends in shares of its length, round where they are the band's own.</summary>
public readonly record struct MeterStretch(double From, double To, ColourRole? Role, bool RoundStart, bool RoundEnd)
{
    /// <summary>[S-23390] The step of a scale the value is in: at full strength, the others muted.</summary>
    public bool Lit { get; init; }
}

/// <summary>[S-22606] The gauge's band: up the left edge of its box, along the top and down the right, round at the two corners; or the bar style's, straight along its box. Pure.</summary>
public static class MeterArches
{
    /// <summary>The band's length along its middle.</summary>
    public static double Length(MeterArch arch)
    {
        if (arch.Straight)
        {
            return arch.Upright ? arch.Box.Height : arch.Box.Width;
        }

        var (wide, leg, r) = Middle(arch);
        return (2 * leg) + (wide - (2 * r)) + (Math.PI * r);
    }

    /// <summary>The middle line from <paramref name="from"/> to <paramref name="to"/> (0..1 of its length), a corner in short straight steps; in the part's own box.</summary>
    public static IReadOnlyList<ChartPoint> Line(MeterArch arch, double from, double to)
    {
        var length = Length(arch);
        var (_, leg, r) = Middle(arch);
        var corner = Math.PI * r / 2;
        var across = length - (2 * leg) - (2 * corner);
        const int Steps = 12;
        var stops = new List<double> { from * length, to * length };
        foreach (var start in new[] { leg, leg + corner + across })
        {
            stops.AddRange(Enumerable.Range(0, Steps + 1).Select(i => start + (corner * i / Steps)));
        }

        return [.. stops.Where(s => s >= from * length && s <= to * length).Distinct().Order().Select(s => At(arch, s))];
    }

    /// <summary>
    /// [S-22609] The track, a gap of <paramref name="gap"/> between two regions. Only a scale's have their colours there (WR-186). [S-23390] On one with a point the step
    /// the value is in is lit; on the bar nothing lies under its point, so that stands free on any ground.
    /// </summary>
    public static IReadOnlyList<MeterStretch> Track(MeterArch arch, double gap)
    {
        List<MeterStretch> track = [.. GaugeSegments.Track(arch.Regions, Turned(arch, gap)).Select(Of)];
        if (arch.Held is not { } held)
        {
            return arch.Scale ? track : [.. track.Select(s => s with { Role = null })];
        }

        track = [.. track.Select((s, i) => s with { Lit = i == held })];
        if (!arch.Straight)
        {
            return track;
        }

        // Half a DIP of a step beside the mark is none.
        var (at, free, least) = (Along(arch), ((MeterPictures.Mark / 2) + MeterPictures.Beside) / Length(arch), 0.5 / Length(arch));
        return
        [
            .. track
                .SelectMany(s => new[] { s with { To = Math.Min(s.To, at - free), RoundEnd = s.RoundEnd && s.To <= at - free }, s with { From = Math.Max(s.From, at + free), RoundStart = s.RoundStart && s.From >= at + free } })
                .Where(s => s.To - s.From > least),
        ];
    }

    /// <summary>
    /// [S-23390] The point of a scale (WR-220: "just a point that moves on it", "a point / slider that moves around on it"), in the part's own box: a disc on
    /// the gauge's band, with a ring of <see cref="Ring"/> round it, on the bar a slider's mark from edge to edge; both a little over the track. Null: not a scale.
    /// </summary>
    public static GraphBox? Point(MeterArch arch)
    {
        if (arch.Held is null)
        {
            return null;
        }

        var at = Along(arch);
        if (arch.Straight)
        {
            return new((at * arch.Box.Width) - (MeterPictures.Mark / 2), -MeterPictures.Over, MeterPictures.Mark, arch.Box.Height + (2 * MeterPictures.Over));
        }

        var (side, middle) = (arch.Stroke + (2 * MeterPictures.Over), Line(arch, at, at)[0]);
        return new(middle.X - (side / 2), middle.Y - (side / 2), side, side);
    }

    /// <summary>What parts the disc from the band it lies on, dark round a light one and light round a dark one, so the disc is clear on every step.</summary>
    public const double Ring = MeterPictures.Over;

    /// <summary>Where along a scale its point stands. The band's ends are round past its line, so its point reaches them; the bar's mark stays inside, on whole DIPs.</summary>
    private static double Along(MeterArch arch)
    {
        var (length, share) = (Length(arch), Math.Clamp(arch.Share, 0, 1));
        return !arch.Straight ? share : length <= MeterPictures.Mark ? 0.5 : (Math.Round(share * (length - MeterPictures.Mark)) + (MeterPictures.Mark / 2)) / length;
    }

    /// <summary>What is filled, each stretch in its region's colour, or all of it in the band's one; of a scale with a point nothing.</summary>
    public static IReadOnlyList<MeterStretch> Value(MeterArch arch, double gap) => arch.Held is not null ? [] : arch.Then > 0
        ? [.. new MeterStretch[] { new(0, arch.Share, arch.Role, true, false), new(arch.Share, Math.Min(1, arch.Share + arch.Then), ColourRole.AccentSecond, arch.Share <= 0, true) }.Where(s => s.To > s.From)]
        : [.. GaugeSegments.Value(arch.Regions, Math.Min(arch.Share, 1), Turned(arch, gap), arch.Role).Select(Of)];

    private static double Turned(MeterArch arch, double gap) => arch.Regions.Count == 0 ? 0 : gap / Math.Max(1, Length(arch)) * GaugeLayout.Sweep;

    private static MeterStretch Of(GaugeSpan span)
        => new((span.From - GaugeLayout.Start) / GaugeLayout.Sweep, (span.To - GaugeLayout.Start) / GaugeLayout.Sweep, span.Role, span.RoundStart, span.RoundEnd);

    /// <summary>The middle line's width, how long a leg is up to its corner, and the corner's radius.</summary>
    private static (double Wide, double Leg, double Radius) Middle(MeterArch arch)
    {
        var wide = arch.Box.Width - arch.Stroke;
        var high = arch.Box.Height - arch.Stroke;
        var r = Math.Max(0, Math.Min(arch.Radius, Math.Min(wide / 2, high)));
        return (wide, high - r, r);
    }

    private static ChartPoint At(MeterArch arch, double along)
    {
        var (wide, leg, r) = Middle(arch);
        var half = arch.Stroke / 2;
        var (left, top, right, foot) = (half, half, half + wide, half + leg + r);
        var corner = Math.PI * r / 2;
        var across = wide - (2 * r);
        if (along <= leg)
        {
            return new(left, foot - along);
        }

        along -= leg;
        if (along < corner)
        {
            var turn = along / r;
            return new(left + r - (r * Math.Cos(turn)), top + r - (r * Math.Sin(turn)));
        }

        along -= corner;
        if (along <= across)
        {
            return new(left + r + along, top);
        }

        along -= across;
        if (along < corner)
        {
            var turn = along / r;
            return new(right - r + (r * Math.Sin(turn)), top + r - (r * Math.Cos(turn)));
        }

        return new(right, Math.Min(foot, top + r + along - corner));
    }
}
