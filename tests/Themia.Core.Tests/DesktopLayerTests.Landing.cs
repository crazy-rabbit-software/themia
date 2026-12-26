using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-5591] The reconcile lands a dropped file in the view of the display it was dropped on.</summary>
public sealed partial class DesktopLayerTests
{
    private static void NearRect(FracRect expected, FracRect? actual)
    {
        Assert.NotNull(actual);
        var got = actual.Value;
        Assert.True(Math.Abs(expected.X - got.X) < 1e-9 && Math.Abs(expected.Y - got.Y) < 1e-9 && Math.Abs(expected.W - got.W) < 1e-9 && Math.Abs(expected.H - got.H) < 1e-9, $"expected {expected}, got {got}");
    }

    [Fact]
    public void S5591_S5526_the_reconcile_lands_a_spotted_arrival_in_its_view_at_its_point_and_on_every_other_all_view()
    {
        var state = TwoViews(out var home, out var work);
        var screen = new ScreenMetrics(1000, 1000) { Allowed = new FracRect(0, 0, 1, 1) };
        var plan = DesktopReconcile.Plan(state, [File("photo.jpg"), File("other.txt")], []);

        // The arrivals come in DesktopItemOrder (other.txt, photo.jpg): photo.jpg was dropped on the display showing Work.
        var unplaced = DesktopReconcile.Apply(
            state, plan, screen, _ => new SizeDip(100, 250), Create,
            [null, new DesktopLandingSpot(work.Id, 0.55, 0.3)],
            _ => screen);

        Assert.Empty(unplaced);

        // [S-5526] Both views show all desktop icons: each gets both, photo.jpg at its point on Work only.
        Assert.Equal([Desk + "other.txt", Desk + "photo.jpg"], Keys(home));
        Assert.Equal([Desk + "other.txt", Desk + "photo.jpg"], Keys(work));
        // [S-11876] Centred on the point (its corner at 0.5, 0.175), on the widget grid's lines.
        NearRect(new FracRect(0.5, 0.18, 0.1, 0.25), work.Design.Widgets[1].Rect);
        Assert.Equal(home.Design.Widgets[0].Rect.Y, home.Design.Widgets[1].Rect.Y, 9); // beside other.txt on Home, at its first free spot
    }
}
