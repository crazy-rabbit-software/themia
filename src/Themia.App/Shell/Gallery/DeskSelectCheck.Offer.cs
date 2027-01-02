#if DEBUG
using Themia.App.Shell.Motion;
using Themia.Core.Desktop;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-25125] An area drawn on empty desktop: its menu opened for real, the pointer moved away from it, back, and away for good.</summary>
internal static partial class DeskSelectCheck
{
    private static async Task CheckOfferAsync(DesktopWindow surface, StandInDesktop stand, CheckReport report, string outPath)
    {
        var metrics = surface.Metrics;
        var (from, to) = (new Point(metrics.Width * 0.05, metrics.Height * 0.66), new Point(metrics.Width * 0.25, metrics.Height * 0.86));
        foreach (var moving in new[] { true, false })
        {
            var was = SystemMotion.Wanted;
            SystemMotion.Want(moving);
            try
            {
                var opened = surface.DebugDrawArea(from, to);
                for (var i = 0; i < 100 && surface.DebugOffer.Menu is not { Width: > 0 }; i++)
                {
                    await Task.Delay(20).ConfigureAwait(true);
                }

                if (!opened || surface.DebugOffer.Menu is not { } menu)
                {
                    report.Expect(false, $"[S-25125] a drawn area's menu did not open (said so: {opened})");
                    continue;
                }

                surface.DebugOfferAtMenu();
                var animates = SystemMotion.AnimationsEnabled;
                (double Menu, double? Band) At(double away)
                {
                    surface.OfferPointerAt(new Point(menu.X - away, menu.Y + (menu.Height / 2)));
                    var now = surface.DebugOffer;
                    return (now.Ground, now.Band);
                }

                var near = At(OfferFade.Near / 2);
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".offer-near.png"), Scope).ConfigureAwait(true);
                var leaving = At((OfferFade.Near + OfferFade.Far) / 2);
                if (moving)
                {
                    await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".offer-leaving.png"), Scope).ConfigureAwait(true);
                }

                var back = At(0);
                _ = At(OfferFade.Far + 1);
                await stand.ReadyAsync("the drawn area's menu gone").ConfigureAwait(true);
                for (var i = 0; i < 100 && surface.MenuOpen; i++)
                {
                    await Task.Delay(20).ConfigureAwait(true);
                }

                var gone = surface.DebugOffer;
                var half = animates ? 0.5 : 1;
                var ok = near == (1, 1) && Math.Abs(leaving.Menu - half) < 0.01 && leaving.Band == leaving.Menu && back == (1, 1)
                    && gone is { Menu: null, Band: null } && !surface.MenuOpen;
                report.Expect(ok, $"[S-25125] a drawn area's menu, animations {animates}: menu and band near {near}, leaving {leaving}, back {back}; away: menu open {surface.MenuOpen}, band {gone.Band?.ToString() ?? "gone"}");
            }
            finally
            {
                SystemMotion.Want(was);
            }
        }
    }
}
#endif
