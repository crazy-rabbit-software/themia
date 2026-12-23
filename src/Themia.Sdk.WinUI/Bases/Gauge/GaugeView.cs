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
/// edge to edge (<see cref="Behind"/>). [S-20720] Its card picks the form and where each part of it stands
/// (<see cref="GaugeForms.Fit"/>). A widget hands it its <see cref="GaugeSpec"/> once
/// (<see cref="Use"/>) and a <see cref="GaugeFill"/> a reading (<see cref="Show"/>); it lays nothing out of its own.
/// </summary>
public sealed partial class GaugeView : Grid, IStatusRoom
{
    private readonly Face _face = new();
    private ItemGraphView? _behind;

    // The status's width over the card's corner; 0: none shown.
    private double _status;

    public GaugeView()
    {
        // The card's whole box: the card (or its view) gives a top inset, which the form's own insets replace.
        Margin = ListEdge.Margin;
        Children.Add(_face);
        _face.Fitted += () =>
        {
            ShowBehind();
            ShowStatus();
        };
        Loaded += (_, _) => KitStatus.Ask(this);

        // Hidden for another face (its row, a message), it leaves the mark as that one has it.
        RegisterPropertyChangedCallback(VisibilityProperty, (_, _) =>
        {
            if (Visibility == Visibility.Visible)
            {
                ShowStatus();
            }
            else
            {
                KitStatus.Holds(this, true);
            }
        });
    }

    /// <summary>[S-20729] The status's room, 8 of it before the mark; the gauge gives way for none, so the mark is drawn where it stands clear of it.</summary>
    public void StatusRoom(double width)
    {
        _status = double.IsFinite(width) ? Math.Max(0, width - FamilySpace.S2) : 0;
        ShowStatus();
    }

    private void ShowStatus()
    {
        if (Visibility == Visibility.Visible)
        {
            KitStatus.Holds(this, _status <= 0 || _face.Clears(_status));
        }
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
        ShowBehind();
    }

    /// <summary>[S-18910] The graph stands behind an arc or an upright bar; its strength is the form's (<see cref="GaugeForms.Behind"/>).</summary>
    private void ShowBehind()
    {
        if (_behind is not null)
        {
            _behind.Opacity = GaugeForms.Behind(_face.Form);
        }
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
    /// drawn under that one scale: the value's, so its type is always the family's 28.
    /// </summary>
    private sealed partial class Face : Panel
    {
        private readonly GaugeArc _arc = new();
        private readonly ReadoutBlock _value = new() { UnitAtValue = true };
        private readonly TextBlock _name = Family.Text(FamilyType.Caption, ColourRole.TextPrimary);
        private readonly FontIcon _mark = Family.Glyph(string.Empty, FamilyShape.Icon, ColourRole.TextSecondary);
        private readonly ScaleTransform _scale = new();
        private readonly ScaleTransform _pressed = new();
        private ItemControlsPanel? _controls;
        private GaugeSpec? _spec;
        private GaugeFill _fill = new(null, "--", ValueRole: ColourRole.TextDisabled);

        // The name's width at Caption, every figure of it an 8: a line that counts (a lap's) never makes the face smaller and larger again.
        private (string Text, TypeStep Step, double Width)? _named;

        private GaugeFit? _fit;
        private Size _fitted;
        private GaugeParts _parts;

        // What was drawn last: a measure that finds the same again sets nothing, so it never asks for another.
        private (GaugeFill Fill, GaugeFit Fit, GaugeSpec Spec, double Name, TypeStep Step)? _drawn;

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

        /// <summary>Raised when the face was fitted anew.</summary>
        public event Action? Fitted;

        public GaugeForm Form => _fit?.Form ?? GaugeForm.Arc;

        /// <summary>[S-20729] Whether a status <paramref name="wide"/> stands clear of the parts in the card's top end corner (<see cref="KitStatus"/>'s place).</summary>
        public bool Clears(double wide)
        {
            if (_fit is not { } fit)
            {
                return true;
            }

            var (dx, dy) = Out();
            var mark = new DipRect(_fitted.Width - FamilySpace.Inset - wide, FamilySpace.Inset + FamilySpace.S1, wide, KitStatus.Side);
            return mark.X >= 0 && mark.Bottom <= _fitted.Height
                && GaugeForms.Clears(fit, new DipRect(mark.X + dx, mark.Y + dy, mark.Width, mark.Height), Over(_fitted.Width), Over(_fitted.Height));
        }

        /// <summary>[S-20056] How far a bare card's insets stand outside it at each end: its form was laid out over its edges.</summary>
        private (double X, double Y) Out() => ((Over(_fitted.Width) - _fitted.Width) / 2, (Over(_fitted.Height) - _fitted.Height) / 2);

        /// <summary>The scale the face is drawn at: its value's.</summary>
        private double Zoom => (_fit?.Text ?? FamilyType.Big28.FontSize) / FamilyType.Big28.FontSize;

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
            _named = null;
            if (spec.Controls > 0 && _controls is null)
            {
                _controls = new ItemControlsPanel { RenderTransform = _pressed };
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

        /// <summary>The name's width to fit by.</summary>
        private double Named()
        {
            var text = FigureTemplate.Of(_fill.Title ?? string.Empty);
            if (_named is not { } named || named.Text != text || named.Step != FamilyType.Caption)
            {
                // Collapsed, as in a form without it, it would measure 0.
                _name.Visibility = Visibility.Visible;
                Family.Step(_name, FamilyType.Caption);
                _name.TextWrapping = TextWrapping.NoWrap;
                _name.Text = text;
                _name.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                _drawn = null;
                _named = named = (text, FamilyType.Caption, text.Length > 0 ? Math.Ceiling(_name.DesiredSize.Width) + 1 : 0);
            }

            return named.Width;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (_spec is not { } spec || !double.IsFinite(availableSize.Width) || !double.IsFinite(availableSize.Height) || availableSize.Width <= 0 || availableSize.Height <= 0)
            {
                return default;
            }

            var name = Named();
            if (_fit is null || !Hold || _fitted != availableSize)
            {
                _fitted = availableSize;
                _parts = new GaugeParts(spec, name, _fill.Value) { Marked = _fill.Mark is { Length: > 0 }, Half = GaugeForms.Halved(_fill.Title), Own = _fill.Own };
                _fit = GaugeForms.Fit(_parts, Over(availableSize.Width), Over(availableSize.Height), Align);
                Fitted?.Invoke();
            }

            var fit = _fit.Value;
            Draw();
            Fit(_arc, fit.Arc, Zoom);
            Fit(_value, Line(fit.Value), Zoom);
            Fit(_name, fit.Name, Zoom);
            Fit(_mark, fit.Mark, Zoom);
            if (_controls is not null)
            {
                Fit(_controls, fit.Controls, fit.Square / ItemControls.Square);
            }

            return default;
        }

        /// <summary>[S-20056] The length the form is picked for: a bare card's grown by the inset, which so falls on its edges.</summary>
        private double Over(double length) => Bare ? GaugeForms.Over(length) : length;

        /// <summary>The value's whole line round its type.</summary>
        private static DipRect Line(DipRect value)
        {
            var line = value.Height * FamilyType.Big28.LineHeight / FamilyType.Big28.FontSize;
            return new(value.X, value.Y - ((line - value.Height) / 2), value.Width, line);
        }

        private static void Fit(UIElement part, DipRect box, double scale)
        {
            var visibility = box is { Width: > 0, Height: > 0 } ? Visibility.Visible : Visibility.Collapsed;
            if (part.Visibility != visibility)
            {
                part.Visibility = visibility;
            }

            if (visibility == Visibility.Visible)
            {
                part.Measure(new Size(box.Width / scale, box.Height / scale));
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
            var drawn = (_fill, fit, spec, _named?.Width ?? 0, FamilyType.Caption);
            if (_drawn == drawn)
            {
                return;
            }

            _drawn = drawn;
            _arc.As = fit.Form switch
            {
                GaugeForm.Strip => GaugeArc.Line.Across,
                GaugeForm.Upright => GaugeArc.Line.Up,
                _ => GaugeArc.Line.Arc,
            };
            if (fit.Stroke > 0)
            {
                _arc.Stroke = fit.Stroke / Zoom;
            }

            DrawValue(spec, fit);
            DrawName(fit);
            _mark.Glyph = _fill.Mark ?? string.Empty;
            if (fit.Mark.Width > 0)
            {
                _mark.FontSize = _mark.Width = _mark.Height = fit.Mark.Width / Zoom;
            }

            // [S-20725] Without a reading the glyph is as faint as the value that says so.
            _mark.Foreground = Family.Brush(_fill.ValueRole == ColourRole.TextDisabled ? ColourRole.TextDisabled : _fill.GlyphRole);
        }

        private void DrawValue(GaugeSpec spec, GaugeFit fit)
        {
            var lead = fit.Natural && GaugeForms.Leads(spec) ? _fill.Glyph : null;
            var align = fit.Form switch
            {
                GaugeForm.Beside => HorizontalAlignment.Left,
                GaugeForm.Strip => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Center,
            };

            // [S-19407] A held value after its glyph is padded at its start (WR-15), alone it stands where the form aligns it.
            if (lead is null)
            {
                _value.Use(FamilyType.Big28, align);
            }
            else
            {
                _value.Use(FamilyType.Big28);
            }

            _value.HorizontalAlignment = align;
            var held = !spec.Held ? string.Empty : FigureTemplate.Of(fit.Whole ? spec.Worst.Value : GaugeForms.Figure(spec.Worst.Value));
            _value.Hold(held, spec.Held && fit.Whole ? spec.Worst.Unit : string.Empty, aligned: lead is null);

            // [S-11914] A moment's time beside the value in the arc, in the name's place where the value stands outside it.
            var role = _fill.ValueColour;
            _value.Show(
                fit.Whole ? fit.Natural ? _fill.Value : GaugeForms.Seconds(_fill.Value) : First(fit.Value.Width / Zoom),
                fit.Whole ? _fill.Unit : string.Empty,
                delta: fit.Natural ? _fill.Aside : null,
                lead: lead,
                valueRole: role,
                leadRole: _fill.GlyphRole,
                unitRole: GaugeSegments.Warns(role) ? role : null);
        }

        /// <summary>[S-20727] The value's first unit; its whole number where its fraction or its language's unit is wider than the card.</summary>
        private string First(double room)
            => ReadoutRules.Width(FamilyType.Big28, new ReadoutText(_fill.Short)) <= room ? _fill.Short : GaugeForms.Digits(_fill.Short);

        private void DrawName(GaugeFit fit)
        {
            Family.Step(_name, FamilyType.Caption);
            _name.Text = (fit.Natural ? null : _fill.Aside) ?? _fill.Title ?? string.Empty;
            if (fit.NameLines > 1)
            {
                _name.Text = GaugeForms.Broken(_name.Text);
            }

            _name.TextAlignment = fit.Form is GaugeForm.Beside or GaugeForm.Strip ? TextAlignment.Left : TextAlignment.Center;
            _name.TextWrapping = fit.NameLines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
            _name.MaxLines = Math.Max(1, fit.NameLines);
            if (fit.NameSize <= 0)
            {
                return;
            }

            _name.Visibility = Visibility.Visible;
            var size = fit.NameSize;
            Size(size);
            var whole = (_named?.Width ?? 0) * size / FamilyType.Caption.FontSize <= fit.Name.Width;

            // The font is drawn wider the smaller it is (its optical sizes): what is left over is taken off again, down to the least.
            for (var i = 0; i < 4 && whole && fit.NameLines <= 1 && size > ScaleFloor.Text; i++)
            {
                _name.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var wide = _name.DesiredSize.Width * Zoom;
                if (wide <= fit.Name.Width)
                {
                    break;
                }

                size = Math.Max(ScaleFloor.Text, size * (fit.Name.Width - 0.5) / wide);
                Size(size);
            }

            void Size(double drawn)
            {
                _name.FontSize = drawn / Zoom;
                _name.LineHeight = _name.FontSize * FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize;
            }
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_fit is not { } fit)
            {
                return finalSize;
            }

            _scale.ScaleX = _scale.ScaleY = Zoom;
            _pressed.ScaleX = _pressed.ScaleY = Math.Max(0.01, fit.Square / ItemControls.Square / Zoom);

            var (dx, dy) = Out();
            void At(UIElement? part, DipRect box, double scale)
            {
                if (part is { Visibility: Visibility.Visible })
                {
                    part.Arrange(new Rect((box.X - dx) / Zoom, (box.Y - dy) / Zoom, box.Width / scale, box.Height / scale));
                }
            }

            At(_arc, fit.Arc, Zoom);
            At(_value, Line(fit.Value), Zoom);
            At(_name, fit.Name, Zoom);
            At(_mark, fit.Mark, Zoom);
            At(_controls, fit.Controls, fit.Square / ItemControls.Square);

            // [S-18661] The gaps between the arc's segments are whole device pixels as drawn.
            _arc.Pixels = Zoom * (XamlRoot?.RasterizationScale ?? 1);
            return finalSize;
        }
    }
}
