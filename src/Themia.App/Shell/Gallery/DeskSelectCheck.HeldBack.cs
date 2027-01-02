#if DEBUG
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>[S-25127]..[S-25129] An icon moved out of a fence that collects it: over the desktop it is refused and says why, back over the fence it moves again.</summary>
internal static partial class DeskSelectCheck
{
    private static async Task CheckHeldBackAsync(AppHost host, DesktopWindow surface, StandInDesktop stand, WidgetInstance fence, WidgetCard icon, CheckReport report, string outPath)
    {
        var config = (IHoldsDesktopItems)fence.Config;
        var (source, rules) = (config.Source, config.Rules.Types.ToList());
        void Show(FenceSource now, IEnumerable<FenceFileType> types) => host.Mutate(_ =>
        {
            config.Source = now;
            config.Rules.Types.Clear();
            config.Rules.Types.AddRange(types);
        }, undo: null);

        Show(FenceSource.Desktop, [FenceFileType.Shortcuts]);
        await stand.ReadyAsync("the fence collects").ConfigureAwait(true);
        var id = icon.Model.Id;
        var held = surface.CardFor(id)!;
        var metrics = surface.Metrics;
        var (rect, items, label) = (held.LiveRect, config.Items.ToList(), host.UndoStepsForCheck);
        var press = held.TransformToVisual((UIElement)held.Parent).TransformPoint(new Point(held.ActualWidth / 2, held.ActualHeight * 0.3));
        void To(double x, double y)
        {
            surface.PreviewMove(held, x - (press.X / metrics.Width), y - (press.Y / metrics.Height));
            surface.FlushMove();
        }

        surface.BeginMove(held, press);
        To(0.60, 0.80);
        await stand.ReadyAsync("held over the empty desktop").ConfigureAwait(true);
        var (words, picture, home) = (surface.RefusalShown, surface.ShowsDragPicture, held.LiveRect == rect);
        await RenderHarness.SaveAsync(surface.DebugRoot, Path.ChangeExtension(outPath, ".held-back.png"), Scope).ConfigureAwait(true);

        // Back over its fence it is a move as any.
        To((press.X / metrics.Width) + 0.02, press.Y / metrics.Height);
        var (calm, bare) = (surface.RefusalShown is null, !surface.ShowsDragPicture);
        To(0.60, 0.80);
        surface.CommitMove(held);
        await stand.ReadyAsync("let go over the empty desktop").ConfigureAwait(true);
        var after = surface.CardFor(id);
        var stays = after is { Opacity: 1 } && after.LiveRect == rect && config.Items.SequenceEqual(items) && host.UndoStepsForCheck == label;
        var gone = surface.RefusalShown is null && !surface.ShowsDragPicture;
        report.Expect(words is not null && picture && home && calm && bare && stays && gone,
            $"[S-25127] out of a fence that collects it: says \"{words}\", its picture on the pointer {picture}, its icon at home {home}; back over the fence no reason {calm} and no picture {bare}; let go: as before, no undo step {stays}, nothing left {gone}");
        Show(source, rules);
        await stand.ReadyAsync("the fence holds what is put in it").ConfigureAwait(true);
    }
}
#endif
