using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>[S-21186] What an old reading looks like: the warning glyph in the caution colour, and in a title bar since when it holds before it.</summary>
public static class AnswerStale
{
    /// <summary>The glyph alone.</summary>
    public static FontIcon Mark() => Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);

    /// <summary>"From 8:12 AM" and the glyph, for a title bar's right end (<c>HeadView.Trail</c>); the glyph alone where <paramref name="worded"/> says the words have no room. On hover it says it always.</summary>
    public static FrameworkElement Bar(string from, bool worded = true)
    {
        var words = AnswerWords.Of(from, AnswerType.Caption, ColourRole.TextSecondary);
        words.VerticalAlignment = VerticalAlignment.Center;
        var parts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, VerticalAlignment = VerticalAlignment.Center };
        if (worded)
        {
            parts.Children.Add(words);
        }

        parts.Children.Add(Mark());
        ToolTipService.SetToolTip(parts, from);
        return parts;
    }
}
