using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>[S-21050] What a pressed card's parts are drawn with; where they stand is the plan's.</summary>
/// <param name="Plate">[S-21059] The ground this state brings on a Transparent card: it says something in a colour no wallpaper is sure to carry; null: none.</param>
internal sealed record PressInk(string Glyph, ColourRole GlyphRole, ColourRole Name = ColourRole.TextPrimary, ColourRole Fact = ColourRole.TextSecondary, ColourRole? Plate = null);

/// <summary>
/// [S-21050] Draws a pressed card's plan (<see cref="PressPlan"/>): the kind's own layout says where its parts stand, asked with the drawn
/// letters' widths. It takes no pointer: the whole card is the button.
/// </summary>
internal sealed partial class PressFace : PlacedPanel
{
    private readonly Border _plate = new() { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius) };
    private readonly FontIcon _glyph = Family.Glyph(string.Empty);
    private readonly TextBlock _name = Family.Text(FamilyType.Caption);
    private readonly TextBlock _fact = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly FactRowsView _rows = new();
    private readonly RunningLineView _run = new();
    private readonly TextRuler _ruler = new();
    private bool _bare;
    private Func<double, double, PressMeasures, PressPlan>? _layout;
    private (double Width, double Height, PressPlan Plan)? _laid;
    private PressInk _ink = new(string.Empty, ColourRole.TextPrimary);

    public PressFace()
    {
        IsHitTestVisible = false;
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
            Put(_glyph, mark);
        }

        Put(_name, plan.Name?.Box ?? default);
        Put(_fact, plan.Fact?.Box ?? default);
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
            _glyph.Glyph = _ink.Glyph;
            _glyph.Foreground = Family.Brush(_ink.GlyphRole);

            _glyph.FontSize = _glyph.Width = _glyph.Height = PressLayout.Glyph(mark);
        }

        Write(_name, plan.Name, _ink.Name);
        Write(_fact, plan.Fact, _ink.Fact);
        if (plan.Rows is not null)
        {
            _rows.Bare = _bare && !Plated;
            _rows.Show(plan.RowsShown);
        }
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
