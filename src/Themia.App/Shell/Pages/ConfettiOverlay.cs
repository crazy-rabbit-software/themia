using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell.Motion;
using Themia.Core.Motion;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>
/// [S-23623] A burst of confetti (<see cref="Confetti"/>) over a page's panel: a small rectangle a piece, moved by the compositor
/// (no timer, no layout), never in a press's way and never past the panel. A render poses the same pieces at one moment.
/// </summary>
internal sealed partial class ConfettiOverlay : Canvas
{
    private readonly IReadOnlyList<ConfettiPiece> _pieces;
    private CompositionScopedBatch? _batch;
    private Action? _ended;

    public ConfettiOverlay(double width, double height, int seed = 23)
    {
        var colours = ShellColours.Rainbow.Select(c => new SolidColorBrush(c)).ToArray();
        _pieces = Confetti.Burst(seed, width, height, colours.Length);
        (IsHitTestVisible, FlowDirection) = (false, FlowDirection.LeftToRight);
        (HorizontalAlignment, VerticalAlignment, Width, Height) = (HorizontalAlignment.Left, VerticalAlignment.Top, Math.Max(0, width), Math.Max(0, height));
        Clip = new RectangleGeometry { Rect = new Rect(0, 0, Width, Height) };
        foreach (var piece in _pieces)
        {
            Children.Add(new Rectangle
            {
                Width = piece.Width,
                Height = piece.Height,
                Fill = colours[piece.Hue],
                Opacity = 0,
            });
        }
    }

    /// <summary>Throw the burst; <paramref name="ended"/> once it is over, on the UI thread, never after <see cref="Stop"/>.</summary>
    public void Play(Action ended)
    {
        _ended = ended;
        var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;
        var kit = new MotionKit(compositor);
        _batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        _batch.Completed += (_, _) =>
        {
            var over = _ended;
            _ended = null;
            over?.Invoke();
        };
        for (var i = 0; i < _pieces.Count; i++)
        {
            var piece = _pieces[i];
            var element = Children[i];
            element.Opacity = 1;
            ElementCompositionPreview.SetIsTranslationEnabled(element, true);
            var visual = ElementCompositionPreview.GetElementVisual(element);
            visual.CenterPoint = new Vector3((float)piece.Width / 2, (float)piece.Height / 2, 0);

            // Its delay is in the samples: it is unseen until its throw.
            ScalarKeyFrameAnimation Along(Func<ConfettiPose, double> value) => kit.Sampled(
                [.. Enumerable.Range(0, Confetti.Steps + 1).Select(s => Confetti.DurationMs * s / Confetti.Steps).Select(ms => (ms, value(Confetti.At(piece, ms))))],
                Confetti.DurationMs);
            visual.StartAnimation("Translation.X", Along(p => p.X - (piece.Width / 2)));
            visual.StartAnimation("Translation.Y", Along(p => p.Y - (piece.Height / 2)));
            visual.StartAnimation("RotationAngleInDegrees", Along(p => p.Degrees));
            visual.StartAnimation("Scale.Y", Along(p => p.Seen));
            visual.StartAnimation("Opacity", Along(p => p.Opacity));
        }

        _batch.End();
    }

    /// <summary>The burst goes at once: nothing is said of its end.</summary>
    public void Stop()
    {
        _ended = null;
        _batch?.Dispose();
        _batch = null;
        Children.Clear();
    }

#if DEBUG
    /// <summary>Every piece where it is <paramref name="ms"/> into the burst: a render's frame (a picture sees no compositor animation).</summary>
    public void Pose(double ms)
    {
        for (var i = 0; i < _pieces.Count; i++)
        {
            var (piece, at) = (_pieces[i], Confetti.At(_pieces[i], ms));
            var element = Children[i];
            element.Opacity = at.Opacity;
            element.RenderTransform = new CompositeTransform
            {
                CenterX = piece.Width / 2,
                CenterY = piece.Height / 2,
                TranslateX = at.X - (piece.Width / 2),
                TranslateY = at.Y - (piece.Height / 2),
                Rotation = at.Degrees,
                ScaleY = at.Seen,
            };
        }
    }
#endif
}
