using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Timers;

/// <summary>[S-21514] A section of the bar, or a column of its chart.</summary>
/// <param name="Length">Its share of the bar's length; of a column nothing, they are all as wide.</param>
/// <param name="Filled">How much of it is filled, from its start or from the foot, 0..1.</param>
public readonly record struct TimeBlock(double Length, double Filled)
{
    /// <summary>What it is filled in.</summary>
    public ColourRole Role { get; init; } = ColourRole.Accent;

    /// <summary>How strong: what is past or not next is faded.</summary>
    public double Strength { get; init; } = 1;

    /// <summary>What is not filled, and how strong that is.</summary>
    public ColourRole Ground { get; init; } = ColourRole.Track;

    public double GroundStrength { get; init; } = 1;
}

/// <summary>[S-21514] What a timer's name under its section says: a day.</summary>
public readonly record struct TimeLabel(string Text, bool Strong = false);

/// <summary>
/// [S-21514] What fills a timer's body: the system widgets' one thick bar, whole or in sections; or a chart of <see cref="Columns"/> equal columns from
/// the foot. Nothing is written on it: its labels stand under it.
/// </summary>
/// <param name="Blocks">Its sections, or its columns, in order.</param>
public sealed record TimeBar(IReadOnlyList<TimeBlock> Blocks)
{
    /// <summary>The columns a chart has room for, the blocks from the first on; 0: it is a bar.</summary>
    public int Columns { get; init; }

    /// <summary>A name a section in wordings, the longest first: the first whose names all stay apart.</summary>
    public IReadOnlyList<IReadOnlyList<TimeLabel>> Labels { get; init; } = [];

    /// <summary>[S-1113] Whether it runs the way the language is written: named sections stand over their names. A stretch of time runs left to right in every language.</summary>
    public bool RunsWithText => Labels.Count > 0;

    /// <summary>One bar filled to <paramref name="share"/>.</summary>
    public static TimeBar Of(double share) => new([new TimeBlock(1, double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0)]);
}

/// <summary>[S-21514] A timer's bar laid in its box, in whole DIPs. Pure.</summary>
public static class TimeBars
{
    /// <summary>Between two sections, and between two columns of a wide chart.</summary>
    public const double Gap = FamilyShape.Stroke, WideGap = 3;

    /// <summary>From this wide on the columns stand further apart.</summary>
    private const double Wide = 176;

    /// <summary>The least a column that has begun is high.</summary>
    private const double Begun = 2;

    /// <summary>The stretches of <paramref name="bar"/> in a box <paramref name="width"/> by <paramref name="height"/>, from its top left.</summary>
    public static IReadOnlyList<BarPiece> Pieces(TimeBar bar, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(bar);
        (width, height) = (Math.Floor(width), Math.Floor(height));
        return width < 1 || height < 1 || bar.Blocks.Count == 0 ? [] : bar.Columns > 0 ? Chart(bar, width, height) : Sections(bar.Blocks, width, height);
    }

    /// <summary>Each section's start and end over <paramref name="width"/>; none is shorter than a DIP.</summary>
    public static IReadOnlyList<(double From, double To)> Spans(IReadOnlyList<TimeBlock> blocks, double width)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        var whole = blocks.Sum(b => Math.Max(0, b.Length));
        var room = Math.Max(0, width - (Gap * (blocks.Count - 1)));
        var spans = new (double, double)[blocks.Count];
        var (at, before) = (0.0, 0.0);
        for (var i = 0; i < blocks.Count; i++)
        {
            before += whole > 0 ? Math.Max(0, blocks[i].Length) / whole : 1.0 / blocks.Count;
            var end = Math.Min(width, Math.Max(at + 1, Math.Round(room * before) + (Gap * i)));
            spans[i] = (Math.Min(at, width), end);
            at = end + Gap;
        }

        return spans;
    }

    /// <summary>Every stretch is cut out of the bar's one shape, so its corners are the bar's own ([S-24200]).</summary>
    private static List<BarPiece> Sections(IReadOnlyList<TimeBlock> blocks, double width, double height)
    {
        // The bar style's own corners ([S-22612]).
        var (track, radius) = (new GraphBox(0, 0, width, height), Math.Min(height / 2, FamilySpace.S3));
        BarPiece Cut(double from, double to, ColourRole role, double strength) => new(BarPiece.Part(track, from, to), role, strength) { Track = track, Radius = radius };
        var pieces = new List<BarPiece>();
        var spans = Spans(blocks, width);
        for (var i = 0; i < blocks.Count; i++)
        {
            var (block, (from, to)) = (blocks[i], spans[i]);
            if (to <= from)
            {
                continue;
            }

            var filled = Math.Round(BarPiece.Reach(to - from, block.Filled));
            if (blocks.Count == 1)
            {
                // One bar: the track whole, and over it what is filled, round at its end too, as the bar style draws it.
                pieces.Add(Cut(from, to, block.Ground, block.GroundStrength));
                if (filled > 0)
                {
                    pieces.Add(BarPiece.Filled(track, radius, 0, filled, block.Role, block.Strength));
                }

                continue;
            }

            if (filled > 0)
            {
                pieces.Add(Cut(from, from + filled, block.Role, block.Strength));
            }

            if (from + filled < to)
            {
                pieces.Add(Cut(from + filled, to, block.Ground, block.GroundStrength));
            }
        }

        return pieces;
    }

    private static List<BarPiece> Chart(TimeBar bar, double width, double height)
    {
        var gap = width < Wide ? Gap : WideGap;
        var pitch = (width + gap) / bar.Columns;
        var pieces = new List<BarPiece>();
        for (var i = 0; i < Math.Min(bar.Blocks.Count, bar.Columns); i++)
        {
            var block = bar.Blocks[i];
            var (from, to) = (Math.Round(i * pitch), Math.Round(((i + 1) * pitch) - gap));
            var tall = block.Filled > 0 ? Math.Max(Math.Min(Begun, height), Math.Round(height * Math.Min(1, block.Filled))) : 0;
            if (tall > 0)
            {
                pieces.Add(new(new(from, height - tall, Math.Max(1, to - from), tall), block.Role, block.Strength));
            }
        }

        return pieces;
    }
}
