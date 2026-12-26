#if DEBUG
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Shell;
using Themia.Sdk;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-1016] Debug only: freeze intros mid-flight and draw them to PNGs, off-screen.
/// <c>Themia.exe --render motion &lt;outDir&gt;</c>.
/// <para>
/// A render target cannot see compositor animations, so each frame is posed from the same Core data
/// the compositor plays (<see cref="IntroTracks"/>, <see cref="Hyperspace"/>): real cards on a
/// stand-in screen, every card at its own point of the wave. The hacker frame uses the real tiles
/// through the real card hook. What this proves is the choreography — where every widget, star and
/// tile is at a given moment — not the compositor's playback, which only the live app shows.
/// </para>
/// </summary>
internal static class MotionRender
{
    private const double ScreenWidth = 960;
    private const double ScreenHeight = 540;
    private const double IntroMs = 500;

    private static readonly (WidgetId Kind, FracRect Rect)[] Scene =
    [
        (new WidgetId("clock"), new FracRect(0.02, 0.04, 0.17, 0.27)),
        (new WidgetId("cpu"), new FracRect(0.215, 0.04, 0.17, 0.27)),
        (new WidgetId("date"), new FracRect(0.41, 0.04, 0.17, 0.27)),
        (new WidgetId("countdown"), new FracRect(0.605, 0.04, 0.17, 0.27)),
        (new WidgetId("sun"), new FracRect(0.8, 0.04, 0.17, 0.27)),
        (new WidgetId("memory"), new FracRect(0.02, 0.36, 0.17, 0.27)),

        // [S-23511] Two cards that meet: one sheet, one move.
        (new WidgetId("notes"), new FracRect(0.25, 0.36, 0.2, 0.27)),
        (new WidgetId("tasks"), new FracRect(0.45, 0.36, 0.2, 0.27)),
        (new WidgetId("ping"), new FracRect(0.8, 0.36, 0.17, 0.27)),
        (new WidgetId("pomodoro"), new FracRect(0.02, 0.68, 0.17, 0.27)),
        (new WidgetId("battery"), new FracRect(0.215, 0.68, 0.17, 0.27)),
        (new WidgetId("moon"), new FracRect(0.41, 0.68, 0.17, 0.27)),
        (new WidgetId("stopwatch"), new FracRect(0.605, 0.68, 0.17, 0.27)),
        (new WidgetId("gpu"), new FracRect(0.8, 0.68, 0.17, 0.27)),
    ];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Render,
        "motion",
        "<outDir>",
        """
        the intros frozen mid-flight on a stand-in screen of real cards [S-1016]: rest, each keyframe style 250 ms in, the
        wave of Scale and Flip every 80 ms, from the left and (a later view) from the right [S-23510], Sides 60 ms in, Hyperspace's moments (600..3800 ms) and Hacker's tiles over the cards, each a PNG
        """,
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var outDir = run.PathArg(0);
        System.IO.Directory.CreateDirectory(outDir);

        // A stand-in wallpaper, so the veil and the fades read against something.
        var screen = new Grid
        {
            Width = ScreenWidth,
            Height = ScreenHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(255, 38, 70, 110), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(255, 120, 72, 96), Offset = 1 },
                },
            },
        };

        var stars = new Canvas { Width = ScreenWidth, Height = ScreenHeight, Clip = new RectangleGeometry { Rect = new Rect(0, 0, ScreenWidth, ScreenHeight) } };
        var veil = new Rectangle { Fill = new SolidColorBrush(Colors.Black), Opacity = 0 };
        var layer = new Canvas { Width = ScreenWidth, Height = ScreenHeight };
        screen.Children.Add(veil);
        screen.Children.Add(stars);
        screen.Children.Add(layer);

        using var harness = RenderHarness.Open(run);
        harness.MakeWindow("Themia motion render", new Grid { Children = { screen } }).Show(ScreenWidth, ScreenHeight);
        var host = new NoticeRender.RenderCardHost(harness.Ticker);
        var cards = new List<WidgetCard>();
        foreach (var (kind, rect) in Scene)
        {
            var card = new WidgetCard(host, WidgetInstance.Create(kind, rect))
            {
                Width = rect.W * ScreenWidth,
                Height = rect.H * ScreenHeight,
            };

            Canvas.SetLeft(card, rect.X * ScreenWidth);
            Canvas.SetTop(card, rect.Y * ScreenHeight);
            layer.Children.Add(card);
            cards.Add(harness.Track(card));
        }

        await RenderHarness.SettleAsync(screen, "the motion render's cards").ConfigureAwait(true);

        // Each pose is the intro frozen at its moment (the ms in its name are the pose's, not a wait): settled, then drawn.
        async Task Save(string name)
        {
            await RenderHarness.SettleAsync(screen, name + ".png").ConfigureAwait(true);
            await RenderHarness.SaveAsync(screen, System.IO.Path.Combine(outDir, name + ".png"), "motion").ConfigureAwait(true);
        }

        await Save("rest").ConfigureAwait(true);

        // The keyframe styles, 250 ms into a 500 ms intro: the wave shows across the cards.
        foreach (var style in new[] { IntroAnimation.Fade, IntroAnimation.Scale, IntroAnimation.Slide, IntroAnimation.Sides, IntroAnimation.TopBottom, IntroAnimation.Flip, IntroAnimation.Blur })
        {
            PoseCards(cards, style, IntroMode.Startup, 250);
            await Save($"{style}-250ms").ConfigureAwait(true);
        }

        // [S-23510] The wave over the screen: the startup's from the fixed corner, a view change's from a click low on the right.
        foreach (var style in new[] { IntroAnimation.Scale, IntroAnimation.Flip })
        {
            foreach (var ms in new[] { 40.0, 120, 200, 280, 360 })
            {
                PoseCards(cards, style, IntroMode.Startup, ms);
                await Save($"wave-{style}-{ms:000}ms").ConfigureAwait(true);
                PoseCards(cards, style, IntroMode.Transition, ms, new DipPoint(ScreenWidth * 0.75, ScreenHeight * 0.8));
                await Save($"wave-{style}-click-{ms:000}ms").ConfigureAwait(true);
            }
        }

        // Sides early, so the two sheets are visibly travelling as blocks.
        PoseCards(cards, IntroAnimation.Sides, IntroMode.Startup, 60);
        await Save("Sides-60ms").ConfigureAwait(true);

        // Hyperspace: the static field, the tease, cruise streaks, the crash, the veil lifting.
        foreach (var ms in new[] { 600.0, 2300, 2900, 3450, 3800 })
        {
            PoseHyperspace(cards, layer, veil, stars, ms);
            await Save($"Hyperspace-{ms:0}ms").ConfigureAwait(true);
        }

        Reset(cards, layer, veil, stars);

        // Hacker: the real tiles, through the real hook, before any has started to fade.
        for (var i = 0; i < cards.Count; i++)
        {
            var tile = HackerTile.Build(i, cards[i].Width, cards[i].Height, 8);
            cards[i].SetMotionCover(tile.Tile);
        }

        await Save("Hacker-covered").ConfigureAwait(true);

        foreach (var card in cards)
        {
            card.SetMotionCover(null);
        }

        return RenderCommandLine.Passed;
    }

    /// <summary>
    /// Every card as it is <paramref name="ms"/> into the intro, after its own share of the wave
    /// ([S-1760]). Hyperspace is posed on its natural clock (a show <see cref="Hyperspace.NaturalMs"/>
    /// long), so the moments below are the warp's own.
    /// </summary>
    private static void PoseCards(List<WidgetCard> cards, IntroAnimation style, IntroMode mode, double ms, DipPoint? from = null)
    {
        var tracks = IntroTracks.For(style)!;
        DipRect[] cells = [.. Scene.Select(c => new DipRect(c.Rect.X * ScreenWidth, c.Rect.Y * ScreenHeight, c.Rect.W * ScreenWidth, c.Rect.H * ScreenHeight))];
        var wave = IntroWave.Of(cells, [.. cells.Select(_ => true)], [.. cells.Select(_ => -1)], ScreenWidth, ScreenHeight, 1, from ?? IntroWave.Fixed);
        var schedule = IntroSchedule.For(style, mode, style == IntroAnimation.Hyperspace ? Hyperspace.NaturalMs : IntroMs, [.. wave.Select(w => w.Start)]);
        SheetOffsets? sheets = IntroSheets.AxisFor(style) is { } axis
            ? IntroSheets.Offsets(Scene.Select(s => s.Rect), axis, axis == SheetAxis.X ? ScreenWidth : ScreenHeight)
            : null;

        for (var i = 0; i < cards.Count; i++)
        {
            var rect = Scene[i].Rect;
            var start = style switch
            {
                IntroAnimation.Hyperspace => Hyperspace.FromOffset(rect, ScreenWidth, ScreenHeight),
                _ when sheets is { } s && IntroSheets.AxisFor(style) is { } a => IntroSheets.StartFor(rect, a, s),
                _ => (0.0, 0.0),
            };

            var pose = tracks.At((ms - schedule.DelayMs(i)) / schedule.WidgetMs, start);
            Pose(cards[i], tracks, pose, cells[i], wave[i].Body);
        }
    }

    private static void Pose(WidgetCard card, IntroTracks tracks, IntroPose pose, DipRect cell, DipRect body)
    {
        card.Opacity = pose.Opacity;
        var pivot = new Point((body.X + (body.Width / 2) - cell.X) / cell.Width, (body.Y + (body.Height / 2) - cell.Y) / cell.Height);
        card.RenderTransformOrigin = pivot;

        if (tracks.Axis == IntroAxis.Tilt)
        {
            card.RenderTransform = new CompositeTransform { TranslateX = pose.X, TranslateY = pose.Y, ScaleX = pose.Scale, ScaleY = pose.Scale };
            card.Projection = new PlaneProjection { RotationX = pose.Rotation, CenterOfRotationX = pivot.X, CenterOfRotationY = (body.Y - cell.Y) / cell.Height };
            return;
        }

        card.Projection = null;
        card.RenderTransform = new CompositeTransform
        {
            TranslateX = pose.X,
            TranslateY = pose.Y,
            ScaleX = pose.Scale,
            ScaleY = pose.Scale,
            Rotation = pose.Rotation,
        };
    }

    private static void PoseHyperspace(List<WidgetCard> cards, Canvas layer, Rectangle veil, Canvas stars, double ms)
    {
        PoseCards(cards, IntroAnimation.Hyperspace, IntroMode.Startup, ms);

        // The veil holds black to the jump and lifts across the deceleration.
        veil.Opacity = ms <= Hyperspace.JumpMs ? 1 : 1 - IntroTracks.Eased(MotionEase.Settle, (ms - Hyperspace.JumpMs) / Hyperspace.DecelMs);

        // The layer takes the shake.
        var shake = Hyperspace.Shake;
        var f = (ms - Hyperspace.StaticMs) / Hyperspace.ShakeMs;
        layer.RenderTransform = new CompositeTransform
        {
            TranslateX = IntroTracks.Sample([.. shake.Select(k => new MotionKey(k.At, k.X, MotionEase.Linear))], f, 0),
            TranslateY = IntroTracks.Sample([.. shake.Select(k => new MotionKey(k.At, k.Y, MotionEase.Linear))], f, 0),
            Rotation = IntroTracks.Sample([.. shake.Select(k => new MotionKey(k.At, k.Degrees, MotionEase.Linear))], f, 0),
            CenterX = ScreenWidth / 2,
            CenterY = ScreenHeight / 2,
        };

        // The field, from the same closed form the compositor expressions evaluate.
        stars.Children.Clear();
        var radius = Hyperspace.Radius(ScreenWidth, ScreenHeight);
        var sample = Hyperspace.Samples(25, ms)[^1];
        var cx = ScreenWidth / 2;
        var cy = ScreenHeight * Hyperspace.CentreYFraction;

        foreach (var star in Hyperspace.Stars(Hyperspace.StarCount, 1977, radius))
        {
            var d = Hyperspace.Distance(star, sample.Travel, radius);
            var a = Hyperspace.Angle(star, sample.Travel, radius);
            var depth = d / radius;
            var trail = Hyperspace.Streak(star, sample.Level, d, radius);
            var (r, g, b) = Hyperspace.Colour(star, radius);
            stars.Children.Add(new Line
            {
                X1 = cx + (Math.Cos(a) * d),
                Y1 = cy + (Math.Sin(a) * d),
                X2 = cx + (Math.Cos(a) * (d - trail)),
                Y2 = cy + (Math.Sin(a) * (d - trail)),
                Stroke = new SolidColorBrush(Windows.UI.Color.FromArgb(255, r, g, b)),
                StrokeThickness = Hyperspace.Thickness(sample.Level, depth),
                Opacity = Hyperspace.Alpha(star, sample.Level, depth, ms),
            });
        }
    }

    private static void Reset(List<WidgetCard> cards, Canvas layer, Rectangle veil, Canvas stars)
    {
        foreach (var card in cards)
        {
            card.Opacity = 1;
            card.RenderTransform = null;
            card.Projection = null;
        }

        layer.RenderTransform = null;
        veil.Opacity = 0;
        stars.Children.Clear();
    }
}
#endif
