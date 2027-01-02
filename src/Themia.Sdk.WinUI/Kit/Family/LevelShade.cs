using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-25146] The shadow under what a level colours where no card is under it: the same words in <see cref="ColourRole.InkShadow"/>, cast as a desktop
/// icon's name casts its own (<see cref="WallpaperLabel"/>), so orange and red read on any wallpaper without a ground. Only the coloured words of a
/// text have one (<see cref="ColourRoles.IsShaded"/>). Made when it is first needed, and it takes no room: it stands in its text's own box.
/// Two texts, not a composition shadow, so a render shows it.
/// </summary>
internal sealed class LevelShade
{
    private TextBlock? _under;

    /// <summary>
    /// The shadow of <paramref name="over"/>, which says <paramref name="runs"/>, for its parent to lay in the same box behind it; null where it has
    /// none: on a card (not <paramref name="bare"/>), or with nothing coloured in it.
    /// </summary>
    public TextBlock? Of(TextBlock over, IEnumerable<(TypeStep Step, ColourRole Role, string Text)> runs, bool bare)
    {
        ArgumentNullException.ThrowIfNull(over);
        ArgumentNullException.ThrowIfNull(runs);
        var said = bare ? runs.ToList() : [];
        if (!said.Any(r => ColourRoles.IsShaded(r.Role)))
        {
            return null;
        }

        if (_under is null)
        {
            _under = Family.Text(FamilyType.Caption, ColourRole.InkShadow);
            _under.IsHitTestVisible = false;
            _under.RenderTransform = new TranslateTransform { X = FamilyShape.TextShadowOffset, Y = FamilyShape.TextShadowOffset };
            AutomationProperties.SetAccessibilityView(_under, AccessibilityView.Raw);
            Canvas.SetZIndex(_under, -1);
            Family.Figures(_under);
        }

        // The line is the text's, whatever steps its runs stand on: a shadow a few DIPs higher would move the bar with it.
        (_under.FontSize, _under.LineHeight, _under.LineStackingStrategy) = (over.FontSize, over.LineHeight, over.LineStackingStrategy);
        (_under.TextAlignment, _under.TextTrimming, _under.TextWrapping) = (over.TextAlignment, over.TextTrimming, over.TextWrapping);
        (_under.HorizontalAlignment, _under.VerticalAlignment) = (over.HorizontalAlignment, over.VerticalAlignment);
        _under.Inlines.Clear();
        foreach (var (step, role, text) in said)
        {
            _under.Inlines.Add(Family.Run(step, ColourRoles.IsShaded(role) ? ColourRole.InkShadow : ColourRole.Clear, text));
        }

        return _under;
    }

    /// <summary>The same, stood in the <paramref name="box"/> that holds <paramref name="over"/>, or taken away.</summary>
    public void Stand(Grid box, TextBlock over, IEnumerable<(TypeStep Step, ColourRole Role, string Text)> runs, bool bare)
    {
        ArgumentNullException.ThrowIfNull(box);
        var under = Of(over, runs, bare);
        if (under is not null && !box.Children.Contains(under))
        {
            box.Children.Insert(0, under);
        }

        if (_under is not null)
        {
            _under.Visibility = under is null ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
