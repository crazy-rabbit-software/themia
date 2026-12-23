using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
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
/// [S-6302]) round its text, the value at 28 (the unit at its size, [S-17841]) and at most one line under it, one block centred
/// on the ring's centre; its track in the fill's segments where it has any, the value drawn in the same segments, each stretch
/// in its own segment's colour ([S-18660], [S-18661], [S-18663]); [S-18910] optionally the reading's history faint behind it,
/// edge to edge (<see cref="Behind"/>). [S-20720] Its card picks the form (<see cref="GaugeForms.Fit"/>) and the scale it is drawn at
/// as one; the parts stand where <see cref="GaugeForms.Place"/> puts them. A widget hands it its <see cref="GaugeSpec"/> once
/// (<see cref="Use"/>) and a <see cref="GaugeFill"/> a reading (<see cref="Show"/>); it lays nothing out of its own.
/// </summary>
public sealed partial class GaugeView : Grid
{
    private readonly Face _face = new();
    private ItemGraphView? _behind;

    public GaugeView()
    {
        // The card's whole box: the card (or its view) gives a top inset, which the form's own insets replace.
        Margin = ListEdge.Margin;
        Children.Add(_face);
    }

    /// <summary>[S-6583] Where the face stands across a card wider than it: centred, or at the alignment its kind draws.</summary>
    public ContentAlign Align
    {
        get => _face.Align;
        set
        {
            if (_face.Align != value)
            {
                _face.Align = value;
                _face.InvalidateMeasure();
            }
        }
    }

    /// <summary>[S-20056] Transparent, the face stands on the card's edges.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var bare = ground == WidgetGround.Transparent;
        if (_face.Bare != bare)
        {
            _face.Bare = bare;
            _face.InvalidateMeasure();
        }
    }

    /// <summary>[S-12814] While held, the face keeps its form and scale (a moment's value and time on its reading, WR-12).</summary>
    public bool Hold
    {
        get => _face.Hold;
        set
        {
            if (_face.Hold != value)
            {
                _face.Hold = value;
                _face.InvalidateMeasure();
            }
        }
    }

    /// <summary>[S-17861] The widget's gauge at its widest.</summary>
    public void Use(GaugeSpec spec) => _face.Use(spec);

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
            // The card's whole box, as this view is, under the face.
            _behind = new ItemGraphView(ItemGraphAt.Behind);
            Children.Insert(0, _behind);
        }

        _behind.Show(graph);
    }

    /// <summary>
    /// [S-18694] The item's controls (WR-59, WR-63): icon squares, as many as its spec states, kept by their
    /// <see cref="ItemControl.Keep"/>. The rest are its menu's lines. [S-20720] They stand where the form puts them, or leave with it.
    /// </summary>
    public void Controls(IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        _face.Controls(controls);
    }

    /// <summary>[S-6330] One reading on the face, at once: the arc, the value and the line.</summary>
    public void Show(GaugeFill fill)
    {
        ArgumentNullException.ThrowIfNull(fill);
        _face.Show(fill);
    }

    /// <summary>
    /// [S-20720] [S-20721] The gauge's parts in the form its card holds: measured and arranged in the card over the form's scale,
    /// drawn under that one scale.
    /// </summary>
    private sealed partial class Face : Panel
    {
        private readonly GaugeArc _arc = new();
        private readonly ReadoutBlock _value = new() { UnitAtValue = true };
        private readonly TextBlock _name = Family.Text(FamilyType.Caption, ColourRole.TextPrimary);
        private readonly FontIcon _mark = Family.Glyph(string.Empty, FamilyShape.Icon, ColourRole.TextSecondary);
        private readonly ScaleTransform _scale = new();
        private ItemControlsPanel? _controls;
        private GaugeSpec? _spec;
        private GaugeFill _fill = new(null, "--", ValueRole: ColourRole.TextDisabled);

        // The name's width at Caption, and the widest shown so far: a line that changes as it runs (a lap's) never makes the
        // face smaller and larger again.
        private (string Text, TypeStep Step, double Width)? _named;
        private double _widest;

        private GaugeFit? _fit;
        private Size _fitted;
        private GaugeParts _parts;
        private GaugePlaces _places;

        // What was drawn last: a measure that finds the same again sets nothing, so it never asks for another.
        private (GaugeFill Fill, GaugeFit Fit, GaugePlaces Places, GaugeSpec Spec, double Name, TypeStep Step)? _drawn;

        public Face()
        {
            _name.TextTrimming = TextTrimming.CharacterEllipsis;
            _name.VerticalAlignment = VerticalAlignment.Center;
            RenderTransform = _scale;
            foreach (var part in new UIElement[] { _arc, _value, _name, _mark })
            {
                Add(part);
            }
        }

        public ContentAlign Align { get; set; } = ContentAlign.Center;

        /// <summary>Whether the card draws nothing: the face then has no inset.</summary>
        public bool Bare { get; set; }

        public bool Hold { get; set; }

        /// <summary>Laid out unrounded: a part is drawn scaled, so a whole pixel of its own is the scale's drawn.</summary>
        private void Add(UIElement part)
        {
            part.UseLayoutRounding = false;
            Children.Add(part);
        }

        public void Use(GaugeSpec spec)
        {
            if (_spec == spec)
            {
                return;
            }

            _spec = spec;
            _widest = 0;
            _named = null;
            if (spec.Controls > 0 && _controls is null)
            {
                _controls = new ItemControlsPanel();
                Add(_controls);
            }

            InvalidateMeasure();
        }

        public void Controls(IReadOnlyList<ItemControl> controls)
        {
            if (_controls is not null && _spec is { } spec)
            {
                _controls.Show(ItemControls.Kept(controls, Math.Min(spec.Controls, ItemControls.MostShown)), ControlsPlace.Inline);
                InvalidateMeasure();
            }
        }

        public void Show(GaugeFill fill)
        {
            var same = fill.Title == _fill.Title && fill.Mark == _fill.Mark && fill.Share is null == _fill.Share is null && FigureTemplate.Of(fill.Value) == FigureTemplate.Of(_fill.Value);
            _fill = fill;
            _arc.Show(fill.Share is null ? double.NaN : fill.Sweep, fill.Segments, fill.Role);
            Draw();
            if (!same)
            {
                InvalidateMeasure();
            }
        }

        private static string Now(GaugeFill fill) => FigureTemplate.Of(GaugeForms.Figure(fill.Value));

        /// <summary>The name's width to fit by; without a reading its line says why, which holds no later one's room.</summary>
        private double Named()
        {
            var text = _fill.Title ?? string.Empty;
            if (_named is not { } named || named.Text != text || named.Step != FamilyType.Caption)
            {
                Family.Step(_name, FamilyType.Caption);
                _name.Text = text;
                _name.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                _drawn = null;
                _named = named = (text, FamilyType.Caption, text.Length > 0 ? Math.Ceiling(_name.DesiredSize.Width) + 1 : 0);
            }

            return _fill.Share is null ? named.Width : _widest = Math.Max(_widest, named.Width);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (_spec is not { } spec || !double.IsFinite(availableSize.Width) || !double.IsFinite(availableSize.Height) || availableSize.Width <= 0 || availableSize.Height <= 0)
            {
                return default;
            }

            spec = GaugeForms.Holding(spec, FigureTemplate.Of(_fill.Value));
            var name = Named();
            var (width, height) = (Over(availableSize.Width), Over(availableSize.Height));
            if (_fit is null || !Hold || _fitted != availableSize)
            {
                _fitted = availableSize;
                _parts = new GaugeParts(spec, name, GaugeForms.Figure(spec.Worst.Value), _fill.Mark is { Length: > 0 }) { Now = Now(_fill) };
                _fit = GaugeForms.Fit(_parts, width, height);
            }

            _places = GaugeForms.Place(_parts, _fit.Value, width, height, Align);
            Draw();
            Fit(_arc, _places.Arc);
            Fit(_value, _places.Value);
            Fit(_name, _places.Name);
            Fit(_mark, _places.Mark);
            if (_controls is not null)
            {
                Fit(_controls, _places.Controls);
            }

            return default;
        }

        /// <summary>[S-20056] The length the form is picked for: a bare card's grown by the inset, which so falls on its edges.</summary>
        private double Over(double length) => Bare ? length + (2 * FamilySpace.CentredInsetAt(length)) : length;

        private static void Fit(UIElement part, DipRect box)
        {
            var visibility = box is { Width: > 0, Height: > 0 } ? Visibility.Visible : Visibility.Collapsed;
            if (part.Visibility != visibility)
            {
                part.Visibility = visibility;
            }

            if (visibility == Visibility.Visible)
            {
                part.Measure(new Size(box.Width, box.Height));
            }
        }

        /// <summary>The value, the name and the glyph as the form draws them.</summary>
        private void Draw()
        {
            if (_spec is null || _fit is not { } fit)
            {
                return;
            }

            var spec = _parts.Spec;
            var drawn = (_fill, fit, _places, spec, _named?.Width ?? 0, FamilyType.Caption);
            if (_drawn == drawn)
            {
                return;
            }

            _drawn = drawn;
            _arc.As = !fit.Bar ? GaugeArc.Line.Arc : fit.Up ? GaugeArc.Line.Up : GaugeArc.Line.Across;
            DrawValue(spec, fit);
            DrawName(fit);
            _mark.Glyph = _fill.Mark ?? string.Empty;
            if (_places.Mark.Width > 0)
            {
                _mark.FontSize = _mark.Width = _mark.Height = _places.Mark.Width;
            }

            _mark.Foreground = Family.Brush(_fill.GlyphRole);
        }

        private void DrawValue(GaugeSpec spec, GaugeFit fit)
        {
            var full = fit.Form == GaugeForm.Full;
            var figure = fit.Figure;
            var lead = full && GaugeForms.Leads(spec) ? _fill.Glyph : null;
            var align = fit.Form switch
            {
                GaugeForm.Beside => HorizontalAlignment.Left,
                GaugeForm.Strip => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Center,
            };

            // [S-19407] A held value after its glyph is padded at its start (WR-15), alone it stands where the form aligns it.
            if (lead is null)
            {
                _value.Use(fit.Bar ? GaugeForms.LineValue : FamilyType.Big28, align);
            }
            else
            {
                _value.Use(FamilyType.Big28);
            }

            _value.HorizontalAlignment = align;
            var held = !spec.Held ? string.Empty : FigureTemplate.Of(figure ? fit.Now ? _parts.Now ?? _parts.Figure : _parts.Figure : spec.Worst.Value);
            _value.Hold(held, spec.Held && !figure ? spec.Worst.Unit : string.Empty, aligned: lead is null);

            // [S-11914] A moment's time beside the value in the arc, in the name's place where the value stands outside it.
            var role = _fill.ValueColour;
            _value.Show(
                figure ? GaugeForms.Figure(_fill.Value) : _fill.Value,
                figure ? string.Empty : _fill.Unit,
                delta: full ? _fill.Aside : null,
                lead: lead,
                valueRole: role,
                leadRole: _fill.GlyphRole,
                unitRole: GaugeSegments.Warns(role) ? role : null);
        }

        private void DrawName(GaugeFit fit)
        {
            var full = fit.Form == GaugeForm.Full;
            var step = fit.Form == GaugeForm.Strip ? FamilyType.Body : FamilyType.Caption;
            Family.Step(_name, step);
            _name.Text = (full ? null : _fill.Aside) ?? _fill.Title ?? string.Empty;
            var whole = (_named?.Width ?? 0) * step.FontSize / FamilyType.Caption.FontSize;
            var (room, least) = (_places.Name.Width, full ? step.FontSize : ScaleFloor.Text);
            var size = GaugeForms.NameSize(step, whole, room, fit.Scale, least);
            _name.FontSize = size;

            // The font is drawn wider the smaller it is (its optical sizes): what the first size leaves over is taken off again, with one to spare for rounding.
            for (var i = 0; i < 3 && size < step.FontSize; i++)
            {
                _name.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var next = GaugeForms.NameSize(step, _name.DesiredSize.Width * step.FontSize / size, room - 1, fit.Scale, least);
                if (next >= size)
                {
                    break;
                }

                _name.FontSize = size = next;
            }

            _name.TextAlignment = fit.Form is GaugeForm.Beside or GaugeForm.Strip ? TextAlignment.Left : TextAlignment.Center;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_fit is not { } fit)
            {
                return finalSize;
            }

            _scale.ScaleX = _scale.ScaleY = fit.Scale;

            // [S-20056] A bare card's form was laid out over its edges: its insets stand outside the card.
            var dx = (Over(_fitted.Width) - _fitted.Width) / 2 / fit.Scale;
            var dy = (Over(_fitted.Height) - _fitted.Height) / 2 / fit.Scale;
            void At(UIElement? part, DipRect box)
            {
                if (part is { Visibility: Visibility.Visible })
                {
                    part.Arrange(new Rect(box.X - dx, box.Y - dy, box.Width, box.Height));
                }
            }

            At(_arc, _places.Arc);
            At(_value, _places.Value);
            At(_name, _places.Name);
            At(_mark, _places.Mark);
            At(_controls, _places.Controls);

            // [S-18661] The gaps between the arc's segments are whole device pixels as drawn.
            _arc.Pixels = fit.Scale * (XamlRoot?.RasterizationScale ?? 1);
            return finalSize;
        }
    }
}
