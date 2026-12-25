using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>[S-22806] What a toggle's parts are drawn with; where they stand is the plan's.</summary>
/// <param name="On">The lamp is lit in the accent, and what stands on it is the accent's own text.</param>
/// <param name="GlyphRole">The glyph anywhere but on a lit lamp.</param>
/// <param name="Strength">How much of the accent stands: less under the pointer, less again pressed.</param>
/// <param name="Plate">[S-21059] The ground this state brings on a Transparent card: it says something in a colour no wallpaper is sure to carry; null: none.</param>
internal sealed record ToggleInk(
    string Glyph, bool On, ColourRole GlyphRole, ColourRole Name = ColourRole.TextPrimary, ColourRole Trouble = ColourRole.TextSecondary, double Strength = 1, ColourRole? Plate = null);

/// <summary>[S-22800] Draws a quick toggle's plan (<see cref="TogglePlan"/>). It takes no pointer: the whole card is the switch.</summary>
internal sealed partial class ToggleFace : PlacedPanel
{
    private readonly Border _plate = new() { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius) };
    private readonly Border _lamp = new();
    private readonly Border _knob = new();
    private readonly Border _line = new() { Background = Family.Brush(ColourRole.Track) };
    private readonly FontIcon _glyph = Family.Glyph(string.Empty);
    private readonly TextBlock _name = Family.Text(FamilyType.Caption);
    private readonly TextBlock _trouble = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextRuler _ruler = new();

    private bool _bare;
    private CornerRadius _corners;
    private Func<double, double, ToggleMeasures, TogglePlan>? _layout;
    private ToggleInk _ink = new(string.Empty, false, ColourRole.TextPrimary);

    public ToggleFace()
    {
        IsHitTestVisible = false;

        // Whichever is shown first: the lamp, the knob on it, the glyph and the words over both.
        Canvas.SetZIndex(_plate, -3);
        Canvas.SetZIndex(_lamp, -2);
        Canvas.SetZIndex(_knob, -1);
    }

    /// <summary>[S-20055] Whether the card is Transparent: nothing keeps an inset then.</summary>
    public bool Bare
    {
        get => _bare;
        set
        {
            if (value != _bare)
            {
                _bare = value;
                Again();
            }
        }
    }

    /// <summary>[S-11883] The card's corners: the lamp's where it is the whole card.</summary>
    public CornerRadius Corners
    {
        get => _corners;
        set
        {
            if (value != _corners)
            {
                _corners = value;
                Again();
            }
        }
    }

    /// <summary>Draw what <paramref name="layout"/> plans for the box, with <paramref name="ink"/>.</summary>
    public void Show(Func<double, double, ToggleMeasures, TogglePlan> layout, ToggleInk ink)
    {
        _layout = layout;
        _ink = ink;
        Again();
    }

    protected override void Lay(double width, double height)
    {
        if (_layout is not { } layout)
        {
            return;
        }

        // [S-21059] The plate is a ground: on it the parts keep a card's inset.
        var plated = _bare && _ink.Plate is not null;
        var plan = layout(width, height, new ToggleMeasures((text, step) => _ruler.Wide(text, MeterSteps.Of(step)), _bare && !plated));
        if (plated && _ink.Plate is { } plate)
        {
            _plate.Background = Family.Brush(plate);
            Put(_plate, new GraphBox(0, 0, width, height));
        }

        if (plan.Lamp is { } lamp && (_ink.On || !plan.Whole))
        {
            _lamp.Background = Family.Brush(_ink.On ? ColourRole.Accent : ColourRole.Track);
            _lamp.Opacity = _ink.On ? _ink.Strength : 1;
            _lamp.CornerRadius = plan.Whole ? _corners : new CornerRadius(FamilyShape.Radius);
            Put(_lamp, lamp);
        }

        if (plan.Knob is { } knob)
        {
            _knob.Background = Family.Brush(_ink.On ? ColourRole.TextOnAccent : ColourRole.Control);
            _knob.BorderBrush = _ink.On ? null : Family.Brush(ColourRole.ControlStrongStroke);
            _knob.BorderThickness = new Thickness(_ink.On ? 0 : FamilyShape.Hairline);
            _knob.CornerRadius = new CornerRadius(FamilyShape.Radius - FamilyShape.Hairline);
            Put(_knob, knob);
        }

        if (plan.Glyph is { } glyph)
        {
            _glyph.Glyph = _ink.Glyph;
            _glyph.FontSize = _glyph.Width = _glyph.Height = glyph.Width;
            _glyph.Foreground = Family.Brush(!_ink.On || !plan.OnLamp ? _ink.GlyphRole : plan.Knob is null ? ColourRole.TextOnAccent : ColourRole.Accent);
            Put(_glyph, glyph);
        }

        Put(_line, plan.Line ?? default);
        Write(_name, plan.Name, _ink.On && plan.Whole ? ColourRole.TextOnAccent : _ink.Name);
        Write(_trouble, plan.Trouble, _ink.Trouble);
    }

    private void Write(TextBlock block, ToggleText? text, ColourRole role)
    {
        if (text is null)
        {
            return;
        }

        Family.Step(block, MeterSteps.Of(text.Step));
        block.Text = text.Text;
        block.Foreground = Family.Brush(role);
        block.TextAlignment = text.AtEnd ? TextAlignment.Right : text.Centred ? TextAlignment.Center : TextAlignment.Left;
        block.TextWrapping = TextWrapping.NoWrap;
        block.TextTrimming = TextTrimming.None;
        block.MaxLines = text.Lines;
        Put(block, text.Box);
    }
}
