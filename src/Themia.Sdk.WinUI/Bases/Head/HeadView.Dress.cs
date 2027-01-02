using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>[S-25025]..[S-25027] The title bar as the widget is set: its title's font and colour, and buttons that wait for the pointer.</summary>
public sealed partial class HeadView
{
    private TitleDress _dress = TitleDress.Plain;

    /// <summary>[S-25027] The widget is used now (<see cref="ITitleBar.Used"/>).</summary>
    private bool _used;

    /// <summary>The buttons are not seen now.</summary>
    private bool _buttonsRest;

    /// <summary>The title's own font came or went: what was decided by its width is decided again.</summary>
    internal event Action? Refaced;

    /// <inheritdoc/>
    public void Dress(TitleDress dress)
    {
        ArgumentNullException.ThrowIfNull(dress);
        if (_dress == dress)
        {
            return;
        }

        var (was, _) = (_dress, _dress = dress);
        _tabs?.Dress(dress);
        if (!ReferenceEquals(was.Colour, dress.Colour))
        {
            _title.Foreground = dress.Colour ?? Family.Brush(ColourRole.TextPrimary);
            if (_icon is not null)
            {
                _icon.Foreground = _title.Foreground;
            }

            _marked = string.Empty;
            InvalidateMeasure();
        }

        if (!string.Equals(was.Font?.Source, dress.Font?.Source, StringComparison.Ordinal))
        {
            if (dress.Font is { } font)
            {
                _title.FontFamily = font;
            }
            else
            {
                _title.ClearValue(TextBlock.FontFamilyProperty);
            }

            _widths.Clear();
            _marked = string.Empty;
            InvalidateMeasure();
            Refaced?.Invoke();
        }

        ShowButtons();
    }

    /// <inheritdoc/>
    public bool Used
    {
        set
        {
            _used = value;
            ShowButtons();
        }
    }

    /// <summary>
    /// [S-25027] The buttons seen or not. Only ever that: they keep their room, so the title stands where it does, and take a press, a finger's too.
    /// A search or a rename open keeps them, the cross is the way out of it. What says something (a figure, a problem's mark, an alarm's switch) is no button.
    /// </summary>
    private void ShowButtons()
    {
        var rest = _dress.ButtonsOnHover && !_used && _box is null;
        if (!rest && !_buttonsRest)
        {
            return;
        }

        _buttonsRest = rest;
        var seen = rest ? 0.0 : 1.0;
        IEnumerable<UIElement> buttons = [.. ToolLine.In(_trail), _search, _chevron];
        foreach (var button in _tabs is { } tabs ? buttons.Append(tabs.ListButton) : buttons)
        {
            if (!button.Opacity.Equals(seen))
            {
                button.Opacity = seen;
            }
        }
    }

    /// <summary>[S-25025] How wide <paramref name="name"/> is on <paramref name="step"/> in <paramref name="font"/>, the title's own; null: in the card's.</summary>
    internal static double Wide(string name, TypeStep step, FontFamily? font)
    {
        if (font is null)
        {
            return ItemRuler.Measure.Wide(name, step);
        }

        var copy = new TextBlock { Text = name, FontSize = step.FontSize, FontWeight = step.SemiBold ? FontWeights.SemiBold : FontWeights.Normal, FontFamily = font };
        copy.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(copy.DesiredSize.Width);
    }

    /// <summary>[S-25026] A glyph that stands for the title, in its colour.</summary>
    private FontIcon Inked(FontIcon glyph)
    {
        glyph.Foreground = _dress.Colour ?? glyph.Foreground;
        return glyph;
    }
}
