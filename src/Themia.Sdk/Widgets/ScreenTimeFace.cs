using Themia.Core.Geometry;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>How wide words are on a type step: the view measures them as it will draw them, a test estimates them.</summary>
public delegate double FaceMeasure(string words, TypeStep step);

/// <summary>[S-21144] What a part of a screen-time face says: a larger card never says less than a smaller one.</summary>
public enum FaceSay
{
    /// <summary>What the widget is about: "Screen time", or the app it follows.</summary>
    Subject,

    /// <summary>The day or the days it reads.</summary>
    Period,

    /// <summary>The time itself.</summary>
    Figure,

    /// <summary>What is usual for such a day, or a window's average day.</summary>
    Compare,

    /// <summary>The sum of the seven days shown.</summary>
    Sum,

    /// <summary>The days before those shown.</summary>
    Before,

    /// <summary>An app's share of the day.</summary>
    Share,

    /// <summary>The days as bars.</summary>
    Days,

    /// <summary>The last 30 days as bars.</summary>
    Month,

    /// <summary>An app and its time.</summary>
    App,

    /// <summary>A part of a chart that names what stands beside it: a day, a time over a bar.</summary>
    Label,

    /// <summary>Why there is nothing to show.</summary>
    Reason,
}

/// <summary>Where words stand in their box.</summary>
public enum FaceTextAlign
{
    Start,
    Centre,
    End,
}

/// <summary>Words on a type step in their box. <paramref name="Lines"/>: how many they may take; words wider than their box end in an ellipsis.</summary>
public sealed record FaceText(FaceSay Says, string Words, TypeStep Step, ColourRole Role, DipRect Box, FaceTextAlign Align = FaceTextAlign.Start, int Lines = 1);

/// <summary>An app's own icon.</summary>
public sealed record FaceIcon(string App, string? Path, DipRect Box);

/// <summary>A glyph in its box, where no words have the room.</summary>
public sealed record FaceGlyph(string Glyph, DipRect Box);

/// <summary>A filled box: a day's bar, a track and what is filled of it.</summary>
public sealed record FaceFill(FaceSay Says, DipRect Box, ColourRole Role, double Opacity, double Radius);

/// <summary>A level line across bars, dashed or not.</summary>
public sealed record FaceStroke(double X, double Y, double Length, double Thickness, bool Dashed);

/// <summary>
/// [S-21144] One screen-time face laid out: every part with its box in whole DIP of the card, decided without drawing it, so the
/// view only draws what stands here.
/// </summary>
public sealed record ScreenTimeFace(IReadOnlyList<FaceText> Texts, IReadOnlyList<FaceIcon> Icons, IReadOnlyList<FaceFill> Fills, IReadOnlyList<FaceStroke> Lines, IReadOnlyList<DipRect> Charts)
{
    public static ScreenTimeFace Empty { get; } = new([], [], [], [], []);

    /// <summary>What the widget is, where its figure has no room.</summary>
    public IReadOnlyList<FaceGlyph> Glyphs { get; init; } = [];

    /// <summary>Whether <paramref name="other"/> draws the same.</summary>
    public bool Same(ScreenTimeFace? other)
        => other is not null && Texts.SequenceEqual(other.Texts) && Icons.SequenceEqual(other.Icons) && Fills.SequenceEqual(other.Fills)
            && Lines.SequenceEqual(other.Lines) && Charts.SequenceEqual(other.Charts) && Glyphs.SequenceEqual(other.Glyphs);
}

/// <summary>Lays a face part by part: every box in whole DIP, every width as measured.</summary>
public sealed class FaceDraw(FaceMeasure measure)
{
    private readonly List<FaceText> _texts = [];
    private readonly List<FaceIcon> _icons = [];
    private readonly List<FaceFill> _fills = [];
    private readonly List<FaceStroke> _lines = [];
    private readonly List<DipRect> _charts = [];
    private readonly List<FaceGlyph> _glyphs = [];

    public ScreenTimeFace Done() => new(_texts, _icons, _fills, _lines, _charts) { Glyphs = _glyphs };

    /// <summary>The width <paramref name="words"/> take, in whole DIP.</summary>
    public double Wide(string words, TypeStep step) => words.Length == 0 ? 0 : Math.Ceiling(measure(words, step));

    /// <summary>The first of <paramref name="forms"/> that fits <paramref name="room"/>; null where none does.</summary>
    public string? Fit(IEnumerable<string?> forms, TypeStep step, double room)
    {
        ArgumentNullException.ThrowIfNull(forms);
        return forms.FirstOrDefault(f => !string.IsNullOrEmpty(f) && Wide(f, step) <= room);
    }

    /// <summary>Words from <paramref name="x"/>, cut at <paramref name="most"/>; returns the width they take.</summary>
    public double Left(FaceSay says, string? words, TypeStep step, ColourRole role, double x, double y, double most = double.PositiveInfinity)
        => Put(says, words, step, role, x, y, most, FaceTextAlign.Start);

    /// <summary>Words that end at <paramref name="right"/>; returns the width they take.</summary>
    public double Right(FaceSay says, string? words, TypeStep step, ColourRole role, double right, double y)
        => string.IsNullOrEmpty(words) ? 0 : Put(says, words, step, role, right - Wide(words, step), y, double.PositiveInfinity, FaceTextAlign.End);

    /// <summary>Words centred on <paramref name="middle"/>, kept between <paramref name="from"/> and <paramref name="to"/>.</summary>
    public double Centre(FaceSay says, string? words, TypeStep step, ColourRole role, double middle, double y, double from, double to)
    {
        if (string.IsNullOrEmpty(words))
        {
            return 0;
        }

        var wide = Math.Min(Wide(words, step), Math.Floor(to - from));
        return Put(says, words, step, role, Math.Max(from, Math.Min(to - wide, middle - (wide / 2))), y, wide, FaceTextAlign.Centre);
    }

    /// <summary>Words centred in a box <paramref name="width"/> wide, all of it theirs: the drawn width may round up without cutting them.</summary>
    public void Whole(FaceSay says, string words, TypeStep step, ColourRole role, double y, double width)
        => _texts.Add(new FaceText(says, words, step, role, new DipRect(0, Math.Round(y), width, Math.Round(step.LineHeight)), FaceTextAlign.Centre));

    public void Glyph(string glyph, double x, double y, double side) => _glyphs.Add(new FaceGlyph(glyph, new DipRect(x, y, side, side)));

    /// <summary>Words on up to <paramref name="lines"/> lines in <paramref name="width"/>.</summary>
    public void Block(FaceSay says, string words, TypeStep step, ColourRole role, double x, double y, double width, int lines)
    {
        var taken = Math.Clamp((int)Math.Ceiling(Wide(words, step) / Math.Max(1, width)), 1, lines);

        // Words break at a space, not where the width ends: one line more than the letters alone take.
        var tall = Math.Min(lines, taken > 1 ? taken + 1 : 1);
        _texts.Add(new FaceText(says, words, step, role, new DipRect(Math.Round(x), Math.Round(y), Math.Floor(width), Math.Round(tall * step.LineHeight)), FaceTextAlign.Start, tall));
    }

    public void Icon(string app, string? path, double x, double y, double side = FamilyShape.Icon) => _icons.Add(new FaceIcon(app, path, new DipRect(Math.Round(x), Math.Round(y), side, side)));

    public void Fill(FaceSay says, double x, double y, double width, double height, ColourRole role, double opacity, double radius)
    {
        if (width > 0 && height > 0)
        {
            _fills.Add(new FaceFill(says, new DipRect(x, y, width, height), role, opacity, Math.Min(radius, Math.Min(width, height) / 2)));
        }
    }

    public void Line(double x, double y, double length, double thickness, bool dashed)
    {
        if (length > 0)
        {
            _lines.Add(new FaceStroke(x, y, length, thickness, dashed));
        }
    }

    public void Chart(DipRect box) => _charts.Add(box);

    private double Put(FaceSay says, string? words, TypeStep step, ColourRole role, double x, double y, double most, FaceTextAlign align)
    {
        if (string.IsNullOrEmpty(words) || most <= 0)
        {
            return 0;
        }

        var wide = Math.Min(Wide(words, step), Math.Floor(most));
        _texts.Add(new FaceText(says, words, step, role, new DipRect(Math.Round(x), Math.Round(y), wide, Math.Round(step.LineHeight)), align));
        return wide;
    }
}
