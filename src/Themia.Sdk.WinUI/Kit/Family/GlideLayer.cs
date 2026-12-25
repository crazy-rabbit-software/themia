using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Themia.App.Shell.Motion;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-6334] What of a chart moves while Smooth graphs is on: one layer, moved by the compositor alone, so nothing of ours runs between two
/// readings ([S-6330]). When it moves is <see cref="GlideClock"/>'s; whoever draws the chart cuts it at its plot.
/// </summary>
public sealed class GlideLayer(UIElement layer)
{
    private readonly GlideClock _clock = new();
    private bool _glides;

    /// <summary>Whether a glide is under way.</summary>
    public bool Gliding => _clock.Gliding;

    /// <summary>[S-6334] Whether a live history may glide now: the switch on, and Windows' animation effects.</summary>
    public static bool Allowed => FamilyMotion.SmoothGraphs && SystemMotion.AnimationsEnabled;

    /// <summary>What this draw of <paramref name="live"/>, <paramref name="width"/> wide, does; a settled one is at rest at once.</summary>
    public GlideStep Step(ChartLive? live, double width)
    {
        var step = _clock.Step(live is not null && Allowed ? live : null, width, Environment.TickCount64);
        if (step.Act == GlideAct.Settle)
        {
            Rest();
        }

        return step;
    }

    /// <summary>Once it is drawn: start the layer to the right and glide it home, evenly.</summary>
    public void Run(GlideStep step)
    {
        if (step.Act != GlideAct.Start)
        {
            return;
        }

        if (!_glides)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(layer, true);
            _glides = true;
        }

        var visual = ElementCompositionPreview.GetElementVisual(layer);
        var compositor = visual.Compositor;
        var home = compositor.CreateScalarKeyFrameAnimation();
        home.InsertKeyFrame(0f, (float)step.From);
        home.InsertKeyFrame(1f, 0f, compositor.CreateLinearEasingFunction());
        home.Duration = step.Over;
        visual.StartAnimation("Translation.X", home);
    }

    /// <summary>The layer where it is drawn (nothing to do for one that never glided).</summary>
    private void Rest()
    {
        if (!_glides)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(layer);
        visual.StopAnimation("Translation.X");
        visual.Properties.InsertVector3("Translation", System.Numerics.Vector3.Zero);
    }

    /// <summary>[S-23521] Draw <paramref name="owner"/>'s graph again (<paramref name="again"/>) whenever Smooth graphs is switched while it is on screen.</summary>
    public static void Follow(FrameworkElement owner, Action again)
    {
        var follows = false;
        owner.Loaded += (_, _) =>
        {
            if (!follows)
            {
                follows = true;
                FamilyMotion.Changed += again;
            }
        };
        owner.Unloaded += (_, _) =>
        {
            follows = false;
            FamilyMotion.Changed -= again;
        };
    }
}
