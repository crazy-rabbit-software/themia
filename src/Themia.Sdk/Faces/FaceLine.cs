using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-21472] A piece of a face's line: what it says, on which step, in which role.</summary>
public readonly record struct FaceRun(string Text, TypeStep Step, ColourRole Role = ColourRole.TextPrimary);

/// <summary>[S-21472] Where a line stands in the room it is given.</summary>
public enum FacePlace
{
    Start,
    Middle,
    End,
}

/// <summary>
/// [S-21472] A line of a face as it is drawn: its runs on one baseline in a room of whole DIPs from the card's top left. <paramref name="Y"/>
/// and <paramref name="Height"/> are the line's own box, for figures their digits alone (from cap to baseline), so a large number
/// stands by what is seen of it and not by its line's leading. <paramref name="Held"/>: the width of the widest text it ever shows.
/// </summary>
public sealed record FaceLine(string Part, IReadOnlyList<FaceRun> Runs, double X, double Y, double Width, double Height, FacePlace Place, double Held, bool Figure)
{
    /// <summary>The step whose line the text is set in: its tallest run's.</summary>
    public TypeStep Step => Runs.MaxBy(r => r.Step.FontSize).Step;

    /// <summary>The top of the text's own block, for a view to stand it at.</summary>
    public double TextTop => Figure ? Math.Round(Y + Height - (LineInk.FaceBaseline * Step.LineHeight)) : Y;

    /// <summary>Whether it reads and stands as <paramref name="other"/> does.</summary>
    public bool Same(FaceLine? other)
        => other is not null && Part == other.Part && (X, Y, Width, Height, Place, Figure) == (other.X, other.Y, other.Width, other.Height, other.Place, other.Figure) && Runs.SequenceEqual(other.Runs);
}

/// <summary>[S-21472] A line before it has its place: its runs, the gap over it and the width it is held to.</summary>
public sealed record FaceItem(string Part, IReadOnlyList<FaceRun> Runs, double Held, double Gap = 0, bool Figure = false)
{
    /// <summary>Its box's height: figures their digits, words their line.</summary>
    public double Height => Figure ? FaceRules.Cap(Runs.MaxBy(r => r.Step.FontSize).Step) : Runs.Max(r => r.Step.LineHeight);
}

/// <summary>[S-21472] What the clock's and the date's faces share: the steps a figure may take, the room a card leaves, and a column of lines placed in it.</summary>
public static class FaceRules
{
    /// <summary>The steps of a face's figures, the largest first: a face takes one of them and never a size between.</summary>
    public static IReadOnlyList<TypeStep> Figures => [FamilyType.Hero136, FamilyType.Hero96, FamilyType.Hero68, FamilyType.Big40, FamilyType.Big28, FamilyType.Title];

    /// <summary>A small text in the strong weight: the figures of the least cards.</summary>
    public static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    /// <summary>The height of a step's digits.</summary>
    public static double Cap(TypeStep step) => Math.Round(LineInk.FaceCap * step.FontSize);

    /// <summary>Where a text on <paramref name="step"/> begins for its digits to stand in the middle of <paramref name="height"/>.</summary>
    public static double FigureTop(TypeStep step, double height) => Math.Round((height / 2) + (Cap(step) / 2) - (LineInk.FaceBaseline * step.LineHeight));

    /// <summary>The room a side of a face keeps: none on a Transparent ground, the family's inset from 100 wide, 4 in a small card; between, the sides grow and the room does not shrink.</summary>
    public static double SideOf(double width, bool bare) => bare ? 0 : Grow(width, Narrow, FamilySpace.S1);

    /// <summary>The room over and under a face: none on a Transparent ground, the family's inset from 90 high, 8 in a low card, growing between as the sides do.</summary>
    public static double FootOf(double height, bool bare) => bare ? 0 : Grow(height, Low, FamilySpace.S2);

    /// <summary>The room a line of the smallest text keeps at its ends: clear of the card's corners once it is wide enough, one or two before.</summary>
    public static double StripSide(double width, bool bare) => bare ? 0 : width < 40 ? Math.Clamp(Math.Floor((width - 20) / 2), 0, FamilySpace.S1 / 2) : Math.Clamp(Math.Floor((width - 78) / 2), 1, FamilyShape.Radius + 1);

    private static double Grow(double length, double full, double least)
        => Math.Clamp(Math.Floor((length - (full - (2 * FamilySpace.Inset))) / 2), least, FamilySpace.Inset);

    /// <summary>A card from here up keeps the inset at its sides.</summary>
    public const double Narrow = 100;

    /// <summary>A card from here up keeps the inset over and under.</summary>
    public const double Low = 90;

    /// <summary>A card lower than this holds one line of its smallest text.</summary>
    public const double Strip = 30;

    /// <summary>A card lower than this holds one line.</summary>
    public const double OneLine = 50;

    /// <summary>A card from here up sets its words in Body, a lower one in Caption.</summary>
    public const double Tall = 130;

    /// <summary>The width of <paramref name="runs"/> together.</summary>
    public static double Wide(IReadOnlyList<FaceRun> runs, Func<string, TypeStep, double> measure)
    {
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(measure);
        var wide = 0.0;
        foreach (var run in runs)
        {
            wide += measure(run.Text, run.Step);
        }

        return wide;
    }

    /// <summary>The height of <paramref name="items"/> one under the other, the first's gap not counted.</summary>
    public static double Height(IReadOnlyList<FaceItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var height = 0.0;
        for (var i = 0; i < items.Count; i++)
        {
            height += items[i].Height + (i > 0 ? items[i].Gap : 0);
        }

        return height;
    }

    /// <summary><paramref name="items"/> one under the other from <paramref name="x"/>, <paramref name="room"/> wide, the block in the middle of <paramref name="height"/>.</summary>
    public static List<FaceLine> Column(IReadOnlyList<FaceItem> items, double x, double room, double height, FacePlace place, double top = 0)
    {
        ArgumentNullException.ThrowIfNull(items);
        var y = top + Math.Round((height - Height(items)) / 2);
        var lines = new List<FaceLine>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            y += i > 0 ? items[i].Gap : 0;
            lines.Add(new FaceLine(items[i].Part, items[i].Runs, x, y, room, items[i].Height, place, items[i].Held, items[i].Figure));
            y += items[i].Height;
        }

        return lines;
    }

    /// <summary>
    /// One row: what stands at its start (its lines laid from <paramref name="x"/>) and what follows it a gap on, the two one block in the room, so a wide card's
    /// bare room is round the row and never in its middle.
    /// </summary>
    public static List<FaceLine> Row(IReadOnlyList<FaceLine> start, FaceItem end, double x, double room, double height, FacePlace place)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(end);
        var first = start.Max(l => l.X + Math.Ceiling(l.Held)) - x;
        var last = Math.Ceiling(end.Held);
        var gap = Math.Clamp(Math.Floor(room - first - last), 0, FamilySpace.S4);
        var begin = Begin(x, room, first + gap + last, place);
        return
        [
            .. start.Select(l => l with { X = l.X - x + begin, Width = Math.Ceiling(l.Held), Place = FacePlace.Start }),
            .. Column([end], begin + first + gap, last, height, FacePlace.Start),
        ];
    }

    /// <summary>Where a block <paramref name="wide"/> across begins in <paramref name="room"/> from <paramref name="x"/>.</summary>
    public static double Begin(double x, double room, double wide, FacePlace place) => x + place switch
    {
        FacePlace.Start => 0,
        FacePlace.End => Math.Max(0, Math.Floor(room - wide)),
        _ => Math.Max(0, Math.Floor((room - wide) / 2)),
    };
}
