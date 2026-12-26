using System.Numerics;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21002] The running line drawn (<see cref="RunningLine"/>), read and never dragged: a share of its track, or a time running out from its share
/// now to nothing, moved by the compositor (no timer, no repaint a second).
/// </summary>
public sealed partial class RunningLineView : Panel
{
    private const string Across = "Scale.X";

    private readonly BarView _track = new();
    private readonly BarView _fill = new();
    private double _share;
    private ColourRole _role = ColourRole.Accent;
    private bool _running;

    public RunningLineView()
    {
        IsHitTestVisible = false;
        Height = RunningLine.Height;
        Children.Add(_track);
        Children.Add(_fill);
    }

    /// <summary>Stand at <paramref name="share"/> (0..1) of the track, in <paramref name="role"/>.</summary>
    public void Show(double share, ColourRole role = ColourRole.Accent)
    {
        if (_running)
        {
            _running = false;
            var visual = ElementCompositionPreview.GetElementVisual(_fill);
            visual.StopAnimation(Across);
            visual.Scale = Vector3.One;
        }

        Fill(share, role);
    }

    /// <summary>Run out: from <paramref name="share"/> now to nothing in <paramref name="left"/>.</summary>
    public void RunOut(double share, TimeSpan left, ColourRole role = ColourRole.Critical)
    {
        Show(share, role);
        if (left < TimeSpan.FromMilliseconds(1))
        {
            Fill(0, role);
            return;
        }

        _running = true;
        var visual = ElementCompositionPreview.GetElementVisual(_fill);
        var drain = visual.Compositor.CreateScalarKeyFrameAnimation();
        drain.InsertKeyFrame(0f, 1f);
        drain.InsertKeyFrame(1f, 0f, visual.Compositor.CreateLinearEasingFunction());
        drain.Duration = left;
        visual.StartAnimation(Across, drain);
    }

    private void Fill(double share, ColourRole role)
    {
        _share = double.IsFinite(share) ? Math.Clamp(share, 0, 1) : 0;
        _role = role;
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        _track.Measure(new Size(width, RunningLine.Height));
        _fill.Measure(new Size(width, RunningLine.Height));
        return new Size(width, RunningLine.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (box, reach) = (new GraphBox(0, 0, finalSize.Width, finalSize.Height), BarPiece.Reach(finalSize.Width, _share));
        _track.Show(new BarPiece(box, ColourRole.Track) { Radius = finalSize.Height / 2 });
        _fill.Show(reach > 0 ? [BarPiece.Filled(box, finalSize.Height / 2, 0, reach, _role)] : []);
        _track.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
        _fill.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }
}
