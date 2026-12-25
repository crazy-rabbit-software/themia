#if DEBUG
using System.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Scenes;
using Themia.Core.Shell;
using Themia.Sdk;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;
using Windows.Foundation;
using Windows.Graphics;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-1074] Debug only: one scene of a store scenes file ([S-1075]), a whole stand-in desktop of real
/// widget cards, off-screen, to one PNG of exactly the display's size times <c>--scale</c>, whatever
/// this machine's DPI is. <c>Themia.exe --render scene &lt;scenes.json&gt; &lt;scene&gt; &lt;out.png&gt;
/// [--scale &lt;n&gt;]</c>. Cards stand where the desktop would put them
/// ([S-1076]); a scene with <c>edit</c> is drawn in edit mode as the edit bar's pictures are
/// ([S-1077]); a scene with <c>taskbar</c> has Windows' taskbar stood in along the bottom ([S-2200]), a
/// <c>sample:</c> wallpaper is painted at the output's size ([S-2210]). The scene's theme is the application's, chosen
/// before the resources load (<see cref="SceneTheme"/>). Exit codes: 0 written; 64 the command line, the file, a scene, a kind, a style or the wallpaper refused
/// before anything is drawn (a sample wallpaper this build does not have too); 1 the drawing failed (a preview state or
/// submenu a widget does not have, a card that broke, a bitmap of the wrong size); 2 it threw.
/// </summary>
internal static class SceneRender
{
    private const string Scope = "scene-render";

    /// <summary>The output's pixels per DIP when <c>--scale</c> is not given.</summary>
    private const double DefaultScale = 2;

    /// <summary>The window the scene is laid out in, in physical pixels: smaller than most scenes on purpose (the scene is not clipped to it).</summary>
    private static readonly SizeInt32 WindowSize = new(1280, 800);

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "scene",
        "<scenes.json> <scene> <out.png> [--scale <n>]",
        """
        a store scene: a whole desktop of widgets to one PNG of exactly screen x scale px (default 2) [S-1074], and its
        <out>.layout.json (every widget's box, [S-11862]); store/capture.ps1 draws every scene of store/scenes.json
        a scene widget may carry "selected": true; a "readyMade" entry too (all its widgets) [S-11860]
        exit 64: the file, the scene, a kind, a style or the wallpaper refused before drawing; 1: the drawing failed
        """,
        run => DrawAsync(run, ReadScene(run)),
        Theme: SceneTheme);

    /// <summary>[S-2475] A ready-made group placed, drawn as a scene of its own.</summary>
    public static RenderCommand Recipe { get; } = new(
        RenderVerb.Render,
        "recipe",
        "<id> <out.png> [--states kind=state,..] [--theme light|dark] [--edit] [--scale <n>]",
        """
        a ready-made group placed, as a scene on a sample wallpaper [S-2475]: dark unless --theme light; --edit: edit mode,
        the placed widgets selected under the bar with its page; --states: a kind's preview state, none: its "sample" preview
        """,
        run => DrawAsync(run, ReadRecipe(run)),
        Theme: args => RecipeTheme(args));

    /// <summary>[S-22971] A prefilled view, drawn as a scene of its own.</summary>
    public static RenderCommand View { get; } = new(
        RenderVerb.Render,
        "view",
        "<id> <out.png> [--screen WxH] [--theme light|dark] [--scale <n>]",
        """
        a view Add a view offers filled, as a display of --screen DIPs (1920x1080 when not given) lays it, on a sample wallpaper [S-22971]
        """,
        run => DrawAsync(run, ReadView(run)),
        Theme: args => RecipeTheme(args));

    /// <summary>
    /// The application theme a scene is drawn in, chosen before the resources load: the scene's own (dark unless it says
    /// light); null when the file or the scene cannot be read, which the run then refuses.
    /// </summary>
    private static AppTheme? SceneTheme(IReadOnlyList<string> args)
    {
        if (args.Count < 2)
        {
            return null;
        }

        try
        {
            return SceneParser.Parse(File.ReadAllText(Path.GetFullPath(args[0])), out _)?.Find(args[1]) is { } scene
                ? scene.Theme == AppTheme.Light ? AppTheme.Light : AppTheme.Dark
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // ignore: the run reads the file again and refuses it with the reason.
            return null;
        }
    }

    /// <summary>A ready-made group's theme: dark unless <c>--theme light</c>.</summary>
    private static AppTheme RecipeTheme(IReadOnlyList<string> args)
        => string.Equals(RenderCommandLine.Option(args, "--theme"), "light", StringComparison.OrdinalIgnoreCase) ? AppTheme.Light : AppTheme.Dark;

    /// <summary>What a run draws, every part checked before a window opens.</summary>
    /// <param name="SampleWhereOffered">Kept for the callers that name it: every scene shows samples where no state is given ([S-11861]).</param>
    private sealed record Job(SceneFile File, Scene Scene, IReadOnlyList<(SceneWidget Spec, WidgetInstance Model)> Widgets, string? Wallpaper, string OutPath, double Scale, bool SampleWhereOffered = false)
    {
        /// <summary>[S-2210] The sample picture painted as the wallpaper, or null.</summary>
        public string? SampleWallpaper => Scene.SampleWallpaper;
    }

    /// <summary>The command line, the file, the scene and its widgets, read; a usage error says why any is refused.</summary>
    private static Job ReadScene(RenderRun run)
    {
        var scale = Scale(run);
        var path = run.PathArg(0);
        var name = run.Arg(1);
        var outPath = run.Arg(2);
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw run.Usage($"{path}: cannot be read ({ex.Message})");
        }

        if (SceneParser.Parse(json, out var refusal) is not { } file)
        {
            throw run.Usage($"{path}: {refusal}");
        }

        if (file.Find(name) is not { } scene)
        {
            throw run.Usage($"{path} has no scene \"{name}\" (has: {string.Join(", ", file.Scenes.Select(s => s.Name))})");
        }

        return Finish(run, file, scene, path, outPath, scale, sampleWhereOffered: false);
    }

    /// <summary><c>--scale</c>: pixels per DIP from 0.5 to 4, <see cref="DefaultScale"/> without it.</summary>
    private static double Scale(RenderRun run)
    {
        var scale = DefaultScale;
        if (run.Option("--scale") is { } scaleText
            && !(double.TryParse(scaleText, NumberStyles.Float, CultureInfo.InvariantCulture, out scale) && double.IsFinite(scale) && scale is >= 0.5 and <= 4))
        {
            throw run.Usage($"--scale {scaleText}: a number of pixels per DIP from 0.5 to 4");
        }

        return scale;
    }

    /// <summary>
    /// [S-2475] <c>--render recipe</c>: the ready-made group as it lands, a scene of its own (ReadyMadeScene):
    /// on a sample wallpaper, one panel, no edit chrome; <c>--edit</c> draws it in edit mode, the placed widgets
    /// selected under the bar with its page. <c>--states</c> gives a kind a preview state; a kind given none
    /// shows its "sample" state where it has one.
    /// </summary>
    private static Job ReadRecipe(RenderRun run)
    {
        if (ReadyMadeGroups.Find(run.Arg(0)) is not { } recipe)
        {
            throw run.Usage($"no ready-made group \"{run.Arg(0)}\" (has: {string.Join(", ", ReadyMadeGroups.All.Select(r => r.Id))})");
        }

        var outPath = run.Arg(1);
        var scale = Scale(run);
        var states = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in (run.Option("--states") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = pair.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
            {
                throw run.Usage($"--states {pair}: kind=state, as tasks=sample");
            }

            states[parts[0]] = parts[1];
        }

        // [S-2475] The placed widgets as they stand on the desktop; --edit draws them selected under the bar, their page open.
        var file = ReadyMadeScene.Of(recipe, states, edit: run.Has("--edit"), RecipeTheme(run.Args));
        return Finish(run, file, file.Scenes[0], Path.Combine(Environment.CurrentDirectory, "recipe.json"), outPath, scale, sampleWhereOffered: true);
    }

    private static Job ReadView(RenderRun run)
    {
        if (ViewTemplates.Find(run.Arg(0)) is not { } template)
        {
            throw run.Usage($"no prefilled view \"{run.Arg(0)}\" (has: {string.Join(", ", ViewTemplates.All.Select(t => t.Id))})");
        }

        var screen = SceneScreen.Default;
        if (run.Option("--screen") is { } asked)
        {
            var parts = asked.Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], CultureInfo.InvariantCulture, out var w) || !int.TryParse(parts[1], CultureInfo.InvariantCulture, out var h) || w < 320 || h < 320)
            {
                throw run.Usage($"--screen {asked}: WxH in DIPs, as 1536x864");
            }

            screen = new SceneScreen(w, h);
        }

        var file = ViewTemplateScene.Of(template, screen, RecipeTheme(run.Args));
        return Finish(run, file, file.Scenes[0], Path.Combine(Environment.CurrentDirectory, "view.json"), run.Arg(1), Scale(run), sampleWhereOffered: true);
    }

    /// <summary>The scene's widgets built and its wallpaper found: the job, or a usage error saying why not.</summary>
    private static Job Finish(RenderRun run, SceneFile file, Scene scene, string path, string outPath, double scale, bool sampleWhereOffered)
    {
        var widgets = new List<(SceneWidget, WidgetInstance)>();
        foreach (var spec in scene.Widgets)
        {
            // [S-19308] The boxes are on the screen the view was made on, where the file names one.
            if (SceneWidgets.Build(spec, file.Screen, out var refused) is not { } model)
            {
                throw run.Usage($"{path}: {refused}");
            }

            widgets.Add((spec, model));
        }

        // [S-2210] What knows the sample pictures refuses a name it does not have, before drawing.
        if (scene.SampleWallpaper is { } sample && !SamplePictures.Slugs.Contains(sample, StringComparer.Ordinal))
        {
            throw run.Usage($"{path}: scene \"{scene.Name}\" names the wallpaper {Scene.SamplePrefix}{sample}, and there is no such sample picture (has: {string.Join(", ", SamplePictures.Slugs.Select(s => Scene.SamplePrefix + s))})");
        }

        string? wallpaper = null;
        if (scene.WallpaperFile is { } relative)
        {
            wallpaper = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, relative));
            if (!File.Exists(wallpaper))
            {
                throw run.Usage($"{path}: scene \"{scene.Name}\" names the wallpaper {relative}, and there is no {wallpaper}");
            }
        }

        return new Job(file, scene, widgets, wallpaper, Path.GetFullPath(outPath), scale, sampleWhereOffered);
    }

    private static async Task<int> DrawAsync(RenderRun run, Job job)
    {
        // Off-screen and never activated, at the scene's own window size (physical pixels, not the content's DIPs).
        // [S-1931] A store picture never shows this PC: the system widgets read the sample machine.
        using var harness = RenderHarness.Open(run);
        var window = harness.MakeWindow("Themia scene render", null);
        harness.UseServices(sampleMachine: true);
        var cards = new List<WidgetCard>();

        var (width, height) = (job.File.Screen.Width, job.File.Screen.Height);
        var edit = job.Scene.Edit;

        // [S-1076] The design the cards are drawn with: the scene's text, its theme the scene's (the display's
        // too), so the themed brushes and the design agree.
        var design = new DesignState();
        _ = DesignText.Apply(design, job.Scene.Design);
        design.Theme = job.Scene.Theme;
        DesignApplier.Apply(design);

        // The display: the wallpaper, the snap grid, the cards and their marks, the bar and its menus.
        var screen = new Grid
        {
            Width = width,
            Height = height,
            RequestedTheme = DesignApplier.Theme,
            Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) },

            // Drawn, though it shows nothing: a bitmap covers only what its element draws, so a
            // display of no background would start at its first card. The PNG keeps the cards' alpha.
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            UseLayoutRounding = false,
        };
        UiLanguage.ApplyLanguageOnly(screen);

        // [S-1074] The output is exactly width × scale by height × scale pixels at any DPI: the
        // display is laid out in DIPs at the window's rasterisation scale and magnified by
        // scale / dpi inside a frame sized so the bitmap comes out exact. In a canvas, so a scene
        // larger than the window is neither measured down nor clipped.
        var frame = new Canvas { Children = { screen } };
        window.Window.Content = new Canvas { Children = { frame } };
        window.Show(WindowSize);
        await LoadedAsync(screen).ConfigureAwait(true);

        var dpi = screen.XamlRoot?.RasterizationScale is > 0 and var raster ? raster : 1.0;
        var magnify = job.Scale / dpi;
        var place = new CompositeTransform { ScaleX = magnify, ScaleY = magnify };
        screen.RenderTransform = place;
        var step = TileStep(dpi);
        Show((0, 0, Math.Min(step, (int)Math.Round(width * job.Scale)), Math.Min(step, (int)Math.Round(height * job.Scale))));
        Console.WriteLine($"scene: {job.Scene.Name}: {width:0} x {height:0} DIPs at {job.Scale:0.##} px/DIP (window {dpi:0.##})");

        // One tile of the output: the frame that many output pixels, the display moved under it and
        // clipped to the tile in its own DIPs. The bitmap is as large as what its element's subtree
        // draws (a clip on the frame does not shrink that), so the display itself is cut to the tile.
        void Show((int X, int Y, int Width, int Height) tile)
        {
            frame.Width = tile.Width / dpi;
            frame.Height = tile.Height / dpi;
            screen.Clip = new RectangleGeometry { Rect = new Rect(tile.X / job.Scale, tile.Y / job.Scale, tile.Width / job.Scale, tile.Height / job.Scale) };
            place.TranslateX = -tile.X / dpi;
            place.TranslateY = -tile.Y / dpi;
        }

        // [S-2210] A sample wallpaper is painted at the output's pixel size into a file of this run's
        // own, used as a file wallpaper is and deleted when the run ends (after the backdrop is let go).
        var (pixelWidth, pixelHeight) = ((int)Math.Round(width * job.Scale), (int)Math.Round(height * job.Scale));
        using var sample = job.SampleWallpaper is { } slug ? await SampleWallpaperFile.WriteAsync(slug, pixelWidth, pixelHeight).ConfigureAwait(true) : null;
        var wallpaperPath = job.Wallpaper ?? sample?.FullPath;

        // The display's metrics: the cards' host reads them too (the wallpaper's screen is the host's).
        var metrics = new ScreenMetrics(width, height);

        // [S-2119] The scene's wallpaper is the display's: the cards frost over it as on a desktop ([S-2110]).
        // In use before a card is built, until the picture is written.
        using var backdrop = wallpaperPath is { } behind ? RenderWallpaper.Use(behind, metrics) : null;
        if (wallpaperPath is { } wallpaper)
        {
            screen.Children.Add(await WallpaperAsync(wallpaper, width, height).ConfigureAwait(true));
        }

        // [S-06a] The grid in edit mode, always, its lines on whole pixels of the output.
        if (edit is not null)
        {
            var grid = new SnapGridOverlay();
            grid.Draw(metrics, job.Scale);
            screen.Children.Add(grid);
        }

        var canvas = new Canvas { Width = width, Height = height };
        screen.Children.Add(canvas);

        var view = ViewState.Create("scene");
        foreach (var widget in job.Widgets)
        {
            ScratchViews.Place(view, widget.Model);
        }

        // [S-1077] The selection the scene draws: the widgets marked selected.
        var selection = SceneWidgets.Selection(job.Scene, view.Design);
        var selected = selection.Ids.ToHashSet(StringComparer.Ordinal);
        var links = new Themia.Core.Links.LinkBoard();
        var markers = new EditMarkerLayer();

        // [S-1076] Each card where the desktop puts it: its whole cell, the design's gap inside it,
        // its own content scale; each on a host of its own so it replays its own preview state.
        var placed = new List<(SceneWidget Spec, DipRect Cell)>(job.Widgets.Count);
        var hosts = new List<PreviewCardHost>(job.Widgets.Count);
        var drawn = new List<(WidgetCard Card, DipRect Cell)>(job.Widgets.Count);

        // [S-2446] A widget is painted in its rect fitted into its sizing, as on the desktop; [S-11809] touching
        // widgets fitted as one block, so the edges they share stay shared; [S-11807] on whole
        // grid cells, as the desktop paints every widget ([S-06]: the grid is always on).
        var models = job.Widgets.Select(w => w.Model).ToList();
        var fitted = SizeFit.ShownAll(models, m => SizeFit.Limits(m, metrics, WidgetScale.For(m, job.Scene.Scale)), metrics);
        var index = 0;
        foreach (var (spec, model) in job.Widgets)
        {
            var host = new NoticeRender.RenderCardHost(harness.Ticker)
            {
                Design = design,
                Metrics = metrics,
                EditMode = edit is not null,
                Selected = selected,
                Links = links,
                FixtureState = spec.State,
            };
            var contentScale = WidgetScale.For(model, job.Scene.Scale);
            var shown = fitted[index++];
            var cell = GridGeometry.PaintedCell(shown, metrics, job.Scale);
            var card = new WidgetCard(host, model) { Width = cell.Width, Height = cell.Height };
            placed.Add((spec, cell));
            hosts.Add(host);
            card.SetLiveRect(shown);
            card.ApplyEditMode(edit is not null);
            card.ApplySelection();
            // [S-1080] The scene's display scale times the widget's own, as the desktop applies them.
            card.ApplyContentScale(contentScale);
            Canvas.SetLeft(card, cell.X);
            Canvas.SetTop(card, cell.Y);
            canvas.Children.Add(card);
            cards.Add(harness.Track(card));
            if (edit is not null)
            {
                markers.Add(card);
                drawn.Add((card, cell));
            }
        }

        // [S-11862] Where each widget stands, beside the picture, for what points at it (the store's pages).
        WriteLayout(job, placed);

        // [S-2240] Cards that touch join, by the desktop's own path; nothing is dragged in a scene.
        WidgetCard.Join(cards, metrics, job.Scale, edit is not null, _ => 0);

        if (edit is not null)
        {
            // [S-2460] [S-14310] Several selected: the selection's frame round them, as the desktop draws it, and no marks of their own.
            RenderFrame.Round(markers, drawn, selected, editing: true, job.Scale, hosts);
            canvas.Children.Add(markers.Halos);
            canvas.Children.Add(markers.Inks);
        }

        // [S-1500] A confirmation a state opens is drawn inside the window, as on --render widget.
        var shot = Path.GetFileName(job.OutPath);
        await RenderHarness.SettleAsync(canvas, shot).ConfigureAwait(true);

        if (!await ShowStatesAsync(job, cards, canvas).ConfigureAwait(true))
        {
            return RenderCommandLine.Failed;
        }

        // [S-11909] What the picture points at and has picked, set on the scene's one board by a member of
        // its own after the cards drew their states, so every card that follows a topic shows it.
        if (job.Scene.Links is { } pointing)
        {
            pointing.Apply(links.Join(), SampleDay.Now);
            await RenderHarness.SettleAsync(canvas, shot).ConfigureAwait(true);
        }

        if (edit is not null && !await ComposeEditAsync(canvas, edit, view, job, metrics, design).ConfigureAwait(true))
        {
            return RenderCommandLine.Failed;
        }

        await RenderWallpaper.WhenLoaded().ConfigureAwait(true);
        await RenderHarness.SettleAsync(screen, shot).ConfigureAwait(true);

        // [S-2200] Windows' taskbar over the desktop layer, over the same frosted wallpaper as the cards.
        if (job.Scene.Taskbar)
        {
            screen.Children.Add(await TaskbarStandIn.BuildAsync(job.Scene, width, height, job.Scale, RenderWallpaper.Backdrop?.Picture).ConfigureAwait(true));
            await RenderHarness.SettleAsync(screen, shot).ConfigureAwait(true);
        }

        if (cards.FirstOrDefault(c => c.IsFaulted) is { } broken)
        {
            Console.WriteLine($"scene: {job.Widgets[cards.IndexOf(broken)].Spec.Path}: the card broke (its error card shows); see the log");
            return RenderCommandLine.Failed;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(job.OutPath)!);
        await RenderPng.SaveTiledAsync(frame, job.OutPath, pixelWidth, pixelHeight, step, async tile =>
        {
            Show(tile);
            frame.UpdateLayout();

            // The moved display drawn before its tile is taken (the first tile is already showing).
            if (tile is not (0, 0, _, _))
            {
                await RenderSettle.FramesAsync(2).ConfigureAwait(true);
            }
        }).ConfigureAwait(true);
        Console.WriteLine($"scene: wrote {job.OutPath} ({pixelWidth} x {pixelHeight})");
        return RenderCommandLine.Passed;
    }

    /// <summary>
    /// [S-11862] The scene's layout as drawn, written beside its picture as <c>&lt;picture&gt;.layout.json</c>:
    /// the display's DIPs and every widget's id, kind and box in DIPs (the box it is painted in:
    /// fitted into its sizing, a ready-made group's widgets where the recipe puts them). What composes
    /// pictures from scenes reads this, never the scene file's own numbers.
    /// </summary>
    private static void WriteLayout(Job job, List<(SceneWidget Spec, DipRect Cell)> placed)
    {
        var path = Path.ChangeExtension(job.OutPath, ".layout.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        using var json = new System.Text.Json.Utf8JsonWriter(stream, new System.Text.Json.JsonWriterOptions { Indented = true });
        json.WriteStartObject();
        json.WriteString("scene", job.Scene.Name);
        json.WriteStartObject("screen");
        json.WriteNumber("width", job.File.Screen.Width);
        json.WriteNumber("height", job.File.Screen.Height);
        json.WriteEndObject();
        json.WriteStartArray("widgets");
        foreach (var (spec, cell) in placed)
        {
            json.WriteStartObject();
            json.WriteString("id", spec.Id);
            json.WriteString("kind", spec.Kind.Value);
            json.WriteStartArray("at");
            json.WriteNumberValue(cell.X);
            json.WriteNumberValue(cell.Y);
            json.WriteNumberValue(cell.Width);
            json.WriteNumberValue(cell.Height);
            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    /// <summary>
    /// [S-1076] Each widget's preview state, as <c>--render widget --state</c> applies it: a widget
    /// waiting for setup runs for the preview first. A state the view does not have, or a view with
    /// none, fails the run rather than drawing something half-right.
    /// </summary>
    private static async Task<bool> ShowStatesAsync(Job job, List<WidgetCard> cards, UIElement page)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            var (spec, _) = job.Widgets[i];
            var card = cards[i];

            // [S-11861] A widget given no state shows its sample where it has one: a scene is a picture for other
            // people, so it never shows this PC's clock, player, accounts or files by accident.
            if (spec.State is null && card.View is IWidgetSample shipped)
            {
                if (card.ShowsSetup)
                {
                    card.RunForPreview();
                    await RenderHarness.SettleAsync(page, Path.GetFileName(job.OutPath)).ConfigureAwait(true);
                }

                await shipped.ShowSampleAsync().ConfigureAwait(true);
                continue;
            }

            // A view with no shipped sample but a "sample" render state shows that one.
            var sample = card.View is IWidgetPreviewState offered && offered.PreviewStates.Contains("sample", StringComparer.Ordinal)
                ? "sample"
                : null;
            if ((spec.State ?? sample) is not { } state)
            {
                continue;
            }

            if (card.View is not IWidgetPreviewState preview)
            {
                Console.WriteLine($"scene: {spec.Path}.state: {spec.Kind} has no preview states");
                return false;
            }

            if (card.ShowsSetup)
            {
                card.RunForPreview();
                await RenderHarness.SettleAsync(page, Path.GetFileName(job.OutPath)).ConfigureAwait(true);
            }

            if (!preview.PreviewStates.Contains(state, StringComparer.Ordinal))
            {
                Console.WriteLine($"scene: {spec.Path}.state: {spec.Kind} has no state \"{state}\" (has: {string.Join(", ", preview.PreviewStates)})");
                return false;
            }

            await preview.ShowPreviewStateAsync(state).ConfigureAwait(true);
        }

        await RenderHarness.SettleAsync(page, Path.GetFileName(job.OutPath)).ConfigureAwait(true);
        return true;
    }

    /// <summary>
    /// [S-1077] Edit mode as the edit bar's pictures compose it: the real bar at the top centre, the
    /// selection's entry on it; the selection's page hung from its entry, a
    /// row (by its key) opened in it.
    /// </summary>
    private static async Task<bool> ComposeEditAsync(Canvas canvas, SceneEdit edit, ViewState view, Job job, ScreenMetrics metrics, DesignState design)
    {
        var width = job.File.Screen.Width;
        var selected = job.Widgets.Where(w => job.Scene.Selected.Contains(w.Spec)).ToList();

        // [S-1077] The selection as the desktop holds it: the widgets marked selected.
        var selection = SceneWidgets.Selection(job.Scene, view.Design);
        var barRect = new DipRect(0, 0, 0, 0);
        EditBar? bar = null;
        if (edit.Bar)
        {
            bar = EditBarRender.SelectionBar(selected.Count > 0 ? EditBarRender.SelectionEntry(view, selection) : null, open: selected.Count > 0);
            barRect = EditBarRender.PlaceBar(canvas, bar, width);
        }

        // [S-16728] The add page is gone: Add widget opens the widget gallery, which a scene does not draw.
        if (edit.Add)
        {
            Console.WriteLine($"scene: {job.Scene.Name}: \"edit.add\" drew the add page, which is gone (Add widget opens the widget gallery: --render gallery)");
            return false;
        }

        if (selected.Count == 0)
        {
            return true;
        }

        // [S-2202] The flyout's room is the work area: above the taskbar, as on a desktop. [S-2343] The selection's page hangs from its entry.
        var bottom = job.Scene.WorkBottom(job.File.Screen);
        if (bar is null)
        {
            Console.WriteLine($"scene: {job.Scene.Name}: a selection's page hangs from the bar, and \"edit.bar\" is false");
            return false;
        }

        var page = EditBarRender.SelectionPageOf(view, selection);
        var flyout = EditBarRender.HangFlyout(canvas, page, bar, barRect, null, new DipRect(0, 0, metrics.Width, bottom));
        page.Show();
        if (edit.Open is { } open && !page.DebugClick(open))
        {
            Console.WriteLine($"scene: {job.Scene.Name}: the selection's page has no row \"{open}\"");
            return false;
        }

        canvas.UpdateLayout();
        flyout.Place(FlyoutPlacement.Place(bar.EntryBox(null, canvas) ?? barRect, barRect, new DipRect(0, 0, metrics.Width, bottom), flyout.ContentHeight));
        await RenderHarness.SettleAsync(canvas, Path.GetFileName(job.OutPath), busy: () => page.DebugSearching).ConfigureAwait(true);

        return true;
    }

    /// <summary>
    /// The largest tile, at most <see cref="RenderPng.MaxSide"/> pixels, that is a whole number of the
    /// window's DIPs (Windows scales in quarters: 150 % is 3 pixels to 2 DIPs, so 4095), so each tile's
    /// edge falls on a pixel and comes out exactly its size.
    /// </summary>
    private static int TileStep(double dpi)
    {
        var quarters = Math.Max(1, (int)Math.Round(dpi * 4));
        var unit = quarters / (int)System.Numerics.BigInteger.GreatestCommonDivisor(quarters, 4);
        return RenderPng.MaxSide / unit * unit;
    }

    /// <summary>The wallpaper over the whole display, filled as Windows' Fill does (UniformToFill), decoded before the shot.</summary>
    private static async Task<Image> WallpaperAsync(string path, double width, double height)
    {
        var bitmap = new BitmapImage();
        using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await bitmap.SetSourceAsync(file.AsRandomAccessStream());
        }

        return new Image { Source = bitmap, Width = width, Height = height, Stretch = Stretch.UniformToFill };
    }

    /// <summary>
    /// [S-2210] A sample wallpaper as a PNG of this run's own under the sample pictures' temp folder
    /// (<c>%TEMP%\themia-sample\wallpapers</c>), named for the process so parallel captures never share
    /// one; deleted when disposed. Nothing else there is touched.
    /// </summary>
    private sealed class SampleWallpaperFile : IDisposable
    {
        private SampleWallpaperFile(string fullPath) => FullPath = fullPath;

        public string FullPath { get; }

        public static async Task<SampleWallpaperFile> WriteAsync(string slug, int width, int height)
        {
            var png = await SamplePictureFiles.WallpaperPngAsync(slug, width, height).ConfigureAwait(true)
                ?? throw new InvalidOperationException($"no sample picture \"{slug}\"");
            var folder = Path.Combine(Path.GetTempPath(), "themia-sample", "wallpapers");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"{slug}-{width}x{height}-{Environment.ProcessId}.png");
            await File.WriteAllBytesAsync(file, png).ConfigureAwait(true);
            return new SampleWallpaperFile(file);
        }

        public void Dispose()
        {
            try
            {
                File.Delete(FullPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn(Scope, $"the sample wallpaper {FullPath} could not be deleted", ex);
            }
        }
    }

    /// <summary>Done when <paramref name="element"/> is in the live tree (it has a XamlRoot and a scale to read).</summary>
    private static Task LoadedAsync(FrameworkElement element)
    {
        if (element.IsLoaded)
        {
            return Task.CompletedTask;
        }

        var loaded = new TaskCompletionSource();
        void OnLoaded(object sender, RoutedEventArgs e)
        {
            element.Loaded -= OnLoaded;
            loaded.TrySetResult();
        }

        element.Loaded += OnLoaded;
        return loaded.Task;
    }

}
#endif
