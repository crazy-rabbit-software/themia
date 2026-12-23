using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>
/// [S-21510] The body of the time frame, drawn: it measures the texts, asks <see cref="TimeFrameLayout"/> what stands where, and puts it
/// there. It decides nothing about sizes or places itself.
/// </summary>
internal sealed partial class TimeFace : PlacedPanel
{
    private readonly List<TextBlock> _texts = [];
    private readonly List<FontIcon> _glyphs = [];
    private readonly List<Border> _bars = [];
    private readonly TextBlock _figure = Family.Text(FamilyType.Caption);
    private readonly RunningLineView _running = new();
    private readonly FactRowsView _facts = new();
    private readonly TextRuler _ruler = new();
    private readonly Dictionary<(int Index, bool Answer, TimeButtonLook Look, bool Main), FrameworkElement> _buttons = [];

    private TimeShown? _shown;
    private bool _bare;
    private bool _barred;
    private double _band;

    public TimeFace()
    {
        Family.Figures(_figure);
        _figure.TextTrimming = TextTrimming.None;
    }

    /// <summary>The kind's own table (<see cref="TimeRows.Table"/>), in the box the frame gives it; null: it has none.</summary>
    public FrameworkElement? Table { get; set; }

    /// <summary>Told in the measure pass, before the table is measured, how many whole rows stand and in what box; null: none.</summary>
    public Action<TimeRowsPlan?>? TableLaid { get; set; }

    public bool Bare
    {
        set
        {
            if (_bare != value)
            {
                _bare = value;
                _facts.Bare = value;
                Again();
            }
        }
    }

    /// <summary>Whether the title bar stands beside the body, <paramref name="band"/> high.</summary>
    public void Under(bool barred, double band)
    {
        if ((_barred, _band) != (barred, band))
        {
            (_barred, _band) = (barred, band);
            Again();
        }
    }

    public void Show(TimeShown shown)
    {
        _shown = shown ?? throw new ArgumentNullException(nameof(shown));
        ToolTipService.SetToolTip(this, shown.Tooltip.Length > 0 ? shown.Tooltip : null);
        AutomationProperties.SetName(this, shown.Tooltip.Length > 0 ? shown.Tooltip : $"{shown.Name} {shown.Says ?? shown.Figure}".Trim());
        Again();
    }

    protected override void Lay(double width, double height)
    {
        if (_shown is not { } shown)
        {
            return;
        }

        var plan = TimeFrameLayout.Lay(shown, width, height, new TimeMeasures(Wide, FamilyType.TextScale, _bare, _barred, _band));
        for (var i = 0; i < plan.Bars.Count; i++)
        {
            Bar(plan.Bars[i], i);
        }

        var (text, glyph) = (0, 0);
        foreach (var part in plan.Texts)
        {
            if (part.Glyph)
            {
                Glyph(part, glyph++);
            }
            else
            {
                Text(part, text++);
            }
        }

        if (plan.Running.Width > 0)
        {
            _running.Show(plan.Share);
            Put(_running, plan.Running);
        }

        Figure(shown, plan);
        Buttons(plan);
        Rows(plan);
    }

    /// <summary>A text's width with the space at its end, which a text block leaves out of its own: a unit ends with the one before the next digits.</summary>
    private double Wide(string text, double size, bool strong)
    {
        var step = StepOf(size, strong);
        return text.EndsWith(TimeFigure.Space) ? _ruler.Wide(text + "|", step) - _ruler.Wide("|", step) + 1 : _ruler.Wide(text, step);
    }

    private void Rows(TimePlan plan)
    {
        var table = plan.Listed is { Table: > 0 };
        TableLaid?.Invoke(table ? plan.Rows : null);
        if (plan.Rows is not { } laid || plan.Listed is not { } listed)
        {
            return;
        }

        if (table)
        {
            if (Table is { } own)
            {
                Put(own, laid.Box);
            }

            return;
        }

        // The rows keep their own sides, so their box reaches the card's (or its half's) edges.
        var side = CardForms.Side(_bare);
        var over = laid.Over;
        _facts.Show(listed.Facts);
        Put(_facts, new GraphBox(laid.Box.X - side, laid.Box.Y + over, laid.Box.Width + (2 * side), laid.Box.Height - over));
    }

    private void Text(TimeText part, int index)
    {
        if (index == _texts.Count)
        {
            var made = Family.Text(FamilyType.Caption);
            Family.Figures(made);
            _texts.Add(made);
        }

        var block = _texts[index];
        Family.Step(block, StepOf(part.Size, part.Strong));
        block.Foreground = Family.Brush(part.Role);
        block.Text = part.Text;
        block.TextWrapping = part.Wraps ? TextWrapping.Wrap : TextWrapping.NoWrap;
        block.TextTrimming = part.Cuts ? TextTrimming.CharacterEllipsis : TextTrimming.None;
        block.TextAlignment = part.Align switch { TimeAlign.Middle => TextAlignment.Center, TimeAlign.End => TextAlignment.Right, _ => TextAlignment.Left };
        Put(block, part.Box);
    }

    private void Glyph(TimeText part, int index)
    {
        if (index == _glyphs.Count)
        {
            _glyphs.Add(Family.Glyph(part.Text));
        }

        var icon = _glyphs[index];
        icon.Glyph = part.Text;
        icon.Foreground = Family.Brush(part.Role);
        Put(icon, part.Box);
    }

    private void Bar(TimeBar part, int index)
    {
        if (index == _bars.Count)
        {
            _bars.Add(new Border { IsHitTestVisible = false });
        }

        var bar = _bars[index];
        bar.Background = Family.Brush(part.Role);
        bar.Opacity = part.Opacity;
        bar.CornerRadius = Family.Round(part.Box.Width, part.Box.Height);
        Put(bar, part.Box);
    }

    /// <summary>The figure's line box round its digits' box: its baseline on the digits' foot, its first digit's ink on the edge.</summary>
    private void Figure(TimeShown shown, TimePlan plan)
    {
        if (plan.Size <= 0)
        {
            return;
        }

        var step = TimeSteps.Of(plan.Size);
        Family.Step(_figure, step);
        _figure.Foreground = Family.Brush(shown.Dim ? ColourRole.TextSecondary : ColourRole.TextPrimary);
        _figure.Inlines.Clear();
        foreach (var run in plan.Runs)
        {
            _figure.Inlines.Add(run.Unit ? Family.Run(StepOf(TimeSteps.Unit(plan.Size), false), ColourRole.TextSecondary, run.Text) : new Run { Text = run.Text });
        }

        var bearing = plan.Size switch { >= 68 => 2, >= 40 => 1, _ => 0 };
        var over = Math.Round((step.LineHeight * LineInk.FaceBaseline) - plan.Figure.Height);
        Put(_figure, new GraphBox(plan.Figure.X - bearing, plan.Figure.Y - over, plan.Figure.Width + (2 * bearing), step.LineHeight));
    }

    private TimeAction Of(TimeButton button) => (button.Answer ? _shown!.Answers : _shown!.Actions)[button.Index];

    private void Buttons(TimePlan plan)
    {
        foreach (var button in plan.Buttons)
        {
            var (index, answer, action) = (button.Index, button.Answer, Of(button));
            var key = (index, answer, button.Look, action.Main);
            if (!_buttons.TryGetValue(key, out var element))
            {
                element = _buttons[key] = TimeButtons.Make(action, button.Look, () => Press(index, answer));
            }

            TimeButtons.Tell(element, action, button.Look);
            if (element is Button pressed)
            {
                (pressed.Width, pressed.Height) = (button.Box.Width, button.Box.Height);
            }

            Put(element, button.Box);
        }
    }

    private void Press(int index, bool answer)
    {
        var actions = answer ? _shown?.Answers : _shown?.Actions;
        if (actions is not null && index < actions.Count && actions[index].Enabled)
        {
            actions[index].Run();
        }
    }

    private static TypeStep StepOf(double size, bool strong) => strong ? TimeSteps.Of(size) : size switch
    {
        <= FamilyType.CaptionSize => FamilyType.Caption,
        <= FamilyType.BodySize => FamilyType.Body,
        _ => FamilyType.Regular(TimeSteps.Of(size)),
    };
}
