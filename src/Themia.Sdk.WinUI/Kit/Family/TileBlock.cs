using Themia.Core.Localization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6715] [S-11882] The Tile block, a one-readout widget's whole body: the glyph centred on the step
/// its box holds (<see cref="ButtonForms.Face"/>), its label 8 under it and its state line under that, the
/// words growing with the glyph (Body and Caption, Title and Body past 68). On, <see cref="TileLook.Tile"/> fills the whole tile with the accent and
/// draws on it in the on-accent roles; <see cref="TileLook.Round"/> puts the glyph in a circle (the
/// accent when on). Not on, the
/// tile (or the circle) is the item layer's ([S-6513]). Missing on this PC, every part is the disabled
/// role ([S-1940]).
/// <para>
/// [S-14201] The face (the glyph or its circle or ring, the label and the state line) stands centred on its ink, not its
/// box (<see cref="ReadingFit"/>: the glyph's room in its em box, the last line's room under its baseline or descender), so
/// the bands over and under it are alike (owner, 2026-11-19: "Centred is fine"). [S-14306] It is one block that scales up
/// as one (WR-7: "A reading and its caption stay together and scale up") until its ink fills the tile's height or the
/// width stops it, then stands centred on the other axis: the tile exemption relaxes only the bands over and under it
/// being alike, never its reach ("nothing else of WR-1..WR-4 is relaxed"). Its words wrap at the inset's width as
/// planned; the block is as wide as its widest part.
/// </para>
/// <para>
/// [S-6736] It only draws: its owner keeps the whole tile as the hit target and tells it the
/// pointer's state (<see cref="Face"/>): the item layer's hover and press, or over the accent the
/// subtle fills laid on it. A ringed tile (a power button's) draws its arm ring (<see cref="Ring"/>, the Chart's ring,
/// drained on the compositor) round the glyph, past the mark's box (<see cref="TileRules.RingAround"/>, [S-15740]); while it
/// shows it is the face's ink, so the armed face stands centred too.
/// </para>
/// </summary>
public sealed partial class TileBlock : Grid
{
    private readonly Border _overlay = new() { IsHitTestVisible = false };
    private readonly StackPanel _stack;

    /// <summary>[S-20705] The name and the state line, under the glyph or beside it.</summary>
    private readonly StackPanel _words;

    /// <summary>[S-14201] [S-14306] The face centred on its ink in the tile's inset, scaled up as one to fill it.</summary>
    private readonly ReadingFit _fit = new() { Margin = default };

    /// <summary>[S-17153] The planned words' box, handed to the fit whole (its ink the box), so tiles of one size scale alike.</summary>
    private readonly PlannedFace _plannedFace = new();
    private readonly Grid _mark;
    private readonly Border _circle;
    private readonly Border _circleOverlay = new() { IsHitTestVisible = false };
    private readonly FontIcon _glyph;

    /// <summary>[S-15740] The arm ring's box round the glyph, past the mark's on every side.</summary>
    private readonly RingRoom _ringRoom;

    /// <summary>
    /// [S-15764] The words' planned width (the widest of what the tile may say: its name and every sentence of its state line)
    /// and the state line's planned lines: the block keeps that box in every state, so a change of state (armed, failed,
    /// refused) never rescales or moves it (WR-12) and a longer sentence wraps or is cut within it. 0: the words' own.
    /// </summary>
    private double _planWidth;
    private int _stateLines = 1;

    /// <summary>[S-20705] The glyph's box and the glyph in it where a button's face gives them, else 0: the step's own.</summary>
    private double _mark0;
    private double _glyph0;
    private bool _beside;
    private int _nameLines = 1;
    private bool _strip;
    private readonly TextBlock _label;
    private readonly TextBlock _state;
    private readonly bool _ringed;
    private TileLook _look;
    private TileState _tone;
    private ItemState _face = ItemState.Rest;
    private TypeStep _step = FamilyType.Big28;
    private bool _planLabel = true;
    private bool _planState = true;

    /// <param name="look">The tile's look.</param>
    /// <param name="ringed">[S-6736] Whether the glyph stands inside a ring (a power button's arm ring).</param>
    public TileBlock(TileLook look = TileLook.Tile, bool ringed = false)
    {
        _look = look;
        _ringed = ringed;
        _glyph = Family.Glyph(string.Empty, _step.FontSize, ColourRole.TextPrimary);
        _glyph.HorizontalAlignment = HorizontalAlignment.Center;
        _glyph.VerticalAlignment = VerticalAlignment.Center;
        _circle = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = _circleOverlay };
        Ring = new ChartRing { Visibility = Visibility.Collapsed };
        Ring.Role(ColourRole.Critical);
        _ringRoom = new RingRoom { Children = { Ring } };

        // [S-15740] The ring showing (armed) or going is a change of the face's ink: laid out again.
        Ring.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => Apply());
        _mark = new Grid { HorizontalAlignment = HorizontalAlignment.Center, Children = { _circle, _glyph, _ringRoom } };

        _label = Family.Text(FamilyType.Body, ColourRole.TextPrimary);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _state = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
        _state.HorizontalAlignment = HorizontalAlignment.Center;

        // [S-15710] A state line longer than the tile's inset (an icon's why) is cut with its ellipsis, never past the edge.
        _state.TextTrimming = TextTrimming.CharacterEllipsis;
        _words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _label, _state } };
        _stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _mark, _words } };

        _plannedFace.Children.Add(_stack);
        _fit.Parts.Add(_plannedFace);
        Children.Add(_overlay);
        Children.Add(_fit);
        CornerRadius = Family.Radius;
        _overlay.CornerRadius = Family.Radius;
        Apply();
    }

    /// <summary>
    /// [S-17153] [S-20705] What a button's face is planned on: the widest name a quick setting or a power button has in this
    /// language, so every button of one size draws its glyph and name alike and at one place, none wrapped; and its why line
    /// (<paramref name="why"/>), on one line and on the lines it takes under the glyph in an inset <paramref name="inner"/> wide.
    /// </summary>
    public static ButtonWords Words(string why, double inner)
    {
        var name = WidestName();
        if (string.IsNullOrEmpty(why))
        {
            return new ButtonWords(name) { NameLines = _widest!.Value.Lines };
        }

        var (lines, width) = LinesAndWidth(why, Math.Min(name, inner), FamilyType.Caption);
        return new ButtonWords(name, Math.Ceiling(width) + 1, lines)
        {
            NameLines = _widest!.Value.Lines,
            WhyWord = Math.Ceiling(why.Split(' ').Max(word => LinesAndWidth(word, double.PositiveInfinity, FamilyType.Caption).Width)) + 1,
        };
    }

    /// <summary>[S-17153] The widest quick setting's or power button's name on one Body line in the current language (measured once a language).</summary>
    private static double WidestName()
    {
        var locale = Strings.Current;
        if (_widest is { } known && known.Locale == locale)
        {
            return known.Width;
        }

        var names = QuickToggleRules.All.Select(t => QuickToggleRules.Name(locale, t)).Concat(PowerActionRules.All.Select(a => PowerActionRules.Label(locale, a))).ToList();
        double Wide(string text) => LinesAndWidth(text, double.PositiveInfinity, FamilyType.Body).Width;
        var width = Math.Ceiling(names.Select(Wide).DefaultIfEmpty(0).Max());
        var lines = Math.Ceiling(names.Select(name => TileWords.OnLines(name, Wide)).DefaultIfEmpty(0).Max()) + 1;
        _widest = (locale, width, lines < width ? lines : 0);
        return width;
    }

    /// <summary>The language measured last, its widest name on one line and on two (0: no name breaks).</summary>
    private static (Locale Locale, double Width, double Lines)? _widest;

    /// <summary>[S-17153] Whether the fit takes the words' planned box whole (its words planned) or the stack's own ink (the glyph alone).</summary>
    private void Plan(bool planned)
    {
        if (_plannedFace.Whole != planned)
        {
            _plannedFace.Whole = planned;
            _fit.Refit();
        }
    }

    /// <summary>[S-15764] The lines <paramref name="text"/> takes at <paramref name="width"/> on <paramref name="step"/> (1 or 2), and the width it takes on one line.</summary>
    private static (int Lines, double Width) LinesAndWidth(string text, double width, TypeStep step)
    {
        if (string.IsNullOrEmpty(text))
        {
            return (1, 0);
        }

        var probe = Family.Text(step, ColourRole.TextPrimary);
        probe.Text = text;
        probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var one = probe.DesiredSize.Width;
        if (!(width > 0) || !double.IsFinite(width) || one <= width)
        {
            return (1, one);
        }

        probe.TextWrapping = TextWrapping.WrapWholeWords;
        probe.Measure(new Windows.Foundation.Size(width, double.PositiveInfinity));
        return (Math.Clamp((int)Math.Round(probe.DesiredSize.Height / step.LineHeight), 1, TileRules.NameLines), one);
    }

    /// <summary>[S-6736] The arm ring over the glyph (a power button's), the Critical role, hidden until it drains.</summary>
    public ChartRing Ring { get; }

    /// <summary>Show the tile: its glyph, label, state line and what its colours say.</summary>
    public void Show(string glyph, string label, string state, TileState tone)
    {
        _glyph.Glyph = glyph;
        _label.Text = label;
        _state.Text = state;
        _tone = tone;
        Apply();
    }

    /// <summary>The tile's look.</summary>
    public TileLook Look
    {
        get => _look;
        set
        {
            _look = value;
            Apply();
        }
    }

    /// <summary>[S-6736] The pointer's state over the tile: at rest, under it, or pressed.</summary>
    public void Face(ItemState face)
    {
        if (face != _face)
        {
            _face = face;
            Apply();
        }
    }

    /// <summary>[S-15000] The glyph alone on <paramref name="step"/>, scaled to its padding's room (the icon base).</summary>
    public void Use(TypeStep step)
    {
        _planWidth = 0;
        (_mark0, _glyph0, _beside, _nameLines, _strip) = (0, 0, false, 1, false);
        (_planLabel, _planState) = (false, false);
        _step = step;
        Apply();
    }

    /// <summary>[S-20705] Lay the button out as <paramref name="face"/> says: its form, its glyph and its words' one box.</summary>
    public void Use(ButtonFace face)
    {
        Padding = new Thickness(face.InsetX, face.InsetY, face.InsetX, face.InsetY);
        _planWidth = face.Words;
        _stateLines = Math.Max(1, face.WhyLines);
        (_mark0, _glyph0, _beside) = (face.Mark, face.Glyph, face.Form.Beside);
        (_planLabel, _planState) = (face.Form.Named, face.Form.Why);
        (_nameLines, _strip) = (face.NameLines, face.Strip);
        _step = FamilyType.Big28;
        Apply();
    }

    /// <summary>
    /// [S-11883] The tile's fill takes the card's corners (round where the card is, square where a
    /// neighbour joins it), so a joined panel of tiles shows no notch at its seams.
    /// </summary>
    public void Corners(CornerRadius corners)
    {
        CornerRadius = corners;
        _overlay.CornerRadius = corners;
    }

    private void Apply()
    {
        var roles = TileRules.Roles(_look, _tone);
        var unavailable = _tone == TileState.Unavailable;
        var item = unavailable ? ItemState.Disabled : _face;
        var onAccent = _look != TileLook.Round && roles.Fill is not null;
        var lit = item switch
        {
            ItemState.Hover => Family.Brush(ColourRole.Subtle),
            ItemState.Pressed => Family.Brush(ColourRole.SubtlePressed),
            _ => null,
        };

        // [S-6513] Not on, the tile is an item of the card's item layer; on, it is the accent's,
        // the subtle fills laid over it under the pointer.
        if (_look == TileLook.Round)
        {
            // [S-15765] The round look's item is the whole tile too (WR-3, WR-13): under the pointer and pressed the item layer's
            // fill lights it edge to edge (the tile's own background, past its padding), not the circle alone.
            _overlay.Background = null;
            if (item is ItemState.Hover or ItemState.Pressed)
            {
                ItemFill.Paint(this, ItemRole.Row, item);
            }
            else
            {
                ItemFill.Release(this);
                Background = null;
            }
        }
        else if (onAccent && roles.Fill is { } fill)
        {
            ItemFill.Release(this);
            Background = Family.Brush(fill);
            _overlay.Background = lit;
        }
        else
        {
            ItemFill.Paint(this, ItemRole.Row, item);
            _overlay.Background = null;
        }

        // [S-20705] Beside the glyph the words start at one edge; under it they are centred.
        var across = _beside ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        var text = _beside ? TextAlignment.Left : TextAlignment.Center;
        _stack.Orientation = _beside ? Orientation.Horizontal : Orientation.Vertical;
        _words.Margin = _beside ? new Thickness(FamilySpace.GlyphGap, 0, 0, 0) : new Thickness(0, FamilySpace.S2, 0, 0);
        _words.Orientation = _strip ? Orientation.Horizontal : Orientation.Vertical;
        _words.Spacing = _strip ? FamilySpace.S3 : 0;
        _state.VerticalAlignment = VerticalAlignment.Center;
        _words.Visibility = _planLabel || _planState ? Visibility.Visible : Visibility.Collapsed;
        _label.HorizontalAlignment = across;

        // [S-11804] Under the glyph a long name ("Do not disturb") wraps to a second line, which the tile's
        // square holds (TileRules.SideAt), before it is cut.
        // [S-17153] Planned words keep one line (owner, 2026-11-23: "the text should not wrap"), cut with their ellipsis.
        // [S-20705] On two lines only in a card that holds none of the family's longest names on one, every button's then.
        var oneLine = _planWidth > 0 && _planLabel && _nameLines == 1;
        _label.TextWrapping = oneLine ? TextWrapping.NoWrap : TextWrapping.WrapWholeWords;
        _label.MaxLines = oneLine ? 1 : TileRules.NameLines;
        // The room of the longest name is kept under the words, not between a short name and its why line.
        _label.Height = _nameLines > 1 && !_planState ? _nameLines * FamilyType.Body.LineHeight : double.NaN;
        _words.MinHeight = _nameLines > 1 && _planState ? (_nameLines * FamilyType.Body.LineHeight) + (_stateLines * FamilyType.Caption.LineHeight) : 0;
        _label.TextTrimming = TextTrimming.CharacterEllipsis;
        _label.TextAlignment = text;
        _state.HorizontalAlignment = _label.HorizontalAlignment;
        _label.Visibility = _planLabel ? Visibility.Visible : Visibility.Collapsed;
        _state.Visibility = _planState ? Visibility.Visible : Visibility.Collapsed;

        // [S-11882] The words on the steps the box gives them.
        Family.Step(_label, FamilyType.Body);
        Family.Step(_state, FamilyType.Caption);

        // A planned line keeps its height while it says nothing (a reading not answered yet); [S-15764] on the lines its longest
        // sentence takes, cut with its ellipsis past them.
        var stateLines = _stateLines;
        _state.Height = stateLines * FamilyType.Caption.LineHeight;
        _state.TextWrapping = stateLines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
        _state.MaxLines = stateLines;
        _state.TextTrimming = TextTrimming.CharacterEllipsis;
        _state.TextAlignment = text;
        _label.Foreground = Family.Brush(roles.Label);
        _state.Foreground = Family.Brush(roles.State);
        // [S-12806] A box too small for the step's glyph draws it in a smaller mark (the face's).
        var size = _mark0 > 0 ? _mark0 : _step.FontSize;
        if (_look == TileLook.Round)
        {
            _circle.Width = size;
            _circle.Height = size;
            _circle.CornerRadius = Family.Round(size, size);
            _circleOverlay.CornerRadius = _circle.CornerRadius;
            _circle.Visibility = Visibility.Visible;
            if (roles.Circle is { } circle)
            {
                ItemFill.Release(_circle);
                ItemFill.Release(_glyph);
                _circle.Background = Family.Brush(circle);
                _circleOverlay.Background = lit;
            }
            else
            {
                // [S-6546] The circle is the item; the glyph laid over it is inked as its text.
                ItemFill.Paint(_circle, ItemRole.Tile, item);
                ItemFill.OnItem(_glyph);
                _circleOverlay.Background = null;
            }

            var inner = _glyph0 > 0 ? _glyph0 : ButtonForms.GlyphIn(_look, size, 1);
            _glyph.FontSize = inner;
            _glyph.Width = inner;
            _glyph.Height = inner;
        }
        else
        {
            _circle.Visibility = Visibility.Collapsed;
            _glyph.FontSize = size;
            _glyph.Width = size;
            _glyph.Height = size;
        }

        // [S-15740] The arm ring round the glyph, drawn past the mark's box on every side and never laid out: the glyph is the
        // mark at its step and the name stands 8 under it, armed or not.
        var ring = _ringed && _look != TileLook.Round ? TileRules.RingAround(size) : size;
        var past = -(ring - size) / 2;
        _ringRoom.Width = ring;
        _ringRoom.Height = ring;
        _ringRoom.Margin = new Thickness(past);

        // While the ring shows, the mark makes room for it, so the face (ring, glyph, sentence) is fitted and centred on it.
        // [S-15751] At rest the ring's box is no part of the face at all (collapsed with its ring): a visible empty box read
        // as ink across the mark's whole width, and a glyph whose ink stands off its em box's middle (the speaker, the
        // microphone, the moon) was centred by its box, its ink off centre (WR-7's "Tiles stand centred").
        var shows = Ring.Visibility == Visibility.Visible;
        _mark.Margin = shows ? new Thickness(-past) : default;
        _ringRoom.Visibility = shows ? Visibility.Visible : Visibility.Collapsed;

        _glyph.Foreground = Family.Brush(roles.Glyph);
        _mark.Width = size;
        _mark.Height = size;

        // [S-14201] Its words wrap at the inset's width, as they did in the tile's own box; [S-14306] the block is as wide as
        // its widest part (the glyph, a wrapped name, the state line), so the fit scales it until the width stops it.
        // [S-15764] A planned width holds the words in one box in every state.
        var planned = _planWidth > 0 && (_planLabel || _planState);
        var wrap = planned ? _planWidth : double.PositiveInfinity;
        _label.MaxWidth = wrap;
        _state.MaxWidth = wrap;
        _words.MinWidth = planned ? _planWidth : 0;

        // [S-20705] A button's glyph alone is drawn at the size its face gives it, not at its ink's.
        Plan(_mark0 > 0);

        // [S-14201] Its ink may have moved in a box of the same size (a sentence with a descender, the ring shown, "--"
        // for "Off"), which XAML does not arrange again on its own: the fit places it again.
        _fit.Refit();
    }
}

/// <summary>
/// [S-17153] A tile's planned words and glyph as one box whose ink is the box: a short name's room either side and a
/// one-line name's room over and under count as drawn, so the fit scales every tile of one size alike.
/// </summary>
internal sealed partial class PlannedFace : Grid, IInkedBox
{
    /// <summary>Whether its box's width is its ink (the words planned); else what its stack draws across.</summary>
    public bool Whole { get; set; }

    /// <summary>Over and under: what its stack draws, so a face stands centred on its ink down the tile.</summary>
    public LineInk Ink => Children.Count == 0 ? default : Themia.App.Widgets.Ink.Of(Children[0]).Ink;

    public bool IsRow => false;

    public bool OwnAcross => !Whole;
}

/// <summary>
/// [S-15740] The arm ring's box, drawn round the glyph past the mark's: the face's ink only while the ring shows (armed), so
/// the face stands centred on what it draws (the tile exemption: "the bands over and under a tile's face are alike"), the
/// ring's top included; at rest the glyph's and the words' ink say where the block stands.
/// </summary>
internal sealed partial class RingRoom : Grid, IInked
{
    /// <inheritdoc />
    public LineInk Ink => Children.Any(c => c.Visibility == Visibility.Visible) ? LineInk.None : new(DesiredSize.Height, DesiredSize.Height);

    /// <inheritdoc />
    public bool IsRow => false;
}
