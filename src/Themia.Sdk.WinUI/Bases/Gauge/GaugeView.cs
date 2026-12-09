using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Bases.Gauge;

/// <summary>
/// [S-17860] [S-17861] The gauge base's view (owner, 2026-12-09: "gauge style should be its own base"): the Chart block's half
/// ring (<see cref="ChartRing"/>, [S-6302]) with the value at 28 in its bowl (the glyph before it, the unit at its size,
/// [S-17841]) and the title and detail lines under it, one face drawn at its natural (<see cref="GaugeLayout.Face"/>) in the
/// one block panel (<see cref="ReadingFit"/>) and scaled as one until one axis stops it, centred on the other ([S-17844]).
/// A widget hands it its <see cref="GaugeSpec"/> once (<see cref="Use"/>) and a <see cref="GaugeFill"/> a reading
/// (<see cref="Show"/>); it lays nothing out of its own.
/// </summary>
public sealed partial class GaugeView : Grid
{
    private readonly ReadingFit _fit = new();
    private readonly GaugeBox _box = new();
    private readonly ChartRing _ring = new(half: true);
    private readonly ReadoutBlock _value = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, UnitAtValue = true };
    private readonly TextBlock _title = Line(ColourRole.TextPrimary);
    private readonly TextBlock _detail = Line(ColourRole.TextSecondary);
    private GaugeSpec? _spec;

    public GaugeView()
    {
        _value.Use(FamilyType.Big28);
        _value.Show("--", valueRole: ColourRole.TextDisabled);
        _box.Children.Add(_ring);
        _box.Children.Add(_value);
        _fit.Parts.Add(_box);
        Children.Add(_fit);
    }

    /// <summary>[S-6583] Where the face stands across a card wider than it: centred, or at the alignment its kind draws.</summary>
    public ContentAlign Align
    {
        get => _fit.Align;
        set => _fit.Align = value;
    }

    /// <summary>[S-12814] While held, the face keeps its scale (a moment's value and time on its reading, WR-12).</summary>
    public bool Hold
    {
        get => _fit.Hold;
        set => _fit.Hold = value;
    }

    /// <summary>[S-17861] The widget's gauge at its widest: the face at its natural, its lines under it.</summary>
    public void Use(GaugeSpec spec)
    {
        if (_spec == spec)
        {
            return;
        }

        _spec = spec;
        var face = GaugeLayout.Face(spec);
        _box.Width = face.Width;
        _box.Height = ChartRules.GaugeHeight(face.Width);
        _title.MaxWidth = face.Width;
        _detail.MaxWidth = face.Width;
        Keep(_title, spec.Title);
        Keep(_detail, spec.Detail);
    }

    /// <summary>[S-6330] One reading on the face, at once: the arc, the value and the lines.</summary>
    public void Show(GaugeFill fill)
    {
        ArgumentNullException.ThrowIfNull(fill);
        _ring.Role(fill.Role);
        _ring.Show(fill.Sweep);
        _value.Show(fill.Value, fill.Unit, delta: fill.Aside, lead: fill.Glyph, valueRole: fill.ValueRole, leadRole: fill.GlyphRole);
        Set(_title, fill.Title);
        Set(_detail, fill.Detail);
    }

    /// <summary>A line under the arc in the block (a part of it) while the widget's gauge has it.</summary>
    private void Keep(TextBlock line, bool shown)
    {
        if (shown && !_fit.Parts.Contains(line))
        {
            _fit.Parts.Add(line);
        }
        else if (!shown)
        {
            _fit.Parts.Remove(line);
        }

        // The title over the detail, whichever were added first.
        if (_fit.Parts.Contains(_title) && _fit.Parts.Contains(_detail) && _fit.Children.IndexOf(_title) > _fit.Children.IndexOf(_detail))
        {
            _fit.Parts.Remove(_detail);
            _fit.Parts.Add(_detail);
        }
    }

    private static void Set(TextBlock line, string? text)
    {
        if (line.Text != (text ?? string.Empty))
        {
            line.Text = text ?? string.Empty;
        }
    }

    private static TextBlock Line(ColourRole role)
    {
        var line = Family.Text(FamilyType.Caption, role);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        line.TextAlignment = TextAlignment.Center;
        line.TextTrimming = TextTrimming.CharacterEllipsis;
        return line;
    }

    /// <summary>
    /// [S-14324] [S-6170] The arc's box inks whole, its ring's top included: the fit centres the face on the ring, never on the
    /// value standing in its bowl.
    /// </summary>
    private sealed partial class GaugeBox : Grid, IInked
    {
        public LineInk Ink => LineInk.None;

        public bool IsRow => false;
    }
}
