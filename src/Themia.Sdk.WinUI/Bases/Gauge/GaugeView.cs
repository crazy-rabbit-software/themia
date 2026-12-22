using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Gauge;

/// <summary>
/// [S-17860] [S-17861] The gauge base's view (owner, 2026-12-09: "gauge style should be its own base"; WR-36: "i like the
/// 240 deg one. the text should be more centered though"): the 240-degree arc of the track's stroke (<see cref="GaugeArc"/>,
/// [S-6302]) round its text, the value at 28 (a glyph before it if the fill has one, the unit at its size, [S-17841]) and
/// at most one line under it, one block centred on the ring's centre (<see cref="GaugeLayout.TextTop"/>), one face drawn at
/// its natural (<see cref="GaugeLayout.Face"/>) in the one block panel (<see cref="ReadingFit"/>) and scaled as one until
/// one axis stops it, centred on the other ([S-17844]); its track in the fill's segments where it has any, the value drawn
/// in the same segments, each stretch in its own segment's colour ([S-18660], [S-18661], [S-18663]); [S-18910] optionally the
/// reading's history faint behind it, edge to edge (<see cref="Behind"/>). A widget hands it its <see cref="GaugeSpec"/> once
/// (<see cref="Use"/>) and a <see cref="GaugeFill"/> a reading (<see cref="Show"/>); it lays nothing out of its own.
/// </summary>
public sealed partial class GaugeView : Grid
{
    private readonly ReadingFit _fit = new();
    private readonly Thickness _cardMargin;
    private readonly GaugeBox _box = new();
    private readonly GaugeArc _arc = new();
    private readonly StackPanel _text = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
    private readonly ReadoutBlock _value = new() { HorizontalAlignment = HorizontalAlignment.Center, UnitAtValue = true };
    private readonly TextBlock _title = Line(ColourRole.TextPrimary);
    private GaugeSpec? _spec;
    private GaugeFill? _fill;

    // [S-19680] The scale the room draws the face at (its line under and the word beside the value follow it).
    private double _scale = 1;

    public GaugeView()
    {
        _cardMargin = _fit.Margin;
        _value.Use(FamilyType.Big28);
        _value.Show("--", valueRole: ColourRole.TextDisabled);
        _text.Children.Add(_value);
        _text.Children.Add(_title);
        _box.Children.Add(_arc);
        _box.Children.Add(_text);
        _fit.Parts.Add(_box);
        Children.Add(_fit);
    }

    /// <summary>[S-6583] Where the face stands across a card wider than it: centred, or at the alignment its kind draws.</summary>
    public ContentAlign Align
    {
        get => _fit.Align;
        set => _fit.Align = value;
    }

    /// <summary>[S-20056] Transparent, the face stands on the card's edges, in the view's whole box and the card's top inset over it.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var margin = ground == WidgetGround.Transparent ? ListEdge.Margin : _cardMargin;
        if (_fit.Margin != margin)
        {
            _fit.Margin = margin;
        }
    }

    /// <summary>[S-12814] While held, the face keeps its scale (a moment's value and time on its reading, WR-12).</summary>
    public bool Hold
    {
        get => _fit.Hold;
        set => _fit.Hold = value;
    }

    /// <summary>[S-17861] The widget's gauge at its widest: the face at its natural, its text block on the ring's centre.</summary>
    public void Use(GaugeSpec spec)
    {
        if (_spec == spec)
        {
            return;
        }

        _spec = spec;
        var face = GaugeLayout.Face(spec);
        _box.Width = face.Width;
        _box.Height = face.Height;
        _title.MaxWidth = GaugeLayout.LineWidth(spec);
        Follow(spec);

        // [S-19407] A held gauge's glyph and value stand in its widest's box, the figure padded at its start (WR-15).
        _value.Hold(spec.Held ? FigureTemplate.Of(spec.Worst.Value) : string.Empty, spec.Held ? spec.Worst.Unit : string.Empty);
        if (spec.Controls > 0 && _controls is null)
        {
            _controls = new ItemControlsPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
            _box.Children.Add(_controls);
        }

        if (_controls is not null)
        {
            _controls.Margin = new Thickness(0, GaugeLayout.ControlsTop(spec), 0, 0);
            _controls.Visibility = spec.Controls > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private ItemControlsPanel? _controls;
    private ItemGraphView? _behind;

    /// <summary>
    /// [S-18910] The reading's history behind the gauge (WR-76, owner 2026-12-11: "gauge base style should also have the option to
    /// have the graph behind"): the item base's graph behind (<see cref="ItemGraphView"/>, <see cref="ItemGraphAt.Behind"/>, faint
    /// at <see cref="ItemGraphs.BehindStrength"/>) over the card's whole box edge to edge, under the ring and its text; nothing
    /// of the gauge moves or scales for it (WR-18) and its sizing is the gauge's. Null takes it away.
    /// </summary>
    public void Behind(ItemGraph? graph)
    {
        if (graph is null)
        {
            if (_behind is not null)
            {
                Children.Remove(_behind);
                _behind = null;
            }

            return;
        }

        if (_behind is null)
        {
            // From the card's top edge (the card gives the top inset, the view the sides and foot), under the face.
            _behind = new ItemGraphView(ItemGraphAt.Behind) { Margin = ListEdge.Margin };
            Children.Insert(0, _behind);
        }

        _behind.Show(graph);
    }

    /// <summary>
    /// [S-18694] The item's controls under the gauge's name (WR-59, WR-63): icon squares in the arc's open foot where they fit its
    /// chord, else under the ring (<see cref="GaugeLayout.ControlsTop"/>); as many as its spec states, kept by their
    /// <see cref="ItemControl.Keep"/>. The rest are its menu's lines.
    /// </summary>
    public void Controls(IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        if (_controls is null || _spec is not { } spec)
        {
            return;
        }

        _controls.Show(ItemControls.Kept(controls, Math.Min(spec.Controls, ItemControls.MostShown)), ControlsPlace.Inline);
    }

    /// <summary>[S-6330] One reading on the face, at once: the arc, the value and the line.</summary>
    public void Show(GaugeFill fill)
    {
        ArgumentNullException.ThrowIfNull(fill);
        _fill = fill;
        _arc.Show(fill.Share is null ? double.NaN : fill.Sweep, fill.Segments, fill.Role);
        ShowValue(fill);
        if (_title.Text != (fill.Title ?? string.Empty))
        {
            _title.Text = fill.Title ?? string.Empty;
        }
    }

    /// <summary>
    /// [S-18661] After the block is laid at its scale: the arc learns how many device pixels a DIP of the face is drawn at
    /// (the block's scale times the display's), so the gaps between its segments are whole pixels.
    /// </summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        var scale = _fit.RenderTransform is ScaleTransform fit ? fit.ScaleX : 1;
        _arc.Pixels = scale * (XamlRoot?.RasterizationScale ?? 1);
        return size;
    }

    /// <summary>
    /// [S-19680] Before the block is measured: the scale the room draws the face at (<see cref="GaugeLayout.Scale"/>, the fit's
    /// own rule for a block that inks its whole box), and what that scale draws of the face. Decided here, not after the
    /// fit: a line under the value still shown would hold the fit at its own floor (its smallest text at 9).
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (_spec is { } spec && double.IsFinite(availableSize.Width) && double.IsFinite(availableSize.Height) && !_fit.Hold)
        {
            var inset = _fit.Margin;
            var scale = GaugeLayout.Scale(spec, availableSize.Width - inset.Left - inset.Right, availableSize.Height - inset.Top - inset.Bottom);
            if (scale > 0 && !scale.Equals(_scale))
            {
                _scale = scale;
                Follow(spec);
                if (_fill is { } fill)
                {
                    ShowValue(fill);
                }
            }
        }

        return base.MeasureOverride(availableSize);
    }

    /// <summary>
    /// [S-19680] The line under the value at the face's scale (<see cref="GaugeLayout.Titled"/>): drawn while it is 9 DIP or more,
    /// else gone and the value alone centred in the ring. The face's scale never depends on it (its box is the ring's), so the
    /// layout this changes settles at once.
    /// </summary>
    private void Follow(GaugeSpec spec)
    {
        var titled = GaugeLayout.Titled(spec, _scale);
        var top = new Thickness(0, GaugeLayout.TextTop(spec, titled), 0, 0);
        if (_text.Margin != top)
        {
            _text.Margin = top;
        }

        var shown = titled ? Visibility.Visible : Visibility.Collapsed;
        if (_title.Visibility != shown)
        {
            _title.Visibility = shown;
        }
    }

    /// <summary>
    /// [S-6330] [S-19680] [S-19681] The value in its role (<see cref="GaugeFill.ValueColour"/>: a warning segment's colour on the
    /// number and its unit, WR-100), the word beside it only while it is 9 DIP or more at the face's scale.
    /// </summary>
    private void ShowValue(GaugeFill fill)
    {
        var aside = GaugeLayout.Draws(FamilyType.Body.FontSize, _scale) ? fill.Aside : null;
        var role = fill.ValueColour;
        _value.Show(fill.Value, fill.Unit, delta: aside, lead: fill.Glyph, valueRole: role, leadRole: fill.GlyphRole, unitRole: GaugeSegments.Warns(role) ? role : null);
    }

    private static TextBlock Line(ColourRole role)
    {
        var line = Family.Text(FamilyType.Caption, role);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        line.TextAlignment = TextAlignment.Center;
        line.TextTrimming = TextTrimming.CharacterEllipsis;
        line.Visibility = Visibility.Collapsed;
        return line;
    }

    /// <summary>
    /// [S-14324] [S-6170] The arc's box inks whole, its ring's top included: the fit centres the face on the ring's box, never
    /// on the text inside it.
    /// </summary>
    private sealed partial class GaugeBox : Grid, IInked
    {
        public LineInk Ink => LineInk.None;

        public bool IsRow => false;
    }
}
