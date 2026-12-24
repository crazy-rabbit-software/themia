using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Habits;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>[S-21930] How the habit widgets write a sentence that holds a figure ("3/5 today", "59 % in 30 days"): the figure strong, the words quiet.</summary>
public static class HabitWriting
{
    /// <summary>A text for such a sentence.</summary>
    public static TextBlock Block(TypeStep step)
    {
        var block = Family.Text(step);
        Family.Figures(block);
        return block;
    }

    /// <summary>Write <paramref name="sentence"/> into <paramref name="block"/> on <paramref name="step"/>.</summary>
    public static void Write(TextBlock block, FactValue sentence, TypeStep step)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(sentence);
        block.Inlines.Clear();
        foreach (var piece in sentence.Pieces)
        {
            block.Inlines.Add(piece.Quiet
                ? Family.Run(step, ColourRole.TextSecondary, piece.Text)
                : Family.Run(step with { SemiBold = true }, ColourRole.TextPrimary, piece.Text));
        }
    }

    /// <summary>How wide <paramref name="sentence"/> is, as <see cref="Write"/> draws it.</summary>
    public static double Wide(TextRuler ruler, FactValue sentence, TypeStep step)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        ArgumentNullException.ThrowIfNull(sentence);
        return sentence.Pieces.Sum(piece => ruler.Wide(piece.Text, piece.Quiet ? step : step with { SemiBold = true }));
    }

    /// <summary>
    /// [S-21933] Write a small card's figure as large as <paramref name="widest"/>, its widest wording, stands whole on its line; false where that is under
    /// the least legible size, and nothing is written.
    /// </summary>
    public static bool Write(TextRuler ruler, TextBlock block, HabitLines lines, FactValue said, FactValue widest)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (HabitFigure.Step(lines.Step, Wide(ruler, widest, lines.Step), lines.Room) is not { } step)
        {
            return false;
        }

        Family.Step(block, step);
        Write(block, said, step);
        block.TextAlignment = lines.Centred ? TextAlignment.Center : TextAlignment.Left;
        return true;
    }

    /// <summary>
    /// How much wider the figure <paramref name="said"/> can become (<paramref name="most"/>: "100%", "5/5"): a part beside it stands or goes by the
    /// card's width, never by today's number.
    /// </summary>
    public static double Slack(TextRuler ruler, string said, string most, TypeStep step)
    {
        ArgumentNullException.ThrowIfNull(ruler);
        return Math.Max(0, ruler.Wide(most, step with { SemiBold = true }) - ruler.Wide(said, step with { SemiBold = true }));
    }
}
