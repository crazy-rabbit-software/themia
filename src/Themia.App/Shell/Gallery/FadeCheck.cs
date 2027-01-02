#if DEBUG
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25024] Debug only: <c>--check fade &lt;out.txt&gt;</c>. Widgets fading unused on a real host and surface off-screen, with the time it really takes:
/// when they fade, what brings each one back, what keeps it, and that no timer runs once nothing is due. A picture of each state beside the report.
/// </summary>
internal static class FadeCheck
{
    private static readonly string[] Kinds = ["clock", "date", "fence", "calendarAgenda"];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        "fade",
        "<out.txt>",
        """
        widgets fading while nobody uses them, on a real host and surface off-screen: when, what brings them back or keeps
        them, and that no timer runs once nothing is due; PASS or FAIL, with pictures [S-25024]
        """,
        run => RunAsync(new CheckReport("fade-check", run.PathArg(0)), Path.GetDirectoryName(run.PathArg(0))!));

    private static async Task<int> RunAsync(CheckReport report, string folder)
    {
        try
        {
            using var desk = await FirstDragCheck.Desk.StartAsync([.. Kinds.Select(k => ModuleCatalog.Of(new WidgetId(k)))]).ConfigureAwait(true);
            var (host, surface) = (desk.Host, desk.Surface);
            WidgetCard[] cards = [.. desk.Cards.Select(c => c.Card)];
            string Seen() => string.Join(", ", desk.Cards.Select(c => $"{c.Kind.Id.Value} {c.Card.Opacity:0.00}"));
            static bool At(WidgetCard card, double opacity) => Math.Abs(card.Opacity - opacity) < 0.005;
            bool All(double opacity) => cards.All(c => At(c, opacity));
            bool Only(WidgetCard whole, double faded) => cards.All(c => At(c, ReferenceEquals(c, whole) ? 1 : faded));
            async Task PictureAsync(string name)
            {
                await RenderSettle.IdleAsync().ConfigureAwait(true);
                await RenderPng.SaveAsync(surface.DebugRoot, Path.Combine(folder, $"fade-{name}.png")).ConfigureAwait(true);
            }

            if (surface.DebugRoot is Panel root)
            {
                // A wallpaper to fade to: a render fixture, not design.
                root.Background = new LinearGradientBrush(
                    [new GradientStop { Color = Windows.UI.Color.FromArgb(255, 30, 110, 190), Offset = 0 }, new GradientStop { Color = Windows.UI.Color.FromArgb(255, 230, 150, 70), Offset = 1 }], 45);
            }

            report.Expect(All(1) && !surface.FadeDueForCheck, "off, nothing fades and nothing is due");

            host.Mutate(s => (s.Design.FadeUnused, s.Design.FadeAfterSeconds) = (true, DesignNumbers.FadeAfter.Min));
            report.Expect(All(1) && surface.FadeDueForCheck, $"switched on, all are whole and one timer waits ({Seen()})");
            await PictureAsync("whole").ConfigureAwait(true);

            var wait = TimeSpan.FromSeconds(DesignNumbers.FadeAfter.Min + 1.5);
            await Task.Delay(wait).ConfigureAwait(true);
            var faded = host.State.Design.FadeStrength;
            report.Expect(All(faded), $"after {DesignNumbers.FadeAfter.Min} s all are at {faded} ({Seen()})");
            report.Expect(!surface.FadeDueForCheck, "nothing is due any more: no timer runs");
            report.Expect(cards.All(c => c.GlidedForCheck == SystemMotion.AnimationsEnabled), "they glide there where anything moves");
            await PictureAsync("faded").ConfigureAwait(true);

            var clock = cards[0];
            surface.FadePointerForCheck(new(clock.Cell.X - IdleFade.Reach + 1, clock.Cell.Y + 10));
            report.Expect(Only(clock, faded) && !clock.GlidedForCheck, $"the pointer close to the clock brings it back at once, it alone ({Seen()})");
            report.Expect(!surface.FadeDueForCheck, "while the pointer rests there no timer runs");
            await PictureAsync("pointer").ConfigureAwait(true);
            surface.FadePointerForCheck(null);
            report.Expect(At(clock, 1) && surface.FadeDueForCheck, "the pointer gone, its time starts");

            // What asks for attention.
            IWidgetSurface date = cards[1];
            date.AskAttention(true);
            report.Expect(At(cards[1], 1) && At(cards[2], faded), $"a widget that warns comes back by itself ({Seen()})");
            await Task.Delay(wait).ConfigureAwait(true);
            report.Expect(Only(cards[1], faded), $"and stays while it warns, the clock fades again ({Seen()})");
            date.AskAttention(false);
            report.Expect(surface.FadeDueForCheck, "it no longer warns: its time starts");

            host.SetEditMode(true);
            report.Expect(All(1) && !surface.FadeDueForCheck, $"in edit mode all are whole and nothing is due ({Seen()})");
            host.Select(cards[3].Model.Id);
            host.SetNeverFades([cards[3].Model.Id], never: true);
            host.SetEditMode(false);
            await Task.Delay(wait).ConfigureAwait(true);
            report.Expect(Only(cards[3], faded), $"after edit mode they fade again but for the excepted one ({Seen()})");
            await PictureAsync("excepted").ConfigureAwait(true);

            // A widget held here by a pointer another display has: no event of it comes to this surface.
            var payload = PlacementPayload.FromView(surface.Layout, [clock.Model.Id], PlacementMode.Move, clock.Model.Id)!;
            surface.AimAt(default, payload, dragged: true);
            report.Expect(All(1) && !surface.FadeDueForCheck, $"a widget dragged in from another display brings all back ({Seen()})");
            surface.HideGhost();
            report.Expect(surface.FadeDueForCheck, "it left: their time starts");
            await Task.Delay(wait).ConfigureAwait(true);
            report.Expect(Only(cards[3], faded), $"and they fade again ({Seen()})");

            host.Mutate(s => s.Design.Theme = AppTheme.Light);
            report.Expect(Only(cards[3], faded), $"a change of the design leaves what is faded faded ({Seen()})");
            await PictureAsync("light").ConfigureAwait(true);

            SystemContrast.Held = true;
            host.Mutate(_ => { });
            report.Expect(All(1) && !surface.FadeDueForCheck, $"in a contrast theme nothing is faded ({Seen()})");
            SystemContrast.Held = null;
            host.Mutate(s => s.Design.Animations = false);
            await Task.Delay(wait).ConfigureAwait(true);
            report.Expect(Only(cards[3], faded) && !cards[0].GlidedForCheck, "without animations they are faded at once");

            host.Mutate(s => s.Design.FadeUnused = false);
            report.Expect(All(1) && !surface.FadeDueForCheck, $"switched off, all are whole ({Seen()})");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            SystemContrast.Held = null;
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }
}
#endif
