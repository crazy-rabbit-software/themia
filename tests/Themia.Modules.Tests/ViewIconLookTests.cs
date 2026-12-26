using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-24431] A view's desktop icon size and layout, and the boxes made of them, are one undo step; [S-24433] its picture another.</summary>
public sealed class ViewIconLookTests
{
    private static readonly ScreenMetrics Screen = new(1920, 1080);

    [Fact]
    public void S24431_an_undo_puts_the_look_and_the_boxes_back_together()
    {
        var state = new AppState();
        var view = ViewState.Create("Work", GridGeometry.GridDims(Screen));
        var (w, h) = DesktopGrid.IconSize(DesktopLook.Default.Cell, Screen);
        for (var i = 0; i < 3; i++)
        {
            var icon = WidgetInstance.Create(new WidgetId("desktopItem"), GridGeometry.Settle(new FracRect(0.01, 0.02 + (i * h), w, h), Screen));
            ((IDesktopItemConfig)icon.Config).Item = $@"C:\Users\Public\Desktop\{i}.txt";
            view.Add(icon);
        }

        state.Views.Add(view);
        Settled(view);
        var before = LayoutShape.Capture(state);
        var rects = view.Design.Widgets.Select(x => x.Rect).ToList();

        view.IconLook = new DesktopLook(DesktopIconSize.Large, DesktopIconLayout.Beside);
        Assert.True(Settled(view));
        Assert.NotEqual(rects, view.Design.Widgets.Select(x => x.Rect));
        Assert.False(before.SameLayout(LayoutShape.Capture(state)));

        before.RestoreInto(state);

        // The boxes came back with the look: they are not laid a second time.
        Assert.False(Settled(state.Views[0]));
        Assert.Equal(DesktopLook.Default, state.Views[0].IconLook);
        Assert.Equal(rects, state.Views[0].Design.Widgets.Select(x => x.Rect));
    }

    [Fact]
    public void S24433_an_undo_brings_the_picture_before_back()
    {
        var state = new AppState();
        var view = ViewState.Create("Work", GridGeometry.GridDims(Screen));
        view.BackgroundImage = @"C:\Pictures\Sea.jpg";
        state.Views.Add(view);
        var before = LayoutShape.Capture(state);

        Assert.True(ViewOps.SetBackgroundImage(state, view.Id, null));
        Assert.False(before.SameLayout(LayoutShape.Capture(state)));

        before.RestoreInto(state);
        Assert.Equal(@"C:\Pictures\Sea.jpg", state.Views[0].BackgroundImage);
    }

    private static bool Settled(ViewState view)
    {
        var followed = DesktopViews.FollowLook(view, new ArrangementMetrics(Screen, 1, true));
        DesktopFences.Dress(view);
        return followed;
    }
}
