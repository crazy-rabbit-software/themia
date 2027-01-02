using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Faces;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Faces;

/// <summary>
/// [S-21472] A face drawn: the lines a pure plan states (<see cref="FaceLine"/>), each a text where the plan stands it, and beside them the parts that are
/// no text (a dial, leaves). It decides nothing and measures only what the plan asks (<see cref="Wide"/>).
/// </summary>
public sealed partial class FacePanel : PlacedPanel
{
    private readonly TextRuler _ruler = new(boxed: true);
    private readonly List<TextBlock> _texts = [];
    private readonly List<FaceLine?> _drawn = [];
    private IReadOnlyList<FaceLine> _lines = [];
    private IReadOnlyList<(FrameworkElement Part, GraphBox Box)> _others = [];

    /// <summary>The width of a text on a step as it is drawn, its figures all of one width.</summary>
    public double Wide(string text, TypeStep step) => _ruler.Wide(text, step);

    /// <summary>
    /// Draw <paramref name="lines"/> and stand <paramref name="others"/> in their boxes; a part no longer named is not drawn. <paramref name="tip"/>: what a
    /// line leaves unsaid, for who points at it and for a screen reader, asked with whether the line is cut ([S-25142]).
    /// </summary>
    public void Show(IReadOnlyList<FaceLine> lines, IReadOnlyList<(FrameworkElement Part, GraphBox Box)>? others = null, Func<FaceLine, bool, string?>? tip = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        _lines = lines;
        _others = others ?? [];
        for (var i = 0; i < lines.Count; i++)
        {
            if (i == _texts.Count)
            {
                // [S-24896] The plan gave the text its size from the box: Windows' own text size on top of it would cut the time.
                var text = new TextBlock { TextWrapping = TextWrapping.NoWrap, IsTextScaleFactorEnabled = false };
                Family.Figures(text);
                _texts.Add(text);
                _drawn.Add(null);
            }

            if (!lines[i].Same(_drawn[i]))
            {
                Set(_texts[i], lines[i]);
                _drawn[i] = lines[i];
            }

            Tell(_texts[i], tip?.Invoke(lines[i], _texts[i].TextTrimming != TextTrimming.None));
        }

        Again();
    }

    /// <summary>[S-25142] The tip of a line, which a screen reader says after the line itself; null: the line alone.</summary>
    private static void Tell(TextBlock text, string? tip)
    {
        if (ToolTipService.GetToolTip(text) as string != tip)
        {
            ToolTipService.SetToolTip(text, tip);
            AutomationProperties.SetHelpText(text, tip ?? string.Empty);
        }
    }

    private void Set(TextBlock text, FaceLine line)
    {
        Family.Step(text, line.Step);
        text.TextAlignment = line.Place switch
        {
            FacePlace.Middle => TextAlignment.Center,
            FacePlace.End => TextAlignment.Right,
            _ => TextAlignment.Left,
        };

        // Only a name longer than its card is cut; every other line was chosen because it fits.
        text.TextTrimming = !line.Figure && FaceRules.Wide(line.Runs, Wide) > line.Width ? TextTrimming.CharacterEllipsis : TextTrimming.None;
        text.Inlines.Clear();
        foreach (var run in line.Runs)
        {
            text.Inlines.Add(Family.Run(run.Step, run.Role, run.Text));
        }
    }

    protected override void Lay(double width, double height)
    {
        foreach (var (part, box) in _others)
        {
            Put(part, box);
        }

        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            Put(_texts[i], new GraphBox(line.X - line.Reach.Start, line.TextTop, line.Width + line.Reach.Start + line.Reach.End, line.Step.LineHeight));
        }
    }
}
