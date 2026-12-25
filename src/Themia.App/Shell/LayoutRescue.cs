using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;

namespace Themia.App.Shell;

/// <summary>
/// [S-23862] A surface whose layout throws is never left so. A part that does (a layout cycle, a part that cannot be measured) throws again at
/// every layout after it, and nothing on that display moves any more: its cards stand still, its menus do not open. So after an unhandled
/// throw of the UI thread every surface is laid once; where that throws the widgets on it are tried one by one, and the one it is shows its
/// error card, with Retry, like any widget that fails ([S-891]). Where it is none of them the open gallery closes. The log names what was
/// being laid. The same is done wherever Themia itself changes what is laid (a pass over the cards, a slice of them, the gallery's page, a
/// tick): a throw caught there costs one widget, one that reaches the framework's own frame ends its drawing for good
/// (<see cref="Frozen"/>, [S-23863]).
/// </summary>
internal static class LayoutRescue
{
    private const string Scope = "layout";

    /// <summary>How long no frame comes before the drawing is taken for ended.</summary>
    private static readonly TimeSpan NoFrame = TimeSpan.FromSeconds(3);

    private static readonly List<DesktopWindow> Surfaces = [];
    private static bool _asked;

    /// <summary>[S-23863] No frame came after an unhandled throw, and none will: the host starts Themia again. Null in a render: it says so.</summary>
    public static Action? Frozen { get; set; }

    /// <summary>A surface to look after (UI thread).</summary>
    public static void Watch(DesktopWindow surface) => Surfaces.Add(surface);

    public static void Forget(DesktopWindow surface) => Surfaces.Remove(surface);

    /// <summary>The UI thread threw <paramref name="error"/> and nobody caught it: look at the surfaces as soon as it is done with this.</summary>
    public static void Ask(Exception? error)
    {
        if (_asked || Surfaces.Count == 0 || DispatcherQueue.GetForCurrentThread() is not { } queue)
        {
            return;
        }

        _asked = queue.TryEnqueue(DispatcherQueuePriority.High, () =>
        {
            _asked = false;
            if (RestlessParts.IsCycle(error))
            {
                Surfaces.ForEach(s => s.SayRestless());
            }

            Check();
            WatchFrames(queue);
        });
    }

    /// <summary>Lay every surface now and take off it what throws. Never throws.</summary>
    public static void Check()
    {
        foreach (var surface in Surfaces.ToList())
        {
            try
            {
                surface.RescueLayout();
            }
            catch (Exception ex)
            {
                Log.Error(Scope, "a surface whose layout throws could not be put right", ex);
            }
        }
    }

    /// <summary>[S-23863] See whether a frame still comes: asking for one brings it within a few ms, unless the framework's drawing has ended.</summary>
    private static void WatchFrames(DispatcherQueue queue)
    {
        Services.HeldTimer? timer = null;
        void OnFrame(object? sender, object args) => Stop();
        void Stop()
        {
            timer?.Stop();
            CompositionTarget.Rendering -= OnFrame;
        }

        timer = new(queue, () =>
        {
            Stop();
            Log.Error(Scope, $"no frame is drawn any more ({NoFrame.TotalSeconds:0} s)");
            Frozen?.Invoke();
        });
        CompositionTarget.Rendering += OnFrame;
        timer.Start(NoFrame);
    }

    /// <summary>Lay <paramref name="root"/> now; what it throws, or null.</summary>
    public static Exception? Lay(UIElement root)
    {
        try
        {
            root.UpdateLayout();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>
    /// The widgets under <paramref name="root"/> whose layout throws, with what each throws: all of them out of the layout, then in it one after
    /// the other. Null: it throws without any of them. Those that do are left out of the layout, the others stand as they did.
    /// </summary>
    public static List<(WidgetCard Card, Exception Error)>? Broken(UIElement root)
    {
        var shown = Cards(root).Where(c => c.Visibility == Visibility.Visible).ToList();
        foreach (var card in shown)
        {
            card.Visibility = Visibility.Collapsed;
        }

        var without = Lay(root);
        List<(WidgetCard, Exception)> broken = [];
        foreach (var card in shown)
        {
            card.Visibility = Visibility.Visible;
            if (without is null && Lay(root) is { } error)
            {
                card.Visibility = Visibility.Collapsed;
                broken.Add((card, error));
                _ = Lay(root);
            }
        }

        return without is null ? broken : null;
    }

    private static IEnumerable<WidgetCard> Cards(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is WidgetCard card)
            {
                yield return card;
                continue;
            }

            foreach (var deeper in Cards(child))
            {
                yield return deeper;
            }
        }
    }
}
