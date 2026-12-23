using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-21180] An <see cref="AnswerText"/> as a text block, and how wide a <see cref="TextRuler"/> finds it.</summary>
public static class AnswerWords
{
    /// <summary><paramref name="text"/> on <paramref name="step"/> in <paramref name="role"/>, its runs in their own; figures tabular.</summary>
    public static TextBlock Of(AnswerText text, TypeStep step, ColourRole role)
    {
        var block = Family.Text(step, role);
        Family.Figures(block);
        Write(block, text, step, role);
        return block;
    }

    /// <summary>Write <paramref name="text"/> into a block of the family's, whatever it said before.</summary>
    public static void Write(TextBlock block, AnswerText text, TypeStep step, ColourRole role)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(text);
        Family.Step(block, step);
        block.TextTrimming = TextTrimming.None;
        block.Inlines.Clear();
        foreach (var run in text.Runs)
        {
            block.Inlines.Add(Family.Run(run.On(step), run.Role ?? role, run.Text));
        }
    }

    /// <summary>How wide <paramref name="text"/> is on <paramref name="step"/> (<see cref="AnswerMeasure"/>): its runs one after another.</summary>
    public static double Width(TextRuler ruler, AnswerText text, TypeStep step)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        ArgumentNullException.ThrowIfNull(text);
        var width = 0.0;
        foreach (var run in text.Runs)
        {
            width += ruler.Wide(run.Text, run.On(step));
        }

        return width;
    }
}
