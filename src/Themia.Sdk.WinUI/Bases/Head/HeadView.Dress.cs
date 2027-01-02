using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Sdk.Kit;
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
        foreach (var button in ToolLine.In(_trail).Append(_search).Append(_chevron))
        {
            if (!button.Opacity.Equals(seen))
            {
                button.Opacity = seen;
            }
        }
    }

    /// <summary>[S-25026] A glyph that stands for the title, in its colour.</summary>
    private FontIcon Inked(FontIcon glyph)
    {
        glyph.Foreground = _dress.Colour ?? glyph.Foreground;
        return glyph;
    }
}
