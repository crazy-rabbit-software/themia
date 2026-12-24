using Microsoft.UI.Xaml;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Widget.Calendar;

/// <summary>[S-21820] A face drawn once for its size: every part in the box its rule gave it. A new size is a new face.</summary>
internal sealed partial class CardPanel : PlacedPanel
{
    private readonly List<(UIElement Part, GraphBox Box)> _stood = [];

    /// <summary>Stand <paramref name="part"/> in <paramref name="box"/>, over what stands already.</summary>
    public void Stand(UIElement part, GraphBox box) => _stood.Add((part, box));

    public void Stand(UIElement part, double x, double y, double width, double height) => Stand(part, new GraphBox(x, y, width, height));

    protected override void Lay(double width, double height)
    {
        // A part's top on a whole device pixel, or the scrolled words under it lose their lowest line of pixels.
        var scale = XamlRoot?.RasterizationScale ?? 1;
        foreach (var (part, box) in _stood)
        {
            Put(part, box with { Y = Math.Round(box.Y * scale) / scale });
        }
    }
}
