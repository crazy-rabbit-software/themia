using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Color = Windows.UI.Color;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-822] The brush of a Fluent theme resource in Themia's own theme: what every code-made part
/// draws its text, fills and strokes with (design tokens, never a literal colour). The host owns the
/// design engine (the user's theme and accent, recoloured in place) and installs it here once, first
/// thing; a widget or an SDK part asks this, so it never reaches the host's design state.
/// </summary>
public static class ThemeBrush
{
    private static Func<string, Color, Brush>? _resolve;
    private static Func<ElementTheme>? _theme;
    private static Func<FrameworkElement, string, Brush?>? _on;

    /// <summary>
    /// [S-24779] Themia's own theme now, for a part that is made before it stands under anything (a menu's bar): left to itself it
    /// takes the application's, which is Windows' app mode.
    /// </summary>
    public static ElementTheme Theme => Volatile.Read(ref _theme)?.Invoke() ?? ElementTheme.Default;

    /// <summary>
    /// The shared brush for <paramref name="key"/> (a <c>…Brush</c> resource name such as
    /// <c>TextFillColorSecondaryBrush</c>), or <paramref name="fallback"/> where the theme has none.
    /// The same object for the life of the process: it is recoloured when the theme changes.
    /// </summary>
    public static Brush Of(string key, Color fallback)
        => (Volatile.Read(ref _resolve) ?? throw new InvalidOperationException("no theme brushes installed: the host installs them before any part is drawn"))(key, fallback);

    /// <summary>
    /// [S-24885] <see cref="Of"/> for a part that copies its colour instead of drawing with the brush: as it is on the card <paramref name="element"/> stands on,
    /// whose own colour may ask for the other mode's, or [S-24917] whose widget was given a colour of its own. Ask again when its <c>ActualTheme</c> changes and
    /// when told (<see cref="ICopiesInk"/>). What draws with the brush needs none of this.
    /// </summary>
    public static Brush On(FrameworkElement element, string key, Color fallback)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Volatile.Read(ref _on)?.Invoke(element, key) ?? Of(key, fallback);
    }

    /// <summary>The host's design engine. Once per process.</summary>
    internal static void Install(Func<string, Color, Brush> resolve, Func<ElementTheme> theme, Func<FrameworkElement, string, Brush?> on)
    {
        ArgumentNullException.ThrowIfNull(on);
        ArgumentNullException.ThrowIfNull(resolve);
        ArgumentNullException.ThrowIfNull(theme);
        Volatile.Write(ref _theme, theme);
        Volatile.Write(ref _on, on);
        if (Interlocked.CompareExchange(ref _resolve, resolve, null) is not null)
        {
            throw new InvalidOperationException("the theme brushes are installed once per process");
        }
    }
}

/// <summary>[S-24917] An element that copies a theme colour (<see cref="ThemeBrush.On"/>) instead of drawing with its brush: told when its card's colours changed.</summary>
public interface ICopiesInk
{
    /// <summary>Ask for the colour again.</summary>
    void CopyInk();
}
