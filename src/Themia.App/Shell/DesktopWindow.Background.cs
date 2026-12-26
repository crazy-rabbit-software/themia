using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Motion;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>
/// [S-24433]..[S-24436] The picture the view shown here stands on, under everything else on the surface. It is content of the
/// transparent surface, never the window's backdrop ([S-27]): until a picture is read, and where a view has none, nothing is drawn
/// and the desktop shows as Windows has it. What the cards frost and the glass reads (<see cref="Backdrop"/>) is always what is
/// drawn here: both change together, once the next picture is read.
/// </summary>
internal sealed partial class DesktopWindow
{
    /// <summary>The pictures' layer, the lowest: the one shown, and while they change the one before over or under it.</summary>
    private readonly Grid _ground = new() { IsHitTestVisible = false };

    /// <summary>What is asked for: the picture's path (empty: none) at the display's size.</summary>
    private (string Path, double Width, double Height) _groundAsked = (string.Empty, 0, 0);

    /// <summary>Counts what was asked, so an answer that comes after another question is dropped.</summary>
    private int _groundTurn;

    /// <summary>The picture shown; null while the desktop shows as Windows has it.</summary>
    private GroundPicture? _groundShown;

    /// <summary>A picture on the surface: held, so nobody lets go of it while it is drawn.</summary>
    private sealed class GroundPicture : IDisposable
    {
        private readonly IReadOnlyList<WallpaperStrip> _strips;

        public GroundPicture(Backdrop backdrop, IReadOnlyList<WallpaperStrip> strips)
        {
            Backdrop = backdrop;
            _strips = strips;
            backdrop.Changed += Held;
            foreach (var strip in strips)
            {
                Layer.Children.Add(new Image { Source = strip.Picture, Stretch = Stretch.Fill });
            }
        }

        public Backdrop Backdrop { get; }

        public Canvas Layer { get; } = new();

        /// <summary>The whole picture over <paramref name="display"/>, the taskbar's strip included ([S-840]).</summary>
        public void Lay(SizeDip display)
        {
            for (var i = 0; i < _strips.Count; i++)
            {
                var image = (Image)Layer.Children[i];
                (image.Width, image.Height) = (display.Width, _strips[i].Height * display.Height);
                Canvas.SetTop(image, _strips[i].Top * display.Height);
            }
        }

        public void Dispose()
        {
            Backdrop.Changed -= Held;
            Layer.Children.Clear();
        }

        private static void Held()
        {
            // ignore: the design's frost was made again, which this picture has none of
        }
    }

    /// <summary>[S-2118] This display's blurred wallpaper, shared by its cards: [S-24435] the view's own picture's while it is drawn, else Windows'.</summary>
    public Backdrop? Backdrop => _groundShown?.Backdrop ?? WindowsBackdrop;

    /// <summary>The desktop as Windows shows it on this display: what a view with no picture of its own stands on.</summary>
    private Backdrop? WindowsBackdrop => AppServices.Backdrops?.For(_monitor.Info.Bounds);

    /// <summary>[S-24433] The picture of the view shown here is drawn, whatever changed it: the view, its picture or the display. In add-view mode none is: a new view has none.</summary>
    private void SyncGround()
    {
        if (_closed || _suspended)
        {
            return;
        }

        _groundShown?.Lay(Metrics.Display);
        var bounds = _monitor.Info.Bounds;
        var path = _addView is null ? ViewForThisMonitor(_host.State).BackgroundImage ?? string.Empty : string.Empty;
        var asked = path.Length == 0 ? (string.Empty, 0, 0) : (path, bounds.Width, bounds.Height);
        if (asked != _groundAsked)
        {
            _groundAsked = asked;
            _ = LoadWatch.Of(TurnGroundAsync(path, ++_groundTurn));
        }
    }

    /// <summary>[S-24434] The file at <paramref name="path"/> came back or went: a display that shows it asks for it again.</summary>
    internal void AskGroundAgain(string path)
    {
        if (string.Equals(_groundAsked.Path, path, StringComparison.OrdinalIgnoreCase))
        {
            _groundAsked = (string.Empty, -1, -1);
            SyncGround();
        }
    }

    private async Task TurnGroundAsync(string path, int turn)
    {
        try
        {
            if (AppServices.Backdrops is not { } backdrops)
            {
                return;
            }

            // Held from the first moment: another display letting go of it meanwhile does not take it away.
            GroundPicture? next = null;
            if (path.Length > 0)
            {
                var backdrop = backdrops.For(_monitor.Info.Bounds, path);
                void Hold()
                {
                    // ignore: held only while it is read
                }

                backdrop.Changed += Hold;
                try
                {
                    var strips = await backdrop.StripsAsync().ConfigureAwait(true);
                    await backdrop.Loaded.ConfigureAwait(true);
                    var shows = strips.Count > 0 && backdrop.Picture is not null;
                    await AppServices.PictureFiles.SayAsync(path, shows).ConfigureAwait(true);
                    next = shows && turn == _groundTurn && !_closed && !_suspended ? new GroundPicture(backdrop, strips) : null;
                }
                finally
                {
                    backdrop.Changed -= Hold;
                }
            }

            if (turn != _groundTurn || _closed || _suspended)
            {
                next?.Dispose();
                backdrops.LetGo();
                return;
            }

            if (next is null)
            {
                if (path.Length > 0)
                {
                    Log.Warn(Scope, $"{_monitor.GdiName}: background image '{BackgroundImage.Name(path)}' cannot be shown; the desktop shows as Windows has it");
                    _host.SettingsAreOutdated();
                }

                if (_groundShown is null)
                {
                    backdrops.LetGo();
                    return;
                }

                // The cards frost over what is behind them from the first frame of it.
                await (WindowsBackdrop?.Loaded ?? Task.CompletedTask).ConfigureAwait(true);
                if (turn != _groundTurn)
                {
                    return;
                }
            }

            ShowGround(next);
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"the view's background image could not be shown on {_monitor.GdiName}", ex);
        }
    }

    /// <summary>
    /// [S-24435] <paramref name="next"/> (null: the desktop as Windows has it) in place of the picture shown, faded over the time the
    /// user's view change takes, at once where nothing moves; the cards and what else pictures the desktop follow in the same frame.
    /// </summary>
    private void ShowGround(GroundPicture? next)
    {
        var before = _groundShown;
        _groundShown = next;
        if (next is not null)
        {
            next.Lay(Metrics.Display);
            _ground.Children.Add(next.Layer);
        }

        var moving = next ?? before;
        var fades = IntroMotion.Plays(IntroMotion.StyleFor(Design, IntroMode.Transition), SystemMotion.AnimationsEnabled) && _root.IsLoaded;
        void Done()
        {
            if (before is not null)
            {
                _ = _ground.Children.Remove(before.Layer);
                before.Dispose();
            }

            // What no display shows any more goes from memory, Windows' own behind a picture too.
            AppServices.Backdrops?.LetGo();
        }

        if (moving is not null && fades)
        {
            var fade = new DoubleAnimation
            {
                From = next is null ? 1 : 0,
                To = next is null ? 0 : 1,
                Duration = TimeSpan.FromMilliseconds(IntroMotion.MsFor(Design, IntroMode.Transition)),
            };
            Storyboard.SetTarget(fade, moving.Layer);
            Storyboard.SetTargetProperty(fade, "Opacity");
            var story = new Storyboard { Children = { fade } };
            story.Completed += (_, _) => Done();
            story.Begin();
        }

        foreach (var card in _cards)
        {
            card.ApplyDesign();
        }

        _keptPreview?.Follow(Backdrop);
        _widgetGallery?.Follow(Backdrop);
        DropRestingGalleries();
        SyncBarMenu();
        if (moving is null || !fades)
        {
            Done();
        }
    }

    /// <summary>[S-24436] The surface pauses or closes: its pictures go, at once.</summary>
    private void DropGround()
    {
        _groundTurn++;
        _groundAsked = (string.Empty, 0, 0);
        _ground.Children.Clear();
        _groundShown?.Dispose();
        _groundShown = null;
        AppServices.Backdrops?.LetGo();
    }

#if DEBUG
    /// <summary>The pictures drawn now, and whether the cards' frost is the view's own picture's: for the checks.</summary>
    internal (int Layers, Backdrop? Own) GroundForCheck => (_ground.Children.Count, _groundShown?.Backdrop);
#endif
}
