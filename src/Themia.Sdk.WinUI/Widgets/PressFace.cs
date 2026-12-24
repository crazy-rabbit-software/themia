using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>[S-21053] How a round button is drawn.</summary>
internal enum DiscLook
{
    /// <summary>No button: the glyph stands bare.</summary>
    None,

    /// <summary>Filled in the accent.</summary>
    On,

    /// <summary>A line in the colour Windows draws its own switch with while it is off.</summary>
    Off,

    /// <summary>A quiet fill and no line: not read yet.</summary>
    Waiting,
}

/// <summary>[S-21053] What a pressed card's parts are drawn with; where they stand is the plan's.</summary>
/// <param name="Plate">[S-21059] The ground this state brings on a Transparent card: it says something in a colour no wallpaper is sure to carry; null: none.</param>
internal sealed record PressInk(string Glyph, ColourRole GlyphRole, DiscLook Disc = DiscLook.None, ColourRole Name = ColourRole.TextPrimary, ColourRole Fact = ColourRole.TextSecondary, bool? SwitchOn = null, ColourRole? Plate = null);

/// <summary>
/// [S-21050] Draws a pressed card's plan (<see cref="PressPlan"/>): the kind's own layout says where its parts stand, asked with the drawn
/// letters' widths. It takes no pointer: the whole card is the button, the switch on it too.
/// </summary>
internal sealed partial class PressFace : PlacedPanel
{
    /// <summary>[S-18690] What the switch's template stands over and under its 20 track.</summary>
    private const double SwitchTemplateAbove = 10, SwitchTemplateBelow = 8;

    /// <summary>[S-21053] The switch's outline while its state is not read yet.</summary>
    private const double WaitingOutline = 0.45;

    private readonly Border _plate = new() { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius) };
    private readonly Border _disc = new();
    private readonly FontIcon _glyph = Family.Glyph(string.Empty);
    private readonly TextBlock _name = Family.Text(FamilyType.Caption);
    private readonly TextBlock _fact = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly FontIcon _warning = Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);
    private readonly FactRowsView _rows = new();
    private readonly RunningLineView _run = new();
    private readonly ToggleSwitch _switch = new()
    {
        OnContent = string.Empty,
        OffContent = string.Empty,
        MinWidth = 0,
        Width = SwitchLayout.Width,
        MinHeight = 0,
        Margin = new Thickness(0, -SwitchTemplateAbove, 0, -SwitchTemplateBelow),
        VerticalAlignment = VerticalAlignment.Center,
        AllowFocusOnInteraction = false,
        IsTabStop = false,
    };

    private readonly Border _waiting = new()
    {
        BorderThickness = new Thickness(FamilyShape.Hairline),
        CornerRadius = Family.Round(SwitchLayout.Width, SwitchLayout.Height),
        Opacity = WaitingOutline,
    };

    private readonly TextRuler _ruler = new();
    private bool _bare;
    private Func<double, double, PressMeasures, PressPlan>? _layout;
    private (double Width, double Height, PressPlan Plan)? _laid;
    private PressInk _ink = new(string.Empty, ColourRole.TextPrimary);

    public PressFace()
    {
        IsHitTestVisible = false;
        _waiting.BorderBrush = Family.Brush(ColourRole.ControlStrongStroke);

        // Whichever of the two is shown first: the glyph stands on its button.
        Canvas.SetZIndex(_glyph, 1);
        Canvas.SetZIndex(_plate, -1);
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
                _laid = null;
                Again();
            }
        }
    }

    /// <summary>[S-21059] The plate is a ground: on it the parts keep a card's inset.</summary>
    private bool Plated => _bare && _ink.Plate is not null;

    /// <summary>Draw what <paramref name="layout"/> plans for the box, with <paramref name="ink"/>.</summary>
    public void Show(Func<double, double, PressMeasures, PressPlan> layout, PressInk ink)
    {
        _layout = layout;
        _ink = ink;
        _laid = null;
        Again();
    }

    /// <summary>[S-21065] The line at the foot runs out from <paramref name="share"/> now to nothing in <paramref name="left"/>, where the plan has one.</summary>
    public void RunOut(double share, TimeSpan left) => _run.RunOut(share, left);

    /// <summary>[S-21065] The line at the foot stands at <paramref name="share"/>: a render's.</summary>
    public void Stand(double share) => _run.Show(share, ColourRole.Critical);

    protected override void Lay(double width, double height)
    {
        if (_layout is not { } layout)
        {
            return;
        }

        // The parts are written on a new size or new words only, else placed: writing in every pass would ask for the next one.
        var fresh = _laid is not { } laid || laid.Width != width || laid.Height != height;
        var plan = fresh ? layout(width, height, new PressMeasures(Wide, _bare && !Plated)) : _laid!.Value.Plan;
        _laid = (width, height, plan);
        if (fresh)
        {
            Write(plan);
        }

        if (Plated)
        {
            Put(_plate, new GraphBox(0, 0, width, height));
        }

        if (plan.Mark is { } mark)
        {
            if (_ink.Disc != DiscLook.None)
            {
                Put(_disc, mark);
            }

            Put(_glyph, mark);
        }

        Put(_name, plan.Name?.Box ?? default);
        Put(_fact, plan.Fact?.Box ?? default);
        Put(_warning, plan.Warning ?? default);
        Put(_ink.SwitchOn is null ? _waiting : _switch, plan.Switch ?? default);
        Put(_rows, plan.Rows ?? default);
        Put(_run, plan.Run ?? default);
    }

    /// <summary>What the parts say and how they are coloured.</summary>
    private void Write(PressPlan plan)
    {
        if (Plated && _ink.Plate is { } plate)
        {
            _plate.Background = Family.Brush(plate);
        }

        if (plan.Mark is { } mark)
        {
            Paint(mark);
            _glyph.Glyph = _ink.Glyph;
            _glyph.Foreground = Family.Brush(_ink.GlyphRole);

            // A round button smaller than its least (a card of 20 at a larger widget scale) takes its glyph with it: neither is cut.
            _glyph.FontSize = _glyph.Width = _glyph.Height = FamilyShape.Icon * Math.Min(1, Math.Min(mark.Width, mark.Height) / (_ink.Disc == DiscLook.None ? FamilyShape.Icon : PressLayout.LowDisc));
        }

        Write(_name, plan.Name, _ink.Name);
        Write(_fact, plan.Fact, _ink.Fact);
        if (_ink.SwitchOn is { } on && _switch.IsOn != on)
        {
            _switch.IsOn = on;
        }

        if (plan.Rows is not null)
        {
            _rows.Bare = _bare && !Plated;
            _rows.Show(plan.RowsShown);
        }
    }

    private void Paint(GraphBox box)
    {
        _disc.Background = _ink.Disc switch { DiscLook.On => Family.Brush(ColourRole.Accent), DiscLook.Waiting => Family.Brush(ColourRole.Subtle), _ => null };
        _disc.BorderBrush = _ink.Disc == DiscLook.Off ? Family.Brush(ColourRole.ControlStrongStroke) : null;
        _disc.BorderThickness = new Thickness(_ink.Disc == DiscLook.Off ? FamilyShape.Hairline : 0);
        _disc.CornerRadius = Family.Round(box.Width, box.Height);
    }

    private void Write(TextBlock block, PressText? text, ColourRole role)
    {
        if (text is null)
        {
            return;
        }

        Family.Step(block, PressMeasures.StepOf(text.Step));
        block.Text = text.Text;
        block.Foreground = Family.Brush(role);
        block.TextAlignment = text.Centred ? TextAlignment.Center : TextAlignment.Left;
        block.TextWrapping = TextWrapping.NoWrap;
        block.TextTrimming = TextTrimming.None;
        block.MaxLines = text.Lines;
    }

    private double Wide(string text, PressStep step) => _ruler.Wide(text, PressMeasures.StepOf(step));
}
