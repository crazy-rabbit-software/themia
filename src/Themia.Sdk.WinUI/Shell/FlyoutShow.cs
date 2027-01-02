using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Core.Shell;

namespace Themia.App.Shell;

/// <summary>
/// [S-25165] The one way a menu or a flyout is opened from code: Windows refuses one now and then (E_FAIL, seen among hundreds opened one after
/// another), which is tried again on the next frame and then left, with a line in the log. It never brings Themia down.
/// </summary>
public static class FlyoutShow
{
    private const string Scope = "flyout";

    /// <summary>Open <paramref name="flyout"/> at <paramref name="target"/>; without <paramref name="options"/> where its own placement says. <paramref name="gaveUp"/>: it never came, so it never closes either.</summary>
    public static void At(FlyoutBase flyout, FrameworkElement target, FlyoutShowOptions? options = null, Action? gaveUp = null)
        => At(flyout, () =>
        {
            if (options is null)
            {
                flyout.ShowAt(target);
            }
            else
            {
                flyout.ShowAt(target, options);
            }
        }, gaveUp);

    /// <inheritdoc cref="At(FlyoutBase, FrameworkElement, FlyoutShowOptions?, Action?)"/>
    public static void At(FlyoutBase flyout, DependencyObject target, FlyoutShowOptions options, Action? gaveUp = null)
        => At(flyout, () => flyout.ShowAt(target, options), gaveUp);

    private static void At(FlyoutBase flyout, Action show, Action? gaveUp)
    {
        ArgumentNullException.ThrowIfNull(flyout);
        _ = SecondTry.Run( // ignore: a second try says so itself
            show,
            NextFrame,
            static (ex, last) => Log.Warn(Scope, last ? "Windows did not open a menu on the second try either: given up" : "Windows did not open a menu, tried again on the next frame", ex),
            gaveUp);
    }

    private static void NextFrame(Action then)
    {
        CompositionTarget.Rendering += Drawing;

        void Drawing(object? sender, object args)
        {
            CompositionTarget.Rendering -= Drawing;
            then();
        }
    }
}
