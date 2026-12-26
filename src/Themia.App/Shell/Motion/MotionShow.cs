using System.Diagnostics;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Motion;

namespace Themia.App.Shell.Motion;

/// <summary>One widget taking part in a show: its logical geometry, its cell on the surface, and its place in the wave ([S-23510]).</summary>
internal readonly record struct MotionPart(FracRect Rect, DipRect Cell, WavePart Wave);

/// <summary>
/// Everything a show needs from its surface: the widgets taking part, the layer their cards sit on, and
/// the surface's size in DIPs.
/// </summary>
internal sealed record MotionStage(
    UIElement Layer,
    double Width,
    double Height,
    IReadOnlyList<MotionPart> Parts,
    double CornerRadius);

/// <summary>
/// [S-1000..S-1007] One intro, played once on one surface: every card's keyframes, the hyperspace
/// overlay and shake or the hacker tiles, all on the compositor.
/// <para>
/// Purely cosmetic ([S-1013]): it moves the cards' composition visuals, never their layout, so the
/// hit region, the drag geometry and the saved rects never see a half-animated box, and every widget
/// is live and clickable from the first frame. Its end is event-driven: the finite animations join
/// scoped batches, and the last one's completion takes the overlay and the tiles down. No timer decides it.
/// </para>
/// <para>
/// [S-23502] The cards may come one after the other (<see cref="Add"/>), as the surface builds them: each starts at its own point of
/// the wave, counted from the show's start, or at once where that has passed.
/// </para>
/// </summary>
internal sealed class MotionShow
{
    private const string Scope = "motion";

    private readonly List<WidgetCard> _covered = [];
    private readonly List<Visual> _tilted = [];

    /// <summary>[S-1017] Every visual a keyframe track moves (the cards', the shaken layer): put at rest when the show ends.</summary>
    private readonly List<Visual> _moved = [];
    private readonly Action<MotionShow> _ended;
    private readonly MotionStage _stage;
    private readonly IntroSchedule _schedule;
    private readonly MotionKit _kit;
    private readonly Compositor _compositor;
    private readonly SheetOffsets? _sheets;
    private readonly long _started = Stopwatch.GetTimestamp();

    /// <summary>Batches whose animations have not all completed yet, and whether every card has been added.</summary>
    private int _playing;
    private bool _all;
    private bool _over;

    private MotionShow(MotionStage stage, IntroMode mode, IntroAnimation style, double ms, Action<MotionShow> ended)
    {
        Mode = mode;
        Style = style;
        _stage = stage;
        _ended = ended;
        _compositor = ElementCompositionPreview.GetElementVisual(stage.Layer).Compositor;
        _kit = new MotionKit(_compositor);
        _schedule = IntroSchedule.For(style, mode, ms, [.. stage.Parts.Select(p => p.Wave.Start)]);
        _sheets = IntroSheets.AxisFor(style) is { } axis
            ? IntroSheets.Offsets(stage.Parts.Select(p => p.Rect), axis, axis == SheetAxis.X ? stage.Width : stage.Height)
            : null;
    }

    public IntroMode Mode { get; }

    public IntroAnimation Style { get; }

    /// <summary>The show has ended: its animations completed, or it was stopped.</summary>
    public bool Over => _over;

    /// <summary>The full-screen overlay while it plays.</summary>
    public HyperspaceOverlay? Overlay { get; private set; }

    /// <summary>
    /// Start a show <paramref name="ms"/> long in all ([S-1760]): the overlay, the wave and every
    /// widget's own animation fit inside it. <paramref name="mountOverlay"/> puts the overlay's element under the widgets
    /// before anything starts, so its first frame is already black. The cards follow through <see cref="Add"/> and
    /// <see cref="Complete"/>. <paramref name="ended"/> runs once, on the UI thread, when the last finite animation has finished.
    /// </summary>
    public static MotionShow Start(
        MotionStage stage,
        IntroMode mode,
        IntroAnimation style,
        double ms,
        Action<FrameworkElement> mountOverlay,
        Action<MotionShow> ended)
    {
        var show = new MotionShow(stage, mode, style, ms, ended);
        if (show._schedule.Overlay)
        {
            show.Overlay = new HyperspaceOverlay(stage.Width, stage.Height, show._schedule);
            mountOverlay(show.Overlay.Element);
            show.InBatch(() =>
            {
                show.Overlay.StartTimeline(show._kit);
                show.Shake();
            });

            // Loops and expressions never finish, so they stay out of the batch; they leave with the
            // elements that carry them.
            show.Overlay.StartField(show._kit);
        }

        Log.Debug(Scope, $"intro {mode}/{style} {show._schedule.TotalMs:0} ms over {stage.Parts.Count} widget(s){(show.Overlay is null ? string.Empty : ", with the overlay")}");
        return show;
    }

    /// <summary>[S-23502] Cards of the stage, each with its part's index, take their places in the show; before the frame that first draws them.</summary>
    public void Add(IReadOnlyList<(WidgetCard Card, int Part)> cards)
    {
        if (_over || cards.Count == 0)
        {
            return;
        }

        var late = Stopwatch.GetElapsedTime(_started).TotalMilliseconds;
        var tiles = new List<HackerTile.Built>();
        InBatch(() =>
        {
            foreach (var (card, part) in cards)
            {
                if (IntroMotion.UsesTiles(Style))
                {
                    tiles.Add(Cover(card, part, late));
                }
                else if (IntroTracks.For(Style) is { } tracks)
                {
                    Animate(card, _stage.Parts[part], tracks, Math.Max(0, _schedule.DelayMs(part) - late));
                }
            }
        });

        foreach (var built in tiles)
        {
            built.StartLoops(_kit);
        }
    }

    /// <summary>[S-23502] No further card comes: the show ends when what runs has finished.</summary>
    public void Complete()
    {
        _all = true;
        if (_playing == 0)
        {
            Finish();
        }
    }

    /// <summary>Run <paramref name="start"/>, whose finite animations the show waits for.</summary>
    private void InBatch(Action start)
    {
        var batch = _compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        _playing++;
        batch.Completed += (_, _) =>
        {
            _playing--;
            if (_all && _playing == 0)
            {
                Finish();
            }
        };

        try
        {
            start();
        }
        finally
        {
            // Ended whatever happened above, so a failure part-way still completes and cleans up.
            batch.End();
        }
    }

    /// <summary>
    /// End the show now: a view change replaces it, a later layout pass ends it ([S-1017]), or the surface
    /// closes. Every card is put at rest at once (<see cref="IntroPose.Rest"/>), wherever its animations
    /// had got to or whether they ever ran; tiles and the overlay go at once.
    /// </summary>
    public void Stop() => Finish();

    private void Animate(WidgetCard card, MotionPart part, IntroTracks tracks, double delayMs)
    {
        var start = Style switch
        {
            IntroAnimation.Hyperspace => Hyperspace.FromOffset(part.Rect, _stage.Width, _stage.Height),
            _ when _sheets is { } sheets && IntroSheets.AxisFor(Style) is { } axis => IntroSheets.StartFor(part.Rect, axis, sheets),
            _ => (0.0, 0.0),
        };

        var ms = _schedule.WidgetMs;
        var visual = ElementCompositionPreview.GetElementVisual(card);
        _moved.Add(visual);

        // [S-23511] The point the card turns and grows about is its body's, seen from the card: cards that are one sheet move as one.
        // Flip turns about the painted surface's top edge, toward the viewer.
        var tilts = tracks.Axis == IntroAxis.Tilt;
        var body = part.Wave.Body;
        var pivot = new Vector3(
            (float)(body.X + (body.Width / 2) - part.Cell.X),
            (float)(body.Y + (tilts ? 0 : body.Height / 2) - part.Cell.Y),
            0);
        visual.CenterPoint = pivot;
        visual.RotationAxis = tilts ? Vector3.UnitX : Vector3.UnitZ;

        if (tracks.Perspective)
        {
            // Perspective about the same pivot. Flat at rest — a z = 0 point is untouched by it — and
            // reset at the end anyway, so a card never keeps a transform it did not ask for.
            var perspective = Matrix4x4.Identity;
            perspective.M34 = -1f / (float)IntroTracks.PerspectiveDips;
            visual.TransformMatrix = Matrix4x4.CreateTranslation(-pivot) * perspective * Matrix4x4.CreateTranslation(pivot);
            _tilted.Add(visual);
        }

        if (tracks.Opacity.Length > 0)
        {
            visual.StartAnimation("Opacity", _kit.Scalar(tracks.Opacity, ms, delayMs));
        }

        if (tracks.Scale.Length > 0)
        {
            visual.StartAnimation("Scale", _kit.Scale(tracks.Scale, ms, delayMs));
        }

        if (tracks.Move.Length > 0)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(card, true);
            visual.StartAnimation("Translation", _kit.Move(tracks.Move, start, ms, delayMs));
        }

        if (tracks.Rotation.Length > 0)
        {
            visual.StartAnimation("RotationAngleInDegrees", _kit.Scalar(tracks.Rotation, ms, delayMs));
        }
    }

    /// <summary>[S-1007] The card's tile, opaque at once, fading out on its own timing; the card came <paramref name="late"/> ms into the show.</summary>
    private HackerTile.Built Cover(WidgetCard card, int part, double late)
    {
        var (width, height) = SizeOf(card);
        var tile = HackerTile.Build(part, width, height, _stage.CornerRadius);
        card.SetMotionCover(tile.Tile);
        _covered.Add(card);

        var timing = _schedule.Tile(part);
        ElementCompositionPreview.GetElementVisual(tile.Tile).StartAnimation("Opacity", _kit.FadeOut(Math.Max(0, timing.RevealMs - late), timing.FadeMs));
        return tile;
    }

    /// <summary>
    /// A card's cell size. A card created by the same layout pass has its size set but not yet
    /// measured, so the set size stands in until the first arrange.
    /// </summary>
    private static (double Width, double Height) SizeOf(WidgetCard card)
    {
        static double Pick(double actual, double set) => actual > 0 ? actual : double.IsFinite(set) ? set : 0;
        return (Pick(card.ActualWidth, card.Width), Pick(card.ActualHeight, card.Height));
    }

    /// <summary>[S-1006] The widget layer takes the warp's hits, on the overlay's scaled clock; the stars stay steady.</summary>
    private void Shake()
    {
        var visual = ElementCompositionPreview.GetElementVisual(_stage.Layer);
        _moved.Add(visual);
        visual.CenterPoint = new Vector3((float)(_stage.Width / 2), (float)(_stage.Height / 2), 0);
        visual.RotationAxis = Vector3.UnitZ;
        ElementCompositionPreview.SetIsTranslationEnabled(_stage.Layer, true);

        var move = Hyperspace.Shake.Select(k => new MoveKey(k.At, 0, k.X, k.Y, MotionEase.Linear)).ToArray();
        var roll = Hyperspace.Shake.Select(k => new MotionKey(k.At, k.Degrees, MotionEase.Linear)).ToArray();
        var duration = _schedule.Scaled(Hyperspace.ShakeMs);
        var delay = _schedule.Scaled(Hyperspace.StaticMs);
        visual.StartAnimation("Translation", _kit.Move(move, (0, 0), duration, delay));
        visual.StartAnimation("RotationAngleInDegrees", _kit.Scalar(roll, duration, delay));
    }

    /// <summary>
    /// [S-1017] A visual at rest: its tracks stopped and every animated property at the identity, set
    /// outright. A finished show's tracks already ended there; a stopped one, or one whose compositor
    /// never ran it (its batch never completed), would otherwise keep a card at its start pose, unseen.
    /// </summary>
    private static void AtRest(Visual visual)
    {
        var rest = IntroPose.Rest;
        visual.StopAnimation("Opacity");
        visual.StopAnimation("Scale");

        // A card this show never moved has no Translation, and stopping one it has not is refused.
        if (visual.Properties.TryGetVector3("Translation", out _) == CompositionGetValueStatus.Succeeded)
        {
            visual.StopAnimation("Translation");
        }

        visual.StopAnimation("RotationAngleInDegrees");
        visual.Opacity = (float)rest.Opacity;
        visual.Scale = new Vector3((float)rest.Scale, (float)rest.Scale, 1);
        visual.RotationAngleInDegrees = (float)rest.Rotation;
        visual.Properties.InsertVector3("Translation", new Vector3((float)rest.X, (float)rest.Y, 0));
    }

    private void Finish()
    {
        if (_over)
        {
            return;
        }

        _over = true;

        try
        {
            foreach (var card in _covered)
            {
                card.SetMotionCover(null);
            }

            foreach (var visual in _tilted)
            {
                visual.TransformMatrix = Matrix4x4.Identity;
            }

            foreach (var visual in _moved)
            {
                // One card that refuses must not leave the others mid-flight.
                try
                {
                    AtRest(visual);
                }
                catch (Exception ex)
                {
                    Log.Error(Scope, "a card could not be put at rest after its intro", ex);
                }
            }

            Overlay?.Dispose();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "taking an intro down failed", ex);
        }

        _covered.Clear();
        _tilted.Clear();
        _moved.Clear();

        try
        {
            _ended(this);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "the surface failed to hear an intro end", ex);
        }
    }
}
