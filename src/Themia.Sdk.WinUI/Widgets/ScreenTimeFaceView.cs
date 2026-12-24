using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21144] A laid-out screen-time face (<see cref="ScreenTimeFace"/>) drawn: every part in the box the rule gave it and nowhere
/// else, from the family's type, colours and icon. It decides nothing.
/// </summary>
public sealed partial class ScreenTimeFaceView : Canvas
{
    private ScreenTimeFace? _face;

    /// <summary>Draw <paramref name="face"/>; the same again draws nothing.</summary>
    public void Show(ScreenTimeFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        if (face.Same(_face))
        {
            return;
        }

        _face = face;
        Children.Clear();
        foreach (var chart in face.Charts)
        {
            Children.Add(Bars(face, chart));
        }

        foreach (var fill in face.Fills.Where(f => !face.Charts.Any(c => Within(c, f.Box))))
        {
            Children.Add(At(Fill(fill), fill.Box));
        }

        foreach (var line in face.Lines)
        {
            Children.Add(At(Draw(line), new DipRect(line.X, line.Y, line.Length, line.Thickness)));
        }

        foreach (var icon in face.Icons)
        {
            Children.Add(At(Icon(icon.Path, icon.Box.Width), icon.Box));
        }

        foreach (var glyph in face.Glyphs)
        {
            Children.Add(At(Family.Glyph(glyph.Glyph, glyph.Box.Width, ColourRole.TextSecondary), glyph.Box));
        }

        foreach (var text in face.Texts)
        {
            Children.Add(At(Words(text), text.Box));
        }
    }

    /// <summary>[S-2272] An app's icon <paramref name="side"/> square over the program glyph, which stands until the icon is extracted, or for good without one.</summary>
    public static FrameworkElement Icon(string? path, double side)
    {
        var fallback = Family.Glyph(Glyphs.Program, side, ColourRole.TextSecondary);
        if (path is not { Length: > 0 })
        {
            return fallback;
        }

        var holder = new Grid { Width = side, Height = side };
        var icon = new AppIconLead(fallback, () => holder, () => (int)Math.Ceiling(side * Math.Max(1, holder.XamlRoot?.RasterizationScale ?? 2)));
        icon.Image.Width = side;
        icon.Image.Height = side;
        holder.Children.Add(fallback);
        holder.Children.Add(icon.Image);
        holder.ActualThemeChanged += (_, _) => icon.ThemeChanged();
        icon.Show(path);
        return holder;
    }

    /// <summary>[S-6754] A chart's bars in one part of their own, marked as the widget's plot.</summary>
    private static Canvas Bars(ScreenTimeFace face, DipRect chart)
    {
        var plot = new Canvas { IsHitTestVisible = false };
        foreach (var fill in face.Fills.Where(f => Within(chart, f.Box)))
        {
            plot.Children.Add(At(Fill(fill), fill.Box with { X = fill.Box.X - chart.X, Y = fill.Box.Y - chart.Y }));
        }

        PlotMark.Mark(plot);
        return At(plot, chart);
    }

    private static bool Within(DipRect outer, DipRect inner)
        => inner.X >= outer.X && inner.Y >= outer.Y && inner.X + inner.Width <= outer.X + outer.Width && inner.Y + inner.Height <= outer.Y + outer.Height;

    private static Border Fill(FaceFill fill) => new()
    {
        Background = Family.Brush(fill.Role),
        Opacity = fill.Opacity,
        CornerRadius = new CornerRadius(fill.Radius),
        IsHitTestVisible = false,
    };

    private static Line Draw(FaceStroke line)
    {
        var middle = line.Thickness / 2;
        var drawn = new Line { X1 = 0, X2 = line.Length, Y1 = middle, Y2 = middle, StrokeThickness = line.Thickness, Stroke = Family.Brush(ColourRole.TextSecondary), IsHitTestVisible = false };
        if (line.Dashed)
        {
            drawn.StrokeDashArray = [FamilySpace.S1 / line.Thickness, FamilySpace.S1 / line.Thickness];
        }

        return drawn;
    }

    private static TextBlock Words(FaceText text)
    {
        var block = Family.Text(text.Step, text.Role, text.Words);
        Family.Figures(block);
        block.IsHitTestVisible = false;
        block.TextAlignment = text.Align switch
        {
            FaceTextAlign.Centre => TextAlignment.Center,
            FaceTextAlign.End => TextAlignment.Right,
            _ => TextAlignment.Left,
        };
        if (text.Lines > 1)
        {
            block.TextWrapping = TextWrapping.Wrap;
            block.MaxLines = text.Lines;
        }

        return block;
    }

    private static T At<T>(T part, DipRect box)
        where T : FrameworkElement
    {
        SetLeft(part, box.X);
        SetTop(part, box.Y);
        part.Width = box.Width;
        part.Height = box.Height;
        return part;
    }
}

/// <summary>[S-21144] How wide words are as the family draws them, figures all of one width; kept while the type stays the same.</summary>
public sealed class FaceRuler
{
    /// <summary>The most widths kept.</summary>
    private const int Most = 256;

    private readonly TextBlock _text = Family.Text(FamilyType.Caption);
    private readonly Dictionary<(string Words, TypeStep Step), double> _widths = [];
    private object? _type;

    public FaceRuler() => Family.Figures(_text);

    public double Wide(string words, TypeStep step)
    {
        if (!ReferenceEquals(_type, FamilyLook.Type) || _widths.Count >= Most)
        {
            _type = FamilyLook.Type;
            _widths.Clear();
        }

        if (_widths.TryGetValue((words, step), out var known))
        {
            return known;
        }

        Family.Step(_text, step);
        _text.Text = words;
        _text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return _widths[(words, step)] = _text.DesiredSize.Width;
    }
}

/// <summary>
/// [S-21145] The title bar's end of a screen-time widget: words, or an app's icon and name, then the day's two steps
/// (<see cref="ScreenTimeDayNav"/>).
/// </summary>
public sealed class ScreenTimeBarTrail
{
    private readonly ScreenTimeDayNav _nav;
    private readonly TextBlock _words = ToolLine.Note(string.Empty);
    private readonly StackPanel _app = new() { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1 };
    private readonly Border _back;
    private readonly Border _forward;
    private (string? Words, string? Name, string? Path, bool App) _shown;

    public ScreenTimeBarTrail(ScreenTimeDayNav nav)
    {
        ArgumentNullException.ThrowIfNull(nav);
        _nav = nav;
        Parts.ButtonsPaired = true;
        Family.Figures(_words);
        _words.VerticalAlignment = VerticalAlignment.Center;
        _app.VerticalAlignment = VerticalAlignment.Center;
        Parts.Add(LinePartKind.Label, _app);
        Parts.Add(LinePartKind.Label, _words);
        _back = Parts.Add(LinePartKind.Button, Step(Glyphs.ChevronLeft, forward: false));
        _forward = Parts.Add(LinePartKind.Button, Step(Glyphs.ChevronRight, forward: true));
        Parts.Want(_app, false);
        Retext();
    }

    /// <summary>The parts, for the title bar.</summary>
    public LineParts Parts { get; } = new();

    /// <summary>The steps' names in the language now current.</summary>
    public void Retext()
    {
        ToolLine.Retip(_back, Str.Screentime_PrevDay.Text());
        ToolLine.Retip(_forward, Str.Screentime_NextDay.Text());
    }

    /// <summary>Say <paramref name="words"/>, or show the app whose icon is <paramref name="path"/>'s, with its <paramref name="name"/> where it has room.</summary>
    public void Show(string? words, bool app, string? name, string? path, bool steps)
    {
        if (_shown != (words, name, path, app))
        {
            _shown = (words, name, path, app);
            _words.Text = words ?? string.Empty;
            _app.Children.Clear();
            if (app)
            {
                _app.Children.Add(ScreenTimeFaceView.Icon(path, FamilyShape.Icon));
                if (name is not null)
                {
                    _app.Children.Add(ToolLine.Note(name));
                }
            }
        }

        Parts.Want(_app, app);
        Parts.Want(_words, !app && words is { Length: > 0 });
        Parts.Want(_back, steps);
        Parts.Want(_forward, steps);
        ToolLine.SetEnabled(_back, _nav.CanBack, ColourRole.TextSecondary);
        ToolLine.SetEnabled(_forward, _nav.Pinned is not null, ColourRole.TextSecondary);
    }

    private Border Step(string glyph, bool forward) => ToolLine.Button(glyph, string.Empty, () => _nav.StepKey(forward));
}

/// <summary>[S-21162] One app's item: its laid-out face over the item layer's fill, with the design's divider over it where it follows another.</summary>
public sealed partial class ScreenTimeItemRow : Grid, IRuledRow
{
    private readonly ScreenTimeFaceView _face = new();
    private Rectangle? _line;
    private (bool Follows, double Text) _rule;

    public ScreenTimeItemRow(string app)
    {
        App = app;
        Children.Add(_face);
        ItemMark.Mark(this);
        RowRule.Track(this);
    }

    /// <summary>The app this item is.</summary>
    public string App { get; }

    /// <summary>Draw <paramref name="face"/>. <paramref name="follows"/>: an item stands right over this one; <paramref name="text"/>: where the text starts.</summary>
    public void Show(ScreenTimeFace face, bool follows, double text)
    {
        _face.Show(face);
        _rule = (follows, text);
        ((IRuledRow)this).Rule();
    }

    void IRuledRow.Rule() => RowRule.Draw(this, ref _line, _rule.Follows, _rule.Text);
}
