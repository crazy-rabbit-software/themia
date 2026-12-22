using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Widget.DesktopItem;
using Themia.Widget.Fence;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-20464] Several icons let go together on a rolled-up fence's title bar, and Undo, with the real kinds and the app's own log.</summary>
public sealed class FenceTitleUndoTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1536, 864);

    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);

    private static readonly (double W, double H) Box = DesktopGrid.IconSize(DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below), Screen);

    private static string Id(string name) => "icon-" + name;

    private static WidgetInstance Icon(char name, FracRect rect) => new() { Id = "icon-" + name, Config = new DesktopItemConfig { Item = Desk + name }, Rect = rect };

    [Theory]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.List)]
    [InlineData(ItemStyle.RowList)]
    public void S20464_several_icons_let_go_on_a_rolled_up_title_bar_go_in_together_and_undo_gives_them_back(ItemStyle kind)
    {
        var view = ViewState.Create("Home", Grid);
        var config = new FenceConfig { Items = [Desk + "a", Desk + "b", Desk + "c"], Style = kind, Head = new HeadConfig { RollUp = true, RolledUp = true } };
        var fence = new WidgetInstance { Id = "fence", Config = config, Rect = new FracRect(40.0 / Grid.Cols, 5.0 / Grid.Rows, 0.32, 0.45) };
        view.Add(fence);
        view.AddRange("abc".Select(c => Icon(c, default)));
        view.AddRange("xyz".Select((c, i) => Icon(c, new FracRect(5.0 / Grid.Cols, (5.0 / Grid.Rows) + (i * Box.H), Box.W, Box.H))));
        var layout = view.OnlyLayout();
        DesktopFences.Lay(layout, Screen);
        var state = new AppState { Views = [view] };
        var history = new LayoutHistory(state);
        var home = layout.Widgets.ToDictionary(w => w.Id, w => w.Rect, StringComparer.Ordinal);

        // y held on the bar, x and z of the free column moved with it; one of the fence's own among them goes to the end too.
        var bar = FenceCells.Standing(fence, layout.Grid);
        var y = home[Id("y")];
        var (dx, dy) = (bar.X + (bar.W / 2) - (y.X + (y.W / 2)), bar.Y + (bar.H / 2) - (y.Y + (y.H / 2)));
        string[] ids = [Id("x"), Id("y"), Id("z"), Id("a")];
        var landed = ids.ToDictionary(id => id, id => home[id] with { X = home[id].X + dx, Y = home[id].Y + dy }, StringComparer.Ordinal);
        var preview = DesktopFences.Preview(FenceIndex.Of(layout), landed, Id("y"), Screen, Box)!;
        Assert.Equal(ids.Order(), preview.Landed.Order());
        Assert.Equal(["icon-a", "icon-b", "icon-c", "icon-x", "icon-z"], preview.Hidden.Order());

        foreach (var id in ids)
        {
            layout.Find(id)!.Rect = landed[id];
        }

        DesktopFences.Land(layout, ids, Id("y"), Screen, Box);
        DesktopFences.Lay(layout, Screen);
        Assert.Equal(["b", "c"], config.Items.Take(2).Select(k => k[^1..]));
        Assert.Equal(["a", "x", "y", "z"], config.Items.Skip(2).Select(k => k[^1..]).Order());

        // One step in the log; taken back, all are where they were, in the fence and out of it.
        Assert.True(history.Commit(state, UndoAction.Move));
        Assert.Equal(1, history.UndoCount);
        Assert.Equal(UndoAction.Move, history.Undo(state));
        var back = state.Views[0].OnlyLayout();
        Assert.Equal(["a", "b", "c"], ((FenceConfig)back.Find("fence")!.Config).Items.Select(k => k[^1..]));
        DesktopFences.Lay(back, Screen);
        Assert.All(home, was => Assert.True(Lattice.Same(was.Value, back.Find(was.Key)!.Rect)));
    }
}
