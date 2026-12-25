#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-23862] A layout without end put on a real surface on purpose: the widget it is in stops, or the gallery closes, and everything else goes on.</summary>
internal static partial class LayoutCycleCheck
{
    private const string RescueDisplay = "layout-cycle-display";

    private static async Task RescueAsync(CheckReport report)
    {
        List<string> said = [];
        Log.AddSink(record =>
        {
            if (record.Level >= LogLevel.Warn)
            {
                said.Add(record.Message);
            }
        });

        var state = AppState.CreateDefault();
        var view = state.Views[0];
        view.RemoveAll(_ => true);
        foreach (var (kind, x) in new[] { ("clock", 0.05), ("memory", 0.35), ("date", 0.65) })
        {
            ScratchViews.Place(view, WidgetInstance.Create(new WidgetId(kind), new FracRect(x, 0.4, 0.2, 0.2)));
        }

        state.ShowViewOn(RescueDisplay, view.Id);
        using var desk = StandInDesktop.Create(Scope, state);
        var surface = desk.Add(StandInDesktop.Display(RescueDisplay, StandInDesktop.OffScreen(1920, 1080)));
        desk.UseCheckButton(static () => false);
        desk.Show();
        await desk.ReadyAsync("the surface", looks: false).ConfigureAwait(true);

        var cards = All<WidgetCard>(surface.DebugRoot).ToList();
        var broken = cards.First(c => c.Model.Kind.Value == "memory");
        All<Panel>(broken.View).First().Children.Add(new Restless());
        LayoutRescue.Check();
        report.Expect(broken.IsFaulted && cards.Count(c => c.IsFaulted) == 1, "the widget whose layout has no end shows its error card, the others stand");
        report.Expect(LayoutRescue.Lay(surface.DebugRoot) is null, "the surface lays again");
        report.Expect(said.Exists(s => s.Contains("(memory) failed while being laid out", StringComparison.Ordinal)), "the log names the widget, its look and its size");
        report.Expect(await FramesAsync().ConfigureAwait(true), "frames are drawn on");
        broken.Retry();
        report.Expect(!broken.IsFaulted && LayoutRescue.Lay(surface.DebugRoot) is null, "Retry starts it again");

        desk.Host.SetEditMode(true);
        await desk.ReadyAsync("edit mode", looks: false).ConfigureAwait(true);
        surface.OpenWidgetGallery();
        await desk.ReadyAsync("the gallery", looks: false).ConfigureAwait(true);
        var gallery = surface.DebugGallery!;
        var shown = All<WidgetCard>(gallery).First();
        All<Panel>(shown.View).First().Children.Add(new Restless());
        LayoutRescue.Check();
        report.Expect(shown.IsFaulted && surface.DebugGallery == gallery, "a widget of the gallery stops alone, the gallery stays open");
        gallery.Children.Add(new Restless());
        LayoutRescue.Check();
        report.Expect(surface.DebugGallery is null && LayoutRescue.Lay(surface.DebugRoot) is null, "a gallery whose own layout has no end closes, and the surface lays again");
        report.Expect(!cards.Exists(c => c.IsFaulted), "no widget of the desktop stopped for it");
        report.Expect(await FramesAsync().ConfigureAwait(true) && RenderCommands.UnhandledCount == 0, "frames are drawn on, and nothing went unhandled");

        // [S-23863] Last, for no frame is drawn in this process after it: one that reaches the framework's own frame.
        var frozen = 0;
        LayoutRescue.Frozen = () => frozen++;
        All<Panel>(broken.View).First().Children.Add(new Restless());
        for (var i = 0; i < 600 && frozen == 0; i++)
        {
            await Task.Delay(16).ConfigureAwait(true);
        }

        report.Expect(frozen == 1, "one that reaches the frame itself is noticed, and the host is told to start again");
        report.Expect(said.Exists(s => s.Contains("a layout without end", StringComparison.Ordinal) && s.Contains("WidgetCard(memory)", StringComparison.Ordinal) && s.Contains(nameof(Restless), StringComparison.Ordinal)),
            "[S-23952] the log names what went round, and the widget it is in");
        report.Expect(RenderCommands.UnhandledCount == 1, "that one, and no other, went unhandled");
        RenderCommands.Expected(RenderCommands.UnhandledCount);
        LayoutRescue.Frozen = null;
        said.ForEach(s => report.Say("  log: " + s));
    }

    private static async Task<bool> FramesAsync()
    {
        var frames = 0;
        void OnFrame(object? sender, object args) => frames++;
        CompositionTarget.Rendering += OnFrame;
        for (var i = 0; i < 120 && frames < 3; i++)
        {
            await Task.Delay(16).ConfigureAwait(true);
        }

        CompositionTarget.Rendering -= OnFrame;
        return frames >= 3;
    }

    /// <summary>A part that asks to be measured again at every arrange.</summary>
    private sealed partial class Restless : Panel
    {
        private int _asked;

        protected override Size MeasureOverride(Size availableSize) => new(1 + (_asked++ % 2), 1);

        protected override Size ArrangeOverride(Size finalSize)
        {
            InvalidateMeasure();
            return finalSize;
        }
    }
}
#endif
