using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>[S-21514] A timer's bar as <see cref="TimeBars"/> lays it. Its stretches are kept and only those that changed are written again: a tick moves one.</summary>
internal sealed partial class TimeBarView : Canvas
{
    private readonly List<(Border Element, TimePiece Shown)> _pieces = [];

    public TimeBarView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
    }

    public void Show(TimeBar bar, double width, double height)
    {
        var pieces = TimeBars.Pieces(bar, width, height);
        for (var i = 0; i < pieces.Count; i++)
        {
            if (i == _pieces.Count)
            {
                var made = new Border();
                _pieces.Add((made, default));
                Children.Add(made);
            }

            var (element, shown) = _pieces[i];
            if (shown != pieces[i])
            {
                Draw(element, pieces[i], fresh: shown == default || shown.Role != pieces[i].Role);
                _pieces[i] = (element, pieces[i]);
            }
        }

        while (_pieces.Count > pieces.Count)
        {
            Children.RemoveAt(_pieces.Count - 1);
            _pieces.RemoveAt(_pieces.Count - 1);
        }
    }

    private static void Draw(Border element, TimePiece piece, bool fresh)
    {
        (element.Width, element.Height, element.Opacity) = (piece.Box.Width, piece.Box.Height, piece.Strength);
        element.CornerRadius = new CornerRadius(piece.Start, piece.End, piece.End, piece.Start);
        SetLeft(element, piece.Box.X);
        SetTop(element, piece.Box.Y);
        if (fresh)
        {
            element.Background = Family.Brush(piece.Role);
        }
    }
}
