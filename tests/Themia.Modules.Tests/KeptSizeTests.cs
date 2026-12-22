using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Widget.Fence;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-20068] A changed setting keeps the card's size (WR-144, owner, 2026-12-22: "when changing settings the size of the
/// widget should generally be kept the same. right now it changes and relayouts."): the card moves on an axis only where
/// what it now shows cannot stand in it, and then to the nearest size that holds it. Real kinds, sizes in DIPs, on a display
/// of 2560 x 1440 with a 48-DIP taskbar.
/// </summary>
public sealed class KeptSizeTests
{
    private const double W = 2560, H = 1440;

    private static readonly SurfaceMetrics Real = new("home", new ScreenMetrics(W, H) { Allowed = new FracRect(0, 0, 1, 1392 / H) }, 1, Settled: true);

    /// <summary>A card at 400,300 of <paramref name="size"/> holding <paramref name="config"/>, on a view a display shows, noted; <see cref="Then"/> changes a setting of it.</summary>
    private sealed class Placed
    {
        private readonly AppState _state = AppState.CreateDefault();
        private readonly SizingNotes _notes = new();

        public Placed(WidgetConfig config, double width, double height)
        {
            Widget = WidgetInstance.Create(config.Kind, new FracRect(400 / W, 300 / H, width / W, height / H));
            Widget.Config = config;
            _state.Views.Clear();
            _state.Views.Add(new ViewState { Id = "home", Name = "Home" }.Holding([Widget]));
            _notes.NoteAll(_state);
        }

        public WidgetInstance Widget { get; }

        /// <summary>Change a setting and refit, as the host's every change does; the card's size after it. Its top-left stays.</summary>
        public (double Width, double Height) Then(Action<WidgetInstance> change)
        {
            change(Widget);
            _notes.Refit(_state, [Real]);
            Assert.Equal((400.0, 300.0), (Math.Round(Widget.Rect.X * W, 6), Math.Round(Widget.Rect.Y * H, 6)));
            return (Math.Round(Widget.Rect.W * W, 6), Math.Round(Widget.Rect.H * H, 6));
        }
    }

    [Fact]
    public void S20068_another_list_type_keeps_the_card_where_its_items_can_stand_in_it()
    {
        // Drives, a new one (300 x 180): a table's natural is 320 x 120, a grid's 240 x 100. The card stays as it is.
        var drives = new Placed(new DrivesConfig(), 300, 180);
        Assert.Equal((300, 180), drives.Then(w => ((DrivesConfig)w.Config).Style = ItemStyle.Table));
        Assert.Equal((300, 180), drives.Then(w => ((DrivesConfig)w.Config).Style = ItemStyle.Grid));
        Assert.Equal((300, 180), drives.Then(w => ((DrivesConfig)w.Config).Style = ItemStyle.List));

        // 220 wide is under a table's least: it grows to that (260) and no further, and the list keeps that.
        var narrow = new Placed(new DrivesConfig(), 220, 180);
        Assert.Equal((260, 180), narrow.Then(w => ((DrivesConfig)w.Config).Style = ItemStyle.Table));
        Assert.Equal((260, 180), narrow.Then(w => ((DrivesConfig)w.Config).Style = ItemStyle.List));
    }

    [Fact]
    public void S20191_a_horizontal_list_keeps_the_card_as_tall_as_it_was_and_so_does_the_list_after_it()
    {
        // WR-153, owner, 2026-12-22: "it should keep the size and just have the empty space beneath it." The head and the one
        // line are 130 of the card's 400; the rest is empty.
        var people = new Placed(new ContactsConfig(), 300, 400);
        Assert.Equal((300, 400), people.Then(w => ((ContactsConfig)w.Config).Style = ItemStyle.RowList));
        Assert.Equal((300, 400), people.Then(w => ((ContactsConfig)w.Config).Style = ItemStyle.List));

        // A card under the line's height still grows to it, and a new one is one line tall.
        Assert.Equal((300, 130), new Placed(new ContactsConfig(), 300, 100).Then(w => ((ContactsConfig)w.Config).Style = ItemStyle.RowList));
        Assert.Equal(130, SizeFit.Of(new ContactsConfig { Style = ItemStyle.RowList }).Natural.Height);

        // A fence's too, at any whole cells.
        var fence = new Placed(new FenceConfig { Style = ItemStyle.Grid }, 320, 430);
        Assert.Equal((320, 430), fence.Then(w => ((FenceConfig)w.Config).Style = ItemStyle.RowList));
        Assert.Equal((320, 430), fence.Then(w => ((FenceConfig)w.Config).Style = ItemStyle.Grid));
    }

    [Fact]
    public void S20191_one_item_on_a_lower_base_keeps_the_card_as_tall_as_it_was()
    {
        // A person 60 tall on the row, 30 on the thin row; a tile at 300 wide 270 tall by its shape.
        var person = new Placed(new ContactConfig { Base = ItemBase.Row }, 300, 60);
        Assert.Equal((300, 60), person.Then(w => ((ContactConfig)w.Config).Base = ItemBase.Thin));
        Assert.Equal((300, 60), person.Then(w => ((ContactConfig)w.Config).Base = ItemBase.Row));

        var tile = new Placed(new ContactConfig { Base = ItemBase.Tile }, 110, 100);
        Assert.Equal(100, tile.Then(w => ((ContactConfig)w.Config).Base = ItemBase.Row).Height);
    }

    [Fact]
    public void S20068_another_density_makes_the_rows_taller_and_the_card_not()
    {
        // Tasks, a new one: 300 x 240 Compact, whose natural is 420 Regular. Fewer tasks stand in the same card.
        var tasks = new Placed(new TasksConfig(), 300, 240);
        Assert.Equal((300, 240), tasks.Then(w => ((TasksConfig)w.Config).Density = ItemDensity.Regular));
        Assert.Equal((300, 240), tasks.Then(w => ((TasksConfig)w.Config).Density = ItemDensity.Compact));

        // At its Compact least (90) the head, one Regular task and the add row do not stand in it: 120, their least.
        var least = new Placed(new TasksConfig(), 300, 90);
        Assert.Equal((300, 120), least.Then(w => ((TasksConfig)w.Config).Density = ItemDensity.Regular));
    }

    [Fact]
    public void S20069_S20191_a_reading_given_a_graph_below_grows_to_its_least_and_keeps_that_without_it()
    {
        // The item is 60 tall and nothing else; the item over its graph 90 at the least and 120 new.
        var cpu = new Placed(new CpuConfig(), 300, 60);
        Assert.Equal((300, 90), cpu.Then(w => ((CpuConfig)w.Config).Style = CpuStyle.GraphBelow));
        Assert.Equal((300, 90), cpu.Then(w => ((CpuConfig)w.Config).Style = CpuStyle.Number));

        var tall = new Placed(new CpuConfig { Style = CpuStyle.GraphBelow }, 400, 250);
        Assert.Equal((400, 250), tall.Then(w => ((CpuConfig)w.Config).Style = CpuStyle.GraphBehind));
    }

    [Fact]
    public void S20069_a_face_that_scales_as_one_comes_down_to_what_its_width_takes_and_a_tile_to_its_shape()
    {
        // The gauge at 300 wide is at most 240 tall ([S-17100]); under that the card keeps its height.
        Assert.Equal((300, 240), new Placed(new CpuConfig { Style = CpuStyle.GraphBelow }, 300, 400).Then(w => ((CpuConfig)w.Config).Style = CpuStyle.Gauge));
        Assert.Equal((300, 200), new Placed(new CpuConfig { Style = CpuStyle.GraphBelow }, 300, 200).Then(w => ((CpuConfig)w.Config).Style = CpuStyle.Gauge));
    }

    [Fact]
    public void S20068_a_list_made_transparent_keeps_its_size_and_so_does_one_put_on_its_card()
    {
        // Three drives stand 180 on the card and 200 with the two blocks between them: the card stays 180, new or sized.
        var drives = new Placed(new DrivesConfig(), 300, 180);
        Assert.Equal((300, 180), drives.Then(w => w.Background = FillChoice.Transparent()));
        Assert.Equal((300, 180), drives.Then(w => w.Background = FillChoice.Default()));

        // A grid's least is two cells, and the block between them where they stand apart: 160 grows to 170 and stays there.
        var people = new Placed(new ContactsConfig { Style = ItemStyle.Grid }, 160, 130);
        Assert.Equal((170, 130), people.Then(w => w.Background = FillChoice.Transparent()));
        Assert.Equal((170, 130), people.Then(w => w.Background = FillChoice.Default()));
    }

    [Fact]
    public void S20304_a_title_bar_moved_or_hidden_keeps_the_card_and_shown_again_grows_it_only_under_its_least()
    {
        foreach (var kind in ModuleCatalog.Widgets.Where(w => w.CreateDefault() is IHeaded))
        {
            void Stand(WidgetInstance w, HeadPlace place) => RollUps.Stand(((IHeaded)w.Config).Head, place);
            var natural = kind.Sizing(kind.CreateDefault()).Natural;
            var size = (Math.Ceiling(natural.Width / 10) * 10, Math.Ceiling(natural.Height / 10) * 10);
            var card = new Placed(kind.CreateDefault(), size.Item1, size.Item2);
            foreach (var place in new[] { HeadPlace.Bottom, HeadPlace.Top, HeadPlace.Hidden, HeadPlace.Bottom, HeadPlace.Hidden, HeadPlace.Top })
            {
                Assert.Equal(size, card.Then(w => Stand(w, place)));
            }
        }

        // A note at the least its text takes with no title bar: the bar's 30 on it again, wherever it stands, and no more.
        var note = new Placed(new NotesConfig { Head = { Place = HeadPlace.Hidden } }, 160, 80);
        Assert.Equal((160, 110), note.Then(w => RollUps.Stand(((IHeaded)w.Config).Head, HeadPlace.Bottom)));
        Assert.Equal((160, 110), note.Then(w => RollUps.Stand(((IHeaded)w.Config).Head, HeadPlace.Top)));
        Assert.Equal((160, 110), note.Then(w => RollUps.Stand(((IHeaded)w.Config).Head, HeadPlace.Hidden)));
    }

    [Fact]
    public void S20068_a_stock_given_the_shares_owned_keeps_its_size_and_a_narrow_one_grows_to_its_least()
    {
        Assert.Equal((300, 60), new Placed(new StockConfig(), 300, 60).Then(w => ((StockConfig)w.Config).SharesOwned = 12));

        // A price alone stands in 250; what the shares are worth, with the change, takes 300 at the least.
        var narrow = new Placed(new StockConfig(), 250, 60);
        Assert.Equal((300, 60), narrow.Then(w => ((StockConfig)w.Config).SharesOwned = 12));
        Assert.Equal((300, 60), narrow.Then(w => ((StockConfig)w.Config).SharesOwned = null));
    }
}
