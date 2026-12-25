using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>[S-22950] The rectangles of a picture as <see cref="MeterPictures"/> lays them. They are kept and written again, only where one changed.</summary>
internal sealed partial class MeterPiecesView : Canvas
{
    private readonly List<(Border Element, MeterPiece? Shown)> _pieces = [];

    public MeterPiecesView()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
    }

    public void Show(IReadOnlyList<MeterPiece> pieces)
    {
        for (var i = 0; i < pieces.Count; i++)
        {
            if (i == _pieces.Count)
            {
                var made = new Border();
                _pieces.Add((made, null));
                Children.Add(made);
            }

            var (element, shown) = _pieces[i];
            var piece = pieces[i];
            if (shown == piece)
            {
                continue;
            }

            (element.Width, element.Height, element.Opacity) = (piece.Box.Width, piece.Box.Height, piece.Strength);
            element.CornerRadius = new CornerRadius(piece.Start, piece.End, piece.End, piece.Start);
            SetLeft(element, piece.Box.X);
            SetTop(element, piece.Box.Y);
            if (shown?.Role != piece.Role)
            {
                element.Background = Family.Brush(piece.Role);
            }

            _pieces[i] = (element, piece);
        }

        while (_pieces.Count > pieces.Count)
        {
            Children.RemoveAt(_pieces.Count - 1);
            _pieces.RemoveAt(_pieces.Count - 1);
        }
    }
}
