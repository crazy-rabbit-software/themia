using Microsoft.UI.Xaml.Media;

namespace Themia.App.Widgets;

/// <summary>[S-25025] [S-25026] [S-25027] How a widget's title bar is drawn, as the widget is set: the host's to say, no view's.</summary>
/// <param name="Font">The title's font; null for the card's.</param>
/// <param name="Colour">The title's colour as it reads on the card; null for the theme's.</param>
/// <param name="ButtonsOnHover">Its buttons show only while the widget is used (<see cref="ITitleBar.Used"/>).</param>
public sealed record TitleDress(FontFamily? Font, Brush? Colour, bool ButtonsOnHover)
{
    public static TitleDress Plain { get; } = new(null, null, false);
}

/// <summary>[S-25028] The title bar of a widget, as its card knows it (<see cref="IWidgetSurface.StandTitle"/>).</summary>
public interface ITitleBar
{
    /// <summary>Draw it so from now on.</summary>
    void Dress(TitleDress dress);

    /// <summary>[S-25027] The pointer, a finger or the keyboard is in the widget now, or something in it asks for attention.</summary>
    bool Used { set; }
}
