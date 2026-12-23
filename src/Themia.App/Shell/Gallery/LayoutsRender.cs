#if DEBUG
using System.Globalization;
using System.Text.Json;
using Themia.App.Interop;
using Themia.Core.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-19613] [S-19603] Debug only: <c>Themia.exe --render layouts &lt;outDir&gt; [--displays WxH@scale,..]</c>. The ready-made
/// views as a new PC stores them: for each stand-in display (physical pixels at a scale), a fresh first-run state (the seed's
/// Home and Work) on a real <see cref="AppHost"/> over a detached store, one real surface on that display, the primary, the
/// sample machine (<c>--machine sample</c>) in place of this PC's readings; the seed binds each view to the display's grid by
/// the fit as it is shown (<see cref="LayoutSeed"/>, <see cref="LayoutFit"/>), and each view is drawn as the display shows it
/// to <c>&lt;view&gt;-&lt;w&gt;x&lt;h&gt;@&lt;scale&gt;.png</c>. <c>layouts.json</c> lists per picture the grid and every widget's
/// cells, and whether it stands wholly inside the area on the grid (<see cref="ScreenMetrics.GridArea"/>). An off-screen
/// surface renders at the scale Windows gives it, not the display's: the stand-in's pixels are chosen so its DIPs, and so its
/// grid, are the display's (<c>W / scale</c> by <c>H / scale</c>); the picture is at the surface's own scale. Nothing
/// reaches the real displays or the user's state.
/// </summary>
internal static class LayoutsRender
{
    private const string Scope = "layouts-render";
    private const string Id = "layouts-render-display";

    /// <summary>The common screens: a 27" QHD, the full HD laptop and desktop, a 1366 laptop, an ultrawide, a 4K at 150 %.</summary>
    private const string Common = "2560x1440@1,1920x1080@1,1920x1080@1.25,1366x768@1,3440x1440@1,3840x2160@1.5";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "layouts",
        "<outDir> [--displays WxH@scale,..]",
        $"""
        the ready-made views (Home, Work) as a new PC stores them on each display ({Common} by default): a fresh first-run
        state on a real host, the seed bound by the fit, each view drawn as that display shows it (<view>-<w>x<h>@<scale>.png)
        and layouts.json, every widget's cells and whether it is wholly inside the area [S-19613] [S-19603]
        """,
        run => RunAsync(run.PathArg(0), run.Option("--displays") ?? Common, run.Dispatcher));

    private static async Task<int> RunAsync(string outDir, string displays, Microsoft.UI.Dispatching.DispatcherQueue dispatcher)
    {
        if (Parse(displays) is not { } wanted)
        {
            Console.WriteLine($"layouts: '{displays}' is not a list of WxH@scale");
            return RenderCommandLine.UsageError;
        }

        Directory.CreateDirectory(outDir);
        var raster = await RasterAsync().ConfigureAwait(true);
        Console.WriteLine($"layouts: off-screen surfaces render at {raster:0.##}");
        using var json = File.Create(Path.Combine(outDir, "layouts.json"));
        using var w = new Utf8JsonWriter(json, new JsonWriterOptions { Indented = true });
        w.WriteStartObject();
        w.WriteNumber("raster", raster);
        w.WriteStartArray("pictures");
        var failed = 0;
        foreach (var (width, height, scale) in wanted)
        {
            try
            {
                await DisplayAsync(width, height, scale, raster, outDir, w, dispatcher).ConfigureAwait(true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or ArgumentException or System.Runtime.InteropServices.COMException)
            {
                failed++;
                Log.Error(Scope, $"{width}x{height}@{scale}: {ex.Message}");
                Console.WriteLine($"layouts: {width}x{height}@{scale} failed: {ex.Message}");
            }
        }

        w.WriteEndArray();
        w.WriteEndObject();
        return failed == 0 ? 0 : 1;
    }

    /// <summary>One display: a fresh first-run state, each of its views shown, bound and drawn in turn.</summary>
    private static async Task DisplayAsync(int width, int height, double scale, double raster, string outDir, Utf8JsonWriter w, Microsoft.UI.Dispatching.DispatcherQueue dispatcher)
    {
        var state = AppState.CreateDefault();
        var views = state.Views.ToList();
        state.ShowViewOn(Id, views[0].Id);
        var bounds = StandInDesktop.OffScreen((int)Math.Round(width / scale * raster), (int)Math.Round(height / scale * raster));
        var desk = StandInDesktop.Create(Scope, state);
        try
        {
            using var machine = RenderMachine.Install(desk.Host.Ticker, dispatcher);
            var host = desk.Host;
            var surface = desk.Add(StandInDesktop.Display(Id, bounds) with { IsPrimary = true });
            desk.Show();
            await desk.ReadyAsync($"{width}x{height}@{scale}").ConfigureAwait(true);
            foreach (var view in views)
            {
                if (!ReferenceEquals(view, views[0]))
                {
                    host.Mutate(s => s.ShowViewOn(Id, view.Id), undo: null);
                    await desk.ReadyAsync($"{view.Name} shown").ConfigureAwait(true);
                }

                host.SettleSurfaces();
                await desk.ReadyAsync($"{view.Name} settled").ConfigureAwait(true);
                var name = $"{Safe(view.Name)}-{width}x{height}@{scale.ToString("0.##", CultureInfo.InvariantCulture)}";
                await RenderHarness.SaveAsync(surface.DebugRoot, Path.Combine(outDir, name + ".png"), Scope).ConfigureAwait(true);
                Write(w, name, view, host.ShownArrangement(view, surface.Surface), surface.Metrics);
            }
        }
        finally
        {
            desk.Dispose();
        }
    }

    /// <summary>The picture's entry: the grid, and each widget's kind, cells and whether it is wholly inside the area on the grid.</summary>
    private static void Write(Utf8JsonWriter w, string name, ViewState view, Arrangement layout, ScreenMetrics metrics)
    {
        var grid = layout.Grid;
        var area = metrics.GridArea;
        w.WriteStartObject();
        w.WriteString("picture", name + ".png");
        w.WriteString("view", view.Name);
        w.WriteBoolean("saved", view.Layouts.Contains(layout));
        w.WriteNumber("columns", grid.Cols);
        w.WriteNumber("rows", grid.Rows);
        w.WriteStartObject("area");
        w.WriteNumber("x", Math.Round(area.X * grid.Cols, 3));
        w.WriteNumber("y", Math.Round(area.Y * grid.Rows, 3));
        w.WriteNumber("right", Math.Round(area.Right * grid.Cols, 3));
        w.WriteNumber("bottom", Math.Round(area.Bottom * grid.Rows, 3));
        w.WriteEndObject();
        w.WriteStartArray("widgets");
        foreach (var placed in layout.Widgets)
        {
            var r = placed.Rect;
            w.WriteStartObject();
            w.WriteString("kind", placed.Kind.Value);
            w.WriteString("id", placed.Id);
            w.WriteNumber("x", Math.Round(r.X * grid.Cols, 3));
            w.WriteNumber("y", Math.Round(r.Y * grid.Rows, 3));
            w.WriteNumber("w", Math.Round(r.W * grid.Cols, 3));
            w.WriteNumber("h", Math.Round(r.H * grid.Rows, 3));
            w.WriteBoolean("inside", r.X >= area.X - 1e-9 && r.Y >= area.Y - 1e-9 && r.Right <= area.Right + 1e-9 && r.Bottom <= area.Bottom + 1e-9);
            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
        w.Flush();
    }

    /// <summary>The scale an off-screen surface renders at here: one probe surface over an empty state.</summary>
    private static async Task<double> RasterAsync()
    {
        var state = AppState.CreateDefault();
        state.Views[0].RemoveAll(_ => true);
        state.ShowViewOn(Id, state.Views[0].Id);
        var desk = StandInDesktop.Create(Scope + "-probe", state);
        try
        {
            var bounds = StandInDesktop.OffScreen(1920, 1080);
            var surface = desk.Add(StandInDesktop.Display(Id, bounds));
            desk.Show();
            await desk.ReadyAsync("the probe").ConfigureAwait(true);
            var dips = surface.Metrics.Display.Width;
            return dips > 0 ? 1920 / dips : 1;
        }
        finally
        {
            desk.Dispose();
        }
    }

    /// <summary>"2560x1440@1,1920x1080@1.25": the displays; null for a list that is not that.</summary>
    private static List<(int Width, int Height, double Scale)>? Parse(string text)
    {
        var list = new List<(int, int, double)>();
        foreach (var part in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var at = part.Split('@');
            var size = at[0].Split('x', 'X');
            if (size.Length != 2 || !int.TryParse(size[0], CultureInfo.InvariantCulture, out var width) || !int.TryParse(size[1], CultureInfo.InvariantCulture, out var height)
                || width < 640 || height < 480 || width > 8000 || height > 8000)
            {
                return null;
            }

            var scale = 1.0;
            if (at.Length > 2 || (at.Length == 2 && (!double.TryParse(at[1], NumberStyles.Float, CultureInfo.InvariantCulture, out scale) || scale < 1 || scale > 4)))
            {
                return null;
            }

            list.Add((width, height, scale));
        }

        return list.Count > 0 ? list : null;
    }

    private static string Safe(string name) => string.Concat(name.Select(c => char.IsLetterOrDigit(c) ? c : '-'));
}
#endif
