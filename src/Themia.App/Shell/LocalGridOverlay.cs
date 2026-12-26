using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.Core.Geometry;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.App.Shell.Motion;

namespace Themia.App.Shell;

/// <summary>
/// [S-11874] The local grid of a move: the grid lines only round the box the block lands in, fading out with their
/// distance from it (<see cref="LocalGrid"/>), and the target's cells lit in the accent's wash. Fades in as the move
/// starts and out, slower ([S-11886]), as it lands. [S-11890] Where a screen's lines are is worked out once for it; a new
/// target draws the small picture round it again ([S-24304], <see cref="LocalGridPicture"/>) and moves the lit box. The
/// picture is let go once it has faded.
/// </summary>
internal sealed partial class LocalGridOverlay : Canvas
{
    private readonly SolidColorBrush _ink = (SolidColorBrush)DesignApplier.Brush("TextFillColorPrimaryBrush", Colors.Gray);
    private readonly Image _picture = new() { Stretch = Stretch.Fill, IsHitTestVisible = false };
    private readonly Rectangle _lit = new()
    {
        Fill = HexBrush.Wash(ColourRole.Accent),
        IsHitTestVisible = false,
    };

    private FracRect? _target;
    private LocalGridPicture? _lines;
    private WriteableBitmap? _pixels;
    private byte[] _drawn = [];
    private HeldTimer? _faded;

    public LocalGridOverlay()
    {
        IsHitTestVisible = false;
        Opacity = 0;
        Children.Add(_lit);
        Children.Add(_picture);
    }

    /// <summary>
    /// Show the local grid round <paramref name="target"/> on a screen of <paramref name="metrics"/> drawn at
    /// <paramref name="scale"/>, or fade it out with null.
    /// </summary>
    public void Show(FracRect? target, ScreenMetrics metrics, double scale)
    {
        if (target is not { } box || !metrics.IsUsable)
        {
            // [S-11886] Out slower than in: the grid lingers a moment where the block landed.
            if (_target is not null)
            {
                _faded ??= new HeldTimer(DispatcherQueue, LetGo);
                _faded.Start(TimeSpan.FromMilliseconds(LocalGrid.FadeOutMs * 2));
            }

            Fade(LocalGrid.FadeOutMs, 0);
            _target = null;
            return;
        }

        _faded?.Stop();
        var prepared = Prepare(metrics, scale);
        if (prepared || _target != box)
        {
            _target = box;
            Place(box, metrics, scale);
        }

        Fade(LocalGrid.FadeInMs, 1);
    }

    /// <summary>
    /// [S-11890] Work out where the lines of a screen of <paramref name="metrics"/> at <paramref name="scale"/> are, if that is not
    /// known yet, so the first move on a surface has only its picture to draw; true when it was done now.
    /// </summary>
    public bool Prepare(ScreenMetrics metrics, double scale)
    {
        if (!metrics.IsUsable || _lines?.Is(metrics, scale) == true)
        {
            return false;
        }

        _lines = new LocalGridPicture(metrics, scale);
        return true;
    }

    /// <summary>The fade is over: the picture goes.</summary>
    private void LetGo()
    {
        if (_target is null)
        {
            _picture.Source = _pixels = null;
            _drawn = [];
        }
    }

    /// <summary>Fade to <paramref name="to"/> over <paramref name="ms"/>, the transition set before the opacity changes.</summary>
    private void Fade(double ms, double to)
    {
        if (Math.Abs(Opacity - to) < 1e-9)
        {
            return;
        }

        OpacityTransition = SystemMotion.AnimationsEnabled ? new ScalarTransition { Duration = TimeSpan.FromMilliseconds(ms) } : null;
        Opacity = to;
    }

    /// <summary>The lines round <paramref name="target"/>, and the lit box.</summary>
    private void Place(FracRect target, ScreenMetrics metrics, double scale)
    {
        var s = scale > 0 && double.IsFinite(scale) ? scale : 1;
        var (x, y, width, height) = _lines?.Box(target) ?? default;
        _picture.Visibility = width > 0 && height > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (width > 0 && height > 0)
        {
            if (_pixels is null || _pixels.PixelWidth != width || _pixels.PixelHeight != height)
            {
                _pixels = new WriteableBitmap(width, height);
                _drawn = new byte[width * height * 4];
                _picture.Source = _pixels;
                _picture.Width = width / s;
                _picture.Height = height / s;
            }

            _lines!.Draw(target, MemoryMarshal.Cast<byte, uint>(_drawn.AsSpan()), Colours());
            _drawn.CopyTo(_pixels.PixelBuffer);
            _pixels.Invalidate();
            SetLeft(_picture, x / s);
            SetTop(_picture, y / s);
        }

        var lit = LocalGrid.Lit(target, metrics, scale);
        SetLeft(_lit, lit.X);
        SetTop(_lit, lit.Y);
        _lit.Width = lit.Width;
        _lit.Height = lit.Height;
    }

    /// <summary>The line's colour at each step of its strength, premultiplied BGRA.</summary>
    private uint[] Colours()
    {
        var colour = _ink.Color;
        return [.. LocalGridPicture.Strengths(colour.A / 255.0 * _ink.Opacity).Select(strength =>
        {
            uint Part(byte part) => (uint)Math.Round(part * strength);
            return ((uint)Math.Round(255 * strength) << 24) | (Part(colour.R) << 16) | (Part(colour.G) << 8) | Part(colour.B);
        })];
    }
}
