using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Shell;

/// <summary>[S-25028] The card's title bar, dressed as the widget is set.</summary>
internal sealed partial class WidgetCard
{
    private ITitleBar? _titleBar;
    private TitleDress _titleDress = TitleDress.Plain;

    void IWidgetSurface.StandTitle(ITitleBar bar, bool stands)
    {
        if (stands)
        {
            _titleBar = bar;
            bar.Used = TitleUsed;
            bar.Dress(_titleDress);
        }
        else if (ReferenceEquals(_titleBar, bar))
        {
            _titleBar = null;
        }
    }

    /// <summary>[S-25027] The pointer, a finger or the keyboard is in the widget, as its surface says, or something in it asks for attention.</summary>
    internal bool TitleUsed
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                if (_titleBar is { } bar)
                {
                    bar.Used = value;
                }
            }
        }
    }

    /// <param name="ground">What the card paints under its title, as for the widget's own colours ([S-24917]); a list whose items stand on cards of their own ([S-20054]) has the wallpaper there.</param>
    private void DressTitle(CardFill ground)
    {
        var dark = DesignApplier.IsDark;
        var words = Model.TitleColours.IsSet
            ? CardColours.Words(Model.TitleColours, dark, ground.Painted && DrawsSurface ? DesignLook.Ground(ground, dark) : null, DesignApplier.Tone)
            : null;
        _titleDress = new TitleDress(FontOf(Model.TitleFont), words is { } c ? DesignApplier.UserBrush(HexColor.From(c.R, c.G, c.B)) : null, Model.TitleButtonsOnHover);
        _titleBar?.Dress(_titleDress);
    }

    /// <summary>[S-25025] A font as the widget has it: null for the card's, and Windows' own by its name, as the card may be in another.</summary>
    private static FontFamily? FontOf(string value)
        => value.Length == 0 ? null : DesignLook.FontFamilyName(value) is { } name ? new FontFamily(name) : FontFamily.XamlAutoFontFamily;
}
