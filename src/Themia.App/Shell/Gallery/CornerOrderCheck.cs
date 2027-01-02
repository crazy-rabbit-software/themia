#if DEBUG
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-25120] Nothing of a widget is drawn over one that lies in front of it: two that overlap on a real surface, in every style, in use and in
/// edit mode, neither, the front one and the one behind selected. The front one's picture is held against its picture with nothing behind it.
/// </summary>
internal static class CornerOrderCheck
{
    private const string Scope = "corner-order";
    private const string DisplayId = "check-corners";

    /// <summary>How far in from the front card's edge the picture is read, DIPs: clear of its own marks, which another selection recolours.</summary>
    private const double Inset = 4;

    /// <summary>The roundest card's corner, DIPs: past it what lies behind is rightly seen.</summary>
    private const double Corner = 32;

    /// <summary>How far a channel may be off: what two drawings of one card differ by.</summary>
    private const int Off = 3;

    /// <summary>How far a whole corner's bar may be from its ink, a channel's mean: what a picture's edges and rounding do.</summary>
    private const double InkOff = 24;

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<outDir> [--theme light|dark] [--raster 100]",
        """
        two widgets that overlap on a real surface, in every style, in use and in edit mode, selected and not: nothing of the one behind is
        drawn over the one in front, and a selected one behind shows its corners faintly there; PASS or FAIL, a picture of each [S-25120]
        """,
        run => RunAsync(run.PathArg(0), run.Option("--theme") is "light", run.Option("--raster") is "100"));

    private static async Task<int> RunAsync(string outDir, bool light, bool atHundred)
    {
        Directory.CreateDirectory(outDir);
        var tag = (light ? "light" : "dark") + (atHundred ? "-100" : string.Empty);
        var report = new CheckReport(Scope, Path.Combine(outDir, $"corner-order-{tag}.txt"));
        StandInDesktop? desk = null;
        try
        {
            var state = AppState.CreateDefault();
            var view = state.Views[0];
            view.RemoveAll(_ => true);
            state.Design.Theme = light ? AppTheme.Light : AppTheme.Dark;
            state.Design.Animations = false;
            DesignApplier.Apply(state.Design);
            state.ShowViewOn(DisplayId, view.Id);
            desk = StandInDesktop.Create(Scope, state);
            var (stand, host) = (desk, desk.Host);
            var display = StandInDesktop.Display(DisplayId, StandInDesktop.OffScreen(1920, 1080));
            var surface = atHundred ? desk.AddAtHundred(display) : desk.Add(display);
            desk.UseCheckButton(static () => false);
            desk.Show();
            await stand.ReadyAsync("the surface").ConfigureAwait(true);
            var root = (Panel)surface.DebugRoot;
            root.Background = new SolidColorBrush(light ? Windows.UI.Color.FromArgb(255, 196, 212, 226) : Windows.UI.Color.FromArgb(255, 38, 58, 88));

            // One in front over a corner and two edges of the one behind; a second behind it that only meets the first on an edge.
            var behind = WidgetInstance.Create(new WidgetId("countdown"), new FracRect(0.1, 0.2, 0.3, 0.3));
            var beside = WidgetInstance.Create(new WidgetId("countdown"), new FracRect(0.1, 0.5, 0.3, 0.3));
            var front = WidgetInstance.Create(new WidgetId("header"), new FracRect(0.3, 0.3, 0.4, 0.4));
            void Lay(params WidgetInstance[] widgets) => host.Mutate(
                s =>
                {
                    s.Views[0].RemoveAll(static _ => true);
                    foreach (var it in widgets)
                    {
                        ScratchViews.Place(s.Views[0], it);
                    }
                },
                undo: null);
            WidgetCard Card(WidgetInstance it) => surface.CardFor(it.Id) ?? throw new InvalidOperationException("a widget has no card");

            foreach (var preset in DesignPresets.All)
            {
                host.Mutate(s => DesignPresets.Apply(s.Design, preset.Id), undo: null);
                foreach (var editing in new[] { false, true })
                {
                    foreach (var (who, selected) in new (string, WidgetInstance?)[] { ("none", null), ("front", front), ("behind", behind) })
                    {
                        if (!editing && selected is not null)
                        {
                            continue;
                        }

                        // The front card a plain opaque colour, so what is seen on it is its own or drawn over it.
                        var at = $"{preset.Id}-{(editing ? "edit" : "use")}-{who}";
                        front.Background = new FillChoice();
                        Lay(behind, beside, front);
                        host.SetEditMode(editing);
                        host.Select(selected?.Id);
                        await stand.ReadyAsync(at).ConfigureAwait(true);
                        await RenderHarness.SaveAsync(root, Path.Combine(outDir, $"{at}-{tag}.png"), Scope).ConfigureAwait(true);

                        front.Background = FillChoice.Of(light ? "#FFFFFF" : "#202020", 1);
                        Lay(behind, beside, front);
                        host.Select(selected?.Id);
                        await stand.ReadyAsync(at).ConfigureAwait(true);
                        var png = Path.Combine(outDir, $"{at}-{tag}");
                        await RenderHarness.SaveAsync(root, png + "-opaque.png", Scope).ConfigureAwait(true);
                        var over = await ReadAsync(surface, Card(front).Cell).ConfigureAwait(true);
                        Lay(front);
                        host.Select(selected == front ? front.Id : null);
                        await stand.ReadyAsync(at + " alone").ConfigureAwait(true);
                        await RenderHarness.SaveAsync(root, png + "-alone.png", Scope).ConfigureAwait(true);
                        var alone = await ReadAsync(surface, Card(front).Cell).ConfigureAwait(true);
                        var worst = over.Zip(alone).Max(p => Math.Abs(p.First - p.Second));
                        report.Expect(
                            who == "behind" ? worst is > Off and < 140 : worst <= Off,
                            who == "behind"
                                ? $"[S-25121] {at}: the selected one behind shows its corner through the front one, faintly (off by {worst})"
                                : $"[S-25120] {at}: nothing of the one behind is drawn over the front one (off by {worst})");
                    }
                }
            }

            // The order changed, then what was in front moved off: whole corners each time.
            Lay(behind, beside, front);
            host.Select(behind.Id);
            host.ZOrderSelected(front: true);
            await stand.ReadyAsync("brought to the front").ConfigureAwait(true);
            var raised = await EditModeCheck.InkOffAsync(surface, Card(behind).Cell, selected: true).ConfigureAwait(true);
            report.Expect(raised <= InkOff, $"[S-25120] brought to the front: its corners are whole (off by {raised:0})");
            host.ZOrderSelected(front: false);
            await stand.ReadyAsync("sent to the back").ConfigureAwait(true);
            var sent = await EditModeCheck.InkOffAsync(surface, Card(behind).Cell, selected: true).ConfigureAwait(true);
            report.Expect(sent > InkOff, $"[S-25121] sent to the back: one of them is faint again (off by {sent:0})");
            host.Select(null);
            surface.HoldForCheck(Card(front), Card(behind).Cell.Right + 60 - Card(front).Cell.X, 0);
            surface.LetGoForCheck(Card(front));
            host.Select(null);
            await stand.ReadyAsync("moved off").ConfigureAwait(true);
            var off = await EditModeCheck.InkOffAsync(surface, Card(behind).Cell, selected: false).ConfigureAwait(true);
            report.Expect(off <= InkOff, $"[S-25120] the one in front moved off: the other's corners are whole (off by {off:0})");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            desk?.Dispose();
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The bytes of the surface's picture inside <paramref name="cell"/>, but for its round corners.</summary>
    private static async Task<List<byte>> ReadAsync(DesktopWindow surface, DipRect cell)
    {
        var root = surface.DebugRoot;
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(root);
        var pixels = (await bitmap.GetPixelsAsync()).ToArray();
        var scale = bitmap.PixelWidth / root.ActualWidth;
        var above = surface.BarAboveForCheck * scale;
        var read = new List<byte>();
        var corner = Corner * scale;
        for (var y = (int)(((cell.Y + Inset) * scale) + above); y < (int)(((cell.Bottom - Inset) * scale) + above); y++)
        {
            for (var x = (int)((cell.X + Inset) * scale); x < (int)((cell.Right - Inset) * scale); x++)
            {
                var (toSide, toEdge) = (Math.Min(x - (cell.X * scale), (cell.Right * scale) - x), Math.Min(y - above - (cell.Y * scale), (cell.Bottom * scale) - y + above));
                if (toSide < corner && toEdge < corner)
                {
                    continue;
                }

                var i = ((y * bitmap.PixelWidth) + x) * 4;
                read.AddRange(pixels.AsSpan(i, 3));
            }
        }

        return read;
    }
}
#endif
