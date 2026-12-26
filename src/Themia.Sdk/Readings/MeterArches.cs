using System.Globalization;
using System.Text;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Cards;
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

    /// <summary>
    /// [S-24203] The outline of <paramref name="of"/> as path data, in the part's own box: both its sides, and round each of its ends or cut straight on a whole pixel of a
    /// display of <paramref name="scale"/> (0: where it is). An outline and not a stroked line: a stroke's round end is a figure of its own, and a pixel was left out where the two met.
    /// </summary>
    public static string Outline(MeterArch arch, MeterStretch of, double scale = 0)
    {
        const int Steps = 24;
        var length = Length(arch);
        var (wide, leg, r) = Middle(arch);
        var (half, corner) = (arch.Stroke / 2, Math.PI * r / 2);
        var (from, to) = (of.RoundStart ? of.From * length : Cut(of.From * length), of.RoundEnd ? of.To * length : Cut(of.To * length));
        List<double> stops =
        [
            from,
            .. new[] { leg, length - leg - corner }.SelectMany(start => Enumerable.Range(0, Steps + 1).Select(i => start + (corner * i / Steps))).Where(s => s > from && s < to),
            to,
        ];
        List<ChartPoint> points = [.. stops.Select(s => At(arch, s, half))];
        if (of.RoundEnd)
        {
            Cap(to, 1);
        }

        points.AddRange(stops.AsEnumerable().Reverse().Select(s => At(arch, s, -half)));
        if (of.RoundStart)
        {
            Cap(from, -1);
        }

        var data = new StringBuilder("F1");
        foreach (var (x, y) in points)
        {
            data.Append(CultureInfo.InvariantCulture, $"{(data.Length == 2 ? 'M' : 'L')}{x:0.####},{y:0.####}");
        }

        return data.Append('z').ToString();

        // Half a circle from the one side to the other, the way the band goes (1) or came from (-1).
        void Cap(double along, int way)
        {
            var (middle, side) = (At(arch, along), At(arch, along, way * half));
            var (x, y) = (side.X - middle.X, side.Y - middle.Y);
            points.AddRange(Enumerable.Range(1, Steps - 1).Select(i => Math.PI * i / Steps)
                .Select(turn => new ChartPoint(middle.X + (x * Math.Cos(turn)) - (y * Math.Sin(turn)), middle.Y + (y * Math.Cos(turn)) + (x * Math.Sin(turn)))));
        }

        double Cut(double along)
        {
            var at = At(arch, along);
            return along <= leg ? along + at.Y - CardPixels.Edge(at.Y, scale)
                : along >= length - leg ? along + CardPixels.Edge(at.Y, scale) - at.Y
                : along >= leg + corner && along <= leg + corner + wide - (2 * r) ? along + CardPixels.Edge(at.X, scale) - at.X
                : along;
        }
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

        var (side, middle) = (arch.Stroke + (2 * MeterPictures.Over), At(arch, at * Length(arch)));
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
    public static IReadOnlyList<MeterStretch> Value(MeterArch arch, double gap)
    {
        if (arch.Held is not null)
        {
            return [];
        }

        if (arch.Then > 0)
        {
            // [S-24201] Of two that hardly begin each is seen.
            var least = BarPiece.Least / Math.Max(3 * BarPiece.Least, Length(arch));
            var whole = Math.Clamp(arch.Share + arch.Then, 2 * least, 1);
            var first = arch.Share > 0 ? Math.Clamp(arch.Share, least, whole - least) : 0;
            return [.. new MeterStretch[] { new(0, first, arch.Role, true, false), new(first, whole, ColourRole.AccentSecond, first <= 0, true) }.Where(s => s.To > s.From)];
        }

        // [S-24201] What is hardly begun is a sliver still.
        var share = arch.Share > 0 ? Math.Clamp(arch.Share, BarPiece.Least / Math.Max(BarPiece.Least, Length(arch)), 1) : 0;
        List<MeterStretch> value = [.. GaugeSegments.Value(arch.Regions, share, Turned(arch, gap), arch.Role).Select(Of)];
        var track = Track(arch, gap);
        if (arch.Straight || value.Count == 0 || value.Count >= track.Count)
        {
            return value;
        }

        // [S-24204] The band's round end stands half its thickness past the value: it stops at the region's end, never over the gap and the region after it.
        var last = value[^1];
        if (last.RoundEnd)
        {
            var (end, one) = (track[value.Count - 1].To, 1 / Length(arch));
            value[^1] = last with { To = Math.Min(last.To, Math.Max(last.From + one, end - (((arch.Stroke / 2) + 0.5) * one))) };
        }

        return value;
    }

    /// <summary>
    /// [S-24200] What is filled in the order a band draws it. Two directions meet on a slant in a corner, where two cut edges let the track through: the second runs a little under
    /// the first.
    /// </summary>
    public static IReadOnlyList<MeterStretch> Drawn(MeterArch arch, double gap)
        => Value(arch, gap) is var value && arch.Then > 0 && value.Count == 2 ? [value[1] with { From = value[1].From - (1 / Length(arch)) }, value[0]] : value;

    /// <summary>
    /// [S-22612] [S-24200] The straight bar as drawn, in its box, all of it cut out of the bar's one shape: its regions, what is filled over them in the one shape a fill
    /// has whatever regions it runs through, and a scale's mark.
    /// </summary>
    public static IReadOnlyList<BarPiece> Pieces(MeterArch arch, double gap)
    {
        var (track, length) = (new GraphBox(0, 0, arch.Box.Width, arch.Box.Height), Length(arch));
        BarPiece Cut(double from, double to, ColourRole role, double strength, double? tip = null)
            => new(BarPiece.Part(track, from, to, arch.Upright), role, strength) { Track = track, Radius = arch.Radius, Upright = arch.Upright, Tip = tip };
        var pieces = new List<BarPiece>();
        foreach (var stretch in Track(arch, gap))
        {
            var from = Math.Round(stretch.From * length);
            pieces.Add(Cut(from, Math.Max(from + 1, Math.Round(stretch.To * length)), stretch.Role ?? ColourRole.Track, stretch.Role is null || stretch.Lit ? 1 : GaugeLayout.SegmentTone));
        }

        var filled = new List<(double From, double To, ColourRole Role)>();
        var round = false;
        foreach (var stretch in Value(arch, gap))
        {
            var from = Math.Max(Math.Round(stretch.From * length), filled.Count > 0 ? filled[^1].To : 0);
            var least = arch.Then > 0 || filled.Count == 0 ? BarPiece.Least : 1;
            from = Math.Max(0, Math.Min(from, length - least));
            filled.Add((from, Math.Min(length, Math.Max(from + least, Math.Round(stretch.To * length))), stretch.Role ?? ColourRole.Accent));
            round = stretch.RoundEnd;
        }

        pieces.AddRange(filled.Select(f => Cut(f.From, f.To, f.Role, 1, round ? filled[^1].To : null)));
        if (Point(arch) is { } mark)
        {
            pieces.Add(new(mark, ColourRole.TextPrimary) { Radius = Math.Min(mark.Width, mark.Height) / 2 });
        }

        return pieces;
    }

    /// <summary>[S-24202] The band on the pixels of a display of <paramref name="scale"/>: both its edges are whole along its legs and its top.</summary>
    public static MeterArch OnPixels(MeterArch arch, double scale)
    {
        ArgumentNullException.ThrowIfNull(arch);
        return arch with { Box = CardPixels.Edges(arch.Box, scale), Stroke = Math.Max(CardPixels.Edge(1, scale), CardPixels.Edge(arch.Stroke, scale)) };
    }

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

    private static ChartPoint At(MeterArch arch, double along, double outward = 0)
    {
        var (wide, leg, r) = Middle(arch);
        var half = arch.Stroke / 2;
        var (left, top, right, foot) = (half, half, half + wide, half + leg + r);
        var corner = Math.PI * r / 2;
        var across = wide - (2 * r);
        if (along <= leg)
        {
            return new(left - outward, foot - along);
        }

        along -= leg;
        if (along < corner)
        {
            var turn = along / r;
            return new(left + r - ((r + outward) * Math.Cos(turn)), top + r - ((r + outward) * Math.Sin(turn)));
        }

        along -= corner;
        if (along <= across)
        {
            return new(left + r + along, top - outward);
        }

        along -= across;
        if (along < corner)
        {
            var turn = along / r;
            return new(right - r + ((r + outward) * Math.Sin(turn)), top + r - ((r + outward) * Math.Cos(turn)));
        }

        return new(right + outward, Math.Min(foot, top + r + along - corner));
    }
}
