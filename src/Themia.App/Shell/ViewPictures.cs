using System.Text.Json;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-23465] The pictures of the views Add a view offers (owner, 2026-12-25: "the Add a view previews should not only be
/// schematical but real previews"): each view made for a small desktop, its widgets real cards on their samples
/// (<see cref="SampleWorld"/>, <see cref="SampleCards"/>) in the user's own look over the display's wallpaper, drawn to a
/// bitmap once the page is up: one view after another, a card at a time between the page's own work, the cards gone as soon as
/// they are drawn. Kept while the app runs, until the look, the language or the wallpaper is another.
/// </summary>
internal sealed class ViewPictures
{
    private const string Scope = "view-pictures";

    /// <summary>The small desktop the views are made for, in DIPs: a full 16:9 one the blocks of every view just fit, so their words are as large as they go.</summary>
    private static readonly ScreenMetrics Desk = new(1280, 720);

    /// <summary>A picture is drawn this many times the size it is shown at, for its small words.</summary>
    private const double Sharp = 1.5;

    private static readonly Dictionary<string, ImageSource> Kept = new(StringComparer.Ordinal);
    private static string _look = string.Empty;
    private static ImageSource? _behind;

    private readonly Canvas _stage;
    private readonly Backdrop? _backdrop;
    private readonly DispatcherQueue _dispatcher;
    private CancellationTokenSource? _run;

    /// <param name="stage">Where the cards stand while they are drawn, in the live tree and out of sight.</param>
    /// <param name="backdrop">The display's wallpaper; null for none.</param>
    public ViewPictures(Canvas stage, Backdrop? backdrop)
    {
        _stage = stage ?? throw new ArgumentNullException(nameof(stage));
        _backdrop = backdrop;
        _dispatcher = DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("the pictures are drawn on the UI thread");
    }

    /// <summary>The page went: the view being drawn is let go, the others wait until it is shown again.</summary>
    public void Stop()
    {
        _run?.Cancel();
        _run = null;
    }

    /// <summary>Draw each of <paramref name="views"/> as wide as <paramref name="width"/> pixels and hand it over; one kept is handed over at once. Nothing while a run is under way.</summary>
    public Task ShowAsync(IReadOnlyList<(string Id, Action<ImageSource> Ready)> views, double width)
    {
        if (_run is not null)
        {
            return Task.CompletedTask;
        }

        _run = new CancellationTokenSource();
        return LoadWatch.Of(RunAsync(views, width, _run.Token));
    }

    private async Task RunAsync(IReadOnlyList<(string Id, Action<ImageSource> Ready)> views, double width, CancellationToken stop)
    {
        Ticker? ticker = null;
        SampleWorld? samples = null;
        try
        {
            if (_backdrop is not null)
            {
                await _backdrop.Loaded.ConfigureAwait(true);
            }

            var design = DesignApplier.Current ?? new DesignState();
            var look = $"{Strings.Current}|{DesignApplier.IsDark}|{width:0}|{JsonSerializer.Serialize(design, StateJson.DesignState)}";
            if (_look != look || !ReferenceEquals(_behind, _backdrop?.Picture))
            {
                Kept.Clear();
                (_look, _behind) = (look, _backdrop?.Picture);
            }

            ImageSource? ground = null;
            foreach (var (id, ready) in views)
            {
                if (stop.IsCancellationRequested)
                {
                    return;
                }

                if (!Kept.TryGetValue(id, out var picture))
                {
                    // [S-24391] The empty view is the wallpaper alone.
                    var template = ViewTemplates.Find(id);
                    if (template is null && id != AddViewMode.Empty)
                    {
                        Log.Warn(Scope, $"no view '{id}' to draw; its tile keeps its glyph");
                        continue;
                    }

                    ticker ??= new Ticker(_dispatcher) { Still = true };
                    samples ??= new SampleWorld(ticker, _dispatcher);
                    ground ??= await GroundAsync().ConfigureAwait(true);
                    if (await DrawAsync(id, template, new Host(ticker, _backdrop) { Design = design, Samples = samples }, ground, width, stop).ConfigureAwait(true) is not { } drawn)
                    {
                        continue;
                    }

                    Kept[id] = picture = drawn;
                }

                ready(picture);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the views' pictures could not be drawn; their tiles keep their glyphs", ex);
        }
        finally
        {
            samples?.Dispose();
            ticker?.Dispose();
        }
    }

    /// <summary>The wallpaper as the desktop shows it, no larger than the pictures need.</summary>
    private async Task<ImageSource?> GroundAsync()
        => _backdrop is null ? null : await _backdrop.PlainAsync(CancellationToken.None, Math.Max(1, (int)(_backdrop.Display.Width / Desk.Width))).ConfigureAwait(true);

    private async Task<ImageSource?> DrawAsync(string id, ViewTemplate? template, Host host, ImageSource? ground, double width, CancellationToken stop)
    {
        var grid = new GridSpace((int)(Desk.Width / GridGeometry.CellDip), (int)(Desk.Height / GridGeometry.CellDip));
        IReadOnlyList<WidgetInstance> widgets = template is null ? [] : ViewTemplates.View(template, new ScaleScreen(grid, grid)).Design.Widgets;
        var rects = SizeFit.ShownAll(widgets, w => SizeFit.Limits(w, Desk, 1), Desk);
        var scene = new Canvas { Width = Desk.Width, Height = Desk.Height, Background = ShellBrush.Of(ShellRole.CardSecondary) };
        scene.Children.Add(new Image { Source = ground, Stretch = Stretch.UniformToFill, Width = Desk.Width, Height = Desk.Height });
        var cards = new List<WidgetCard>(widgets.Count);
        _stage.Children.Add(scene);
        try
        {
            for (var i = 0; i < widgets.Count; i++)
            {
                await TurnAsync().ConfigureAwait(true);
                if (stop.IsCancellationRequested)
                {
                    return null;
                }

                var cell = GridGeometry.PaintedCell(rects[i], Desk, 1);
                var card = new WidgetCard(host, widgets[i]) { Width = cell.Width, Height = cell.Height };
                cards.Add(card);
                card.SetLiveRect(rects[i]);
                card.ApplyEditMode(false);
                Canvas.SetLeft(card, cell.X);
                Canvas.SetTop(card, cell.Y);
                scene.Children.Add(card);
            }

            // [S-2240] The cells were put on whole DIPs (scale 1), so the join measures them the same way.
            WidgetCard.Join(cards, Desk, 1, editMode: false, _ => 0);
            await TurnAsync().ConfigureAwait(true);
            await SampleCards.ShowAsync(cards, () => stop.IsCancellationRequested, Scope).ConfigureAwait(true);

            // What the samples set is laid out, and what that queued (a list's rows) run.
            for (var i = 0; i < 2; i++)
            {
                scene.UpdateLayout();
                await TurnAsync().ConfigureAwait(true);
            }

            if (stop.IsCancellationRequested || scene.XamlRoot is null)
            {
                return null;
            }

            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(scene, (int)Math.Ceiling(width * Sharp), 0);
            return bitmap;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"the view '{id}' could not be drawn; its tile keeps its glyph", ex);
            return null;
        }
        finally
        {
            foreach (var card in cards)
            {
                card.Detach();
            }

            _stage.Children.Remove(scene);
        }
    }

    /// <summary>The page's own work first: input, layout and frames run before this low-priority turn.</summary>
    private Task TurnAsync()
    {
        var turn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_dispatcher.TryEnqueue(DispatcherQueuePriority.Low, () => turn.TrySetResult()))
        {
            Stop();
            turn.TrySetResult();
        }

        return turn.Task;
    }

    private sealed class Host(Ticker ticker, Backdrop? backdrop) : PreviewCardHost(ticker)
    {
        protected override ScreenMetrics? Screen => Desk;

        public override Backdrop? Backdrop => backdrop;
    }
}
