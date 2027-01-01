using Themia.Core.Desktop;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20220]..[S-20224] What a fence shows while icons are held over it (owner, 2026-12-22: "reordering should be smoothly and
/// immeadiate preview when dragging"): the drop's own answer, asked before the drop, nothing written.
/// </summary>
public sealed class FencePreviewTests
{
    private const string Desk = @"C:\Users\a\Desktop\";

    private static readonly ScreenMetrics Screen = new(1536, 864);

    private static readonly GridSpace Grid = GridGeometry.GridDims(Screen);

    private static readonly (double W, double H) Box = DesktopGrid.IconSize(DesktopCell.Grid(DesktopIconSize.Medium, DesktopIconLayout.Below), Screen);

    private static WidgetInstance Icon(string name, FracRect rect) => new() { Id = "icon-" + name, Config = new DeskIconFake { Item = Desk + name }, Rect = rect };

    /// <summary>A view with one fence holding a, b, c, ... and the free icons x, y and z beside it, laid.</summary>
    private static (Arrangement Layout, WidgetInstance Fence, FenceFake Config) Made(ItemStyle kind, bool transparent, int count, int scroll = 0, DesktopIconSize size = DesktopIconSize.Medium, HeadPlace head = HeadPlace.Top)
    {
        var view = ViewState.Create("Home", Grid);
        var config = new FenceFake { Items = [.. Enumerable.Range(0, count).Select(i => Desk + (char)('a' + i))], Style = kind, IconSize = size, Scroll = scroll, Head = new HeadConfig { Place = head, RollUp = true } };
        var fence = new WidgetInstance { Id = "fence", Config = config, Rect = new FracRect(40.0 / Grid.Cols, 5.0 / Grid.Rows, 0.32, 0.45) };
        if (transparent)
        {
            fence.Background = FillChoice.Transparent();
        }

        view.Add(fence);
        view.AddRange(Enumerable.Range(0, count).Select(i => Icon(((char)('a' + i)).ToString(), default)));
        for (var i = 0; i < 3; i++)
        {
            view.Add(Icon("xyz"[i].ToString(), new FracRect(5.0 / Grid.Cols, (5.0 / Grid.Rows) + (i * Box.H), Box.W, Box.H)));
        }

        var layout = view.Design;
        DesktopFences.Lay(layout, Screen);
        return (layout, fence, config);
    }

    private static string Id(string name) => "icon-" + name;

    /// <summary>The held icon over the fence's place <paramref name="slot"/>, the others of <paramref name="names"/> moved with it as a block.</summary>
    private static Dictionary<string, FracRect> Over(Arrangement layout, WidgetInstance fence, FenceFake config, int slot, params string[] names)
    {
        var cells = FenceCells.Of(fence, config, Screen).Clamped(config.Items.Count);
        var held = layout.Find(Id(names[0]))!.Rect;
        var moving = names.Select(Id).ToHashSet(StringComparer.Ordinal);
        var at = DesktopFences.DropCell(layout, FenceCells.Cell(cells, slot), Screen, moving);
        return names.ToDictionary(Id, n => layout.Find(Id(n))!.Rect is var r ? r with { X = r.X + at.X - held.X, Y = r.Y + at.Y - held.Y } : default, StringComparer.Ordinal);
    }

    private static FencePreview? Preview(Arrangement layout, Dictionary<string, FracRect> landed, string held)
        => DesktopFences.Preview(FenceIndex.Of(layout), landed, Id(held), Screen, Box);

    public static TheoryData<ItemStyle, bool, int, string, HeadPlace> Moves()
    {
        var moves = new TheoryData<ItemStyle, bool, int, string, HeadPlace>();
        foreach (var kind in new[] { ItemStyle.Grid, ItemStyle.List, ItemStyle.RowList })
        {
            foreach (var transparent in new[] { false, true })
            {
                foreach (var scroll in new[] { 0, 1 })
                {
                    foreach (var names in new[] { "c", "e", "x", "cd", "xy", "xc" })
                    {
                        foreach (var head in Enum.GetValues<HeadPlace>())
                        {
                            moves.Add(kind, transparent, scroll, names, head);
                        }
                    }
                }
            }
        }

        return moves;
    }

    [Theory]
    [MemberData(nameof(Moves))]
    public void S20220_a_held_move_shows_exactly_what_the_drop_gives(ItemStyle kind, bool transparent, int scroll, string names, HeadPlace head)
    {
        var made = Made(kind, transparent, 14, scroll, head: head);
        var shown = FenceCells.Of(made.Fence, made.Config, Screen).Shown;
        Assert.InRange(shown, 2, 40);
        for (var place = 0; place < shown; place++)
        {
            var (layout, fence, config) = Made(kind, transparent, 14, scroll, head: head);
            var slot = FenceCells.Of(fence, config, Screen).Clamped(14).First + place;
            var landed = Over(layout, fence, config, slot, [.. names.Select(c => c.ToString())]);
            var preview = Preview(layout, landed, names[..1])!;
            Assert.Same(fence, preview.Target!.Value.Widget);

            // Let go.
            foreach (var (id, rect) in landed)
            {
                layout.Find(id)!.Rect = rect;
            }

            DesktopFences.Land(layout, [.. landed.Keys], Id(names[..1]), Screen, Box);
            DesktopFences.Lay(layout, Screen);
            var hidden = DesktopFences.Hidden(layout, Screen);

            Assert.Equal(config.Items.Count, preview.Counts["fence"]);
            Assert.Equal(landed.Keys.Order(), preview.Landed.Order());
            foreach (var key in config.Items)
            {
                var icon = layout.Widgets.Single(w => w.Config is DeskIconFake f && f.Item == key);
                if (icon.Id == Id(names[..1]) && hidden.Contains(icon.Id))
                {
                    // Scrolled out by the ones before it: while held it stays on the cell it is over.
                    Assert.DoesNotContain(icon.Id, preview.Hidden);
                    continue;
                }

                Assert.Equal(hidden.Contains(icon.Id), preview.Hidden.Contains(icon.Id));
                Assert.True(Lattice.Same(icon.Rect, preview.Rects[icon.Id]), $"{icon.Id} at place {place}: shown at {preview.Rects[icon.Id]}, dropped at {icon.Rect}");
            }
        }
    }

    [Fact]
    public void S20220_the_others_make_room_and_a_fence_left_closes_up()
    {
        var (layout, fence, config) = Made(ItemStyle.Grid, false, 5);
        var cells = FenceCells.Of(fence, config, Screen);

        // d held over the first place: a, b and c step on, e stays.
        var inside = Preview(layout, Over(layout, fence, config, 0, "d"), "d")!;
        Assert.Equal([1, 2, 3, 0, 4], "abcde".Select(c => Enumerable.Range(0, 5).Single(i => Lattice.Same(inside.Rects[Id(c.ToString())], FenceCells.Cell(cells, i)))));

        // a held off the fence: the others close up, a stands free in the desktop's box.
        var away = new Dictionary<string, FracRect>(StringComparer.Ordinal) { [Id("a")] = layout.Find(Id("a"))!.Rect with { X = 5.0 / Grid.Cols, Y = 60.0 / Grid.Rows } };
        var outside = Preview(layout, away, "a")!;
        Assert.Null(outside.Target);
        Assert.Empty(outside.Landed);
        Assert.Equal(4, outside.Counts["fence"]);
        Assert.True(Lattice.Same(outside.Rects[Id("b")], FenceCells.Cell(cells, 0)));
        Assert.True(Lattice.Same(outside.Rects[Id("a")], away[Id("a")]));
    }

    /// <summary>x held with its middle at (<paramref name="cx"/>, <paramref name="cy"/>), the preview there, and the layout after letting it go there.</summary>
    private static FencePreview Drop(Arrangement layout, double cx, double cy)
    {
        var x = layout.Find(Id("x"))!;
        var free = new FracRect(cx - (Box.W / 2), cy - (Box.H / 2), Box.W, Box.H);
        var landing = DesktopFences.DropCell(layout, free, Screen, new HashSet<string>([x.Id], StringComparer.Ordinal));
        var preview = Preview(layout, new(StringComparer.Ordinal) { [x.Id] = landing }, "x")!;
        x.Rect = landing;
        DesktopFences.Land(layout, [x.Id], x.Id, Screen, Box);
        DesktopFences.Lay(layout, Screen);
        return preview;
    }

    public static TheoryData<ItemStyle, bool, HeadPlace> Fences()
    {
        var fences = new TheoryData<ItemStyle, bool, HeadPlace>();
        foreach (var kind in new[] { ItemStyle.Grid, ItemStyle.List, ItemStyle.RowList })
        {
            foreach (var transparent in new[] { false, true })
            {
                foreach (var head in Enum.GetValues<HeadPlace>())
                {
                    fences.Add(kind, transparent, head);
                }
            }
        }

        return fences;
    }

    [Theory]
    [MemberData(nameof(Fences))]
    public void S20460_the_empty_room_of_the_body_is_the_lists_own(ItemStyle kind, bool transparent, HeadPlace head)
    {
        // Two items: everything under the first row or line is empty, down to a hair over the body's foot.
        foreach (var down in new[] { 0.55, 0.8, 0.999 })
        {
            foreach (var (across, place) in new[] { (0.001, 0), (0.999, 2) })
            {
                var (layout, fence, config) = Made(kind, transparent, 2, head: head);
                fence.Rect = fence.Rect with { H = fence.Rect.H + (3.0 / Grid.Rows) };
                var title = FenceCells.TitleHeight(config, Screen);
                var top = fence.Y + (head == HeadPlace.Bottom ? 0 : title);
                var preview = Drop(layout, fence.X + (across * fence.W), top + (down * (fence.H - title)));

                // A line has one row: the place its x gives. A Grid's and a List's room under their last item is the end.
                var at = kind == ItemStyle.RowList ? place : 2;
                Assert.Same(fence, preview.Target?.Widget);
                Assert.Equal(at, config.Items.IndexOf(Desk + "x"));
                Assert.True(Lattice.Same(layout.Find(Id("x"))!.Rect, preview.Rects[Id("x")]));
                Assert.True(Lattice.Same(FenceCells.Cell(FenceCells.Of(fence, config, Screen), at), preview.Rects[Id("x")]));
            }
        }
    }

    [Theory]
    [InlineData(ItemStyle.Grid, HeadPlace.Top)]
    [InlineData(ItemStyle.List, HeadPlace.Top)]
    [InlineData(ItemStyle.RowList, HeadPlace.Top)]
    [InlineData(ItemStyle.Grid, HeadPlace.Bottom)]
    public void S20461_a_rolled_up_fence_takes_an_icon_let_go_on_its_head(ItemStyle kind, HeadPlace head)
    {
        var (layout, fence, config) = Made(kind, false, 3, head: head);
        Assert.True(RollUps.Roll(config.Head, up: true));
        DesktopFences.Lay(layout, Screen);
        var stands = FenceCells.Standing(fence, layout.Grid);
        var stored = config.Items.ToList();
        var preview = Drop(layout, stands.X + (stands.W / 2), stands.Y + (stands.H / 2));

        // At its end; while it is held only the held icon is drawn, over the head; the box the fence unrolls to is untouched.
        Assert.Same(fence, preview.Target?.Widget);
        Assert.Contains(Id("x"), preview.Landed);
        Assert.Equal(["icon-a", "icon-b", "icon-c"], preview.Hidden.Order());
        Assert.Equal([.. stored, Desk + "x"], config.Items);
        Assert.Contains(Id("x"), DesktopFences.Hidden(layout, Screen));

        // Where its open body would be there is the free desktop: an icon let go there is free.
        var (other, _, free) = Made(kind, false, 3, head: head);
        Assert.True(RollUps.Roll(free.Head, up: true));
        DesktopFences.Lay(other, Screen);
        Assert.Null(Drop(other, fence.X + (fence.W / 2), fence.Y + (fence.H / 2)).Target);
        Assert.Equal(3, free.Items.Count);

        // Searched, it takes none ([S-18810]).
        Assert.Null(DesktopFences.Preview(FenceIndex.Of(other), new Dictionary<string, FracRect>(StringComparer.Ordinal) { [Id("y")] = stands with { W = Box.W } }, Id("y"), Screen, Box,
            new HashSet<string>(["fence"], StringComparer.Ordinal))!.Target);
    }

    [Theory]
    [InlineData(ItemStyle.Grid, DesktopIconSize.Large, HeadPlace.Top, false)]
    [InlineData(ItemStyle.Grid, DesktopIconSize.Medium, HeadPlace.Bottom, true)]
    [InlineData(ItemStyle.List, DesktopIconSize.Large, HeadPlace.Top, false)]
    [InlineData(ItemStyle.List, DesktopIconSize.Medium, HeadPlace.Bottom, true)]
    [InlineData(ItemStyle.RowList, DesktopIconSize.Small, HeadPlace.Top, true)]
    public void S20463_on_a_rolled_up_title_bar_the_held_icon_is_an_icon_under_the_pointer(ItemStyle kind, DesktopIconSize size, HeadPlace head, bool open)
    {
        var (layout, fence, config) = Made(kind, false, 3, size: size, head: head);
        Assert.True(RollUps.Roll(config.Head, up: true));
        config.Head.Peeking = open;
        DesktopFences.Lay(layout, Screen);
        var title = FenceCells.TitleHeight(config, Screen);
        var middle = (head == HeadPlace.Bottom ? fence.Rect.Bottom - title : fence.Y) + (title / 2);
        var icon = DesktopGrid.IconSize(DesktopLook.OnTitle(config).Cell, Screen);
        Assert.Equal(DesktopIconLayout.IconOnly, DesktopLook.OnTitle(config).Drawn);

        // Held by its middle, its corners and by its name's end: the same part of the icon stays under the pointer.
        foreach (var (gx, gy) in new[] { (0.5, 0.5), (0.02, 0.02), (0.98, 0.98) })
        {
            (double X, double Y) pointer = (fence.X + (fence.W / 2), middle);
            var held = new FracRect(pointer.X - (gx * Box.W), pointer.Y - (gy * Box.H), Box.W, Box.H);
            var preview = DesktopFences.Preview(FenceIndex.Of(layout), new Dictionary<string, FracRect>(StringComparer.Ordinal) { [Id("x")] = held }, Id("x"), Screen, Box, pointer: pointer)!;
            var at = preview.Rects[Id("x")];
            Assert.True(preview.AtHead);
            Assert.DoesNotContain(Id("x"), preview.Hidden);
            Assert.Equal((icon.W, icon.H), (at.W, at.H));
            Assert.InRange(pointer.X, at.X - (0.5 / Grid.Cols), at.Right + (0.5 / Grid.Cols));
            Assert.InRange(pointer.Y, at.Y - (0.5 / Grid.Rows), at.Bottom + (0.5 / Grid.Rows));
        }
    }

    [Fact]
    public void S20464_a_sorted_fence_open_for_now_puts_them_by_its_sort_and_keeps_the_held_one_under_the_pointer()
    {
        var (layout, fence, config) = Made(ItemStyle.Grid, false, 3);
        Assert.True(RollUps.Roll(config.Head, up: true));
        config.Head.Peeking = true;
        DesktopFences.Lay(layout, Screen);
        var bar = new FracRect(fence.X + (fence.W / 2) - (Box.W / 2), fence.Y + (FenceCells.TitleHeight(config, Screen) / 2) - (Box.H / 2), Box.W, Box.H);
        var preview = DesktopFences.Preview(FenceIndex.Of(layout), new Dictionary<string, FracRect>(StringComparer.Ordinal) { [Id("x")] = bar, [Id("y")] = bar with { Y = bar.Y + Box.H } }, Id("x"), Screen, Box,
            order: (_, items) => [.. items.OrderDescending(StringComparer.Ordinal)])!;
        var cells = FenceCells.Of(fence, config, Screen);

        // z to a: y first, x's own place beside it empty while it is held on the bar, a last.
        Assert.True(preview.AtHead);
        Assert.True(Lattice.Same(FenceCells.Cell(cells, 0), preview.Rects[Id("y")]));
        Assert.True(Lattice.Same(FenceCells.Cell(cells, 4), preview.Rects[Id("a")]));
        Assert.True(preview.Rects[Id("x")].Y < cells.Top);
    }

    [Fact]
    public void S20221_a_held_move_writes_nothing()
    {
        var (layout, fence, config) = Made(ItemStyle.Grid, true, 6, size: DesktopIconSize.Large);
        var items = config.Items.ToList();
        var rects = layout.Widgets.ToDictionary(w => w.Id, w => w.Rect);

        Preview(layout, Over(layout, fence, config, 1, "x", "c", "y"), "x");
        Preview(layout, new(StringComparer.Ordinal) { [Id("a")] = new FracRect(0.02, 0.8, Box.W, Box.H) }, "a");

        Assert.Equal(items, config.Items);
        Assert.All(layout.Widgets, w => Assert.Equal(rects[w.Id], w.Rect));
    }

    [Fact]
    public void S20220_a_standing_sort_and_a_search_are_shown_as_the_drop_leaves_them()
    {
        // Sorted by name: x held over the first place stands last, where the sort puts it.
        var (layout, fence, config) = Made(ItemStyle.Grid, false, 3);
        var cells = FenceCells.Of(fence, config, Screen);
        var landed = Over(layout, fence, config, 0, "x");
        var sorted = DesktopFences.Preview(FenceIndex.Of(layout), landed, Id("x"), Screen, Box, order: (_, items) => [.. items.Order(StringComparer.Ordinal)])!;
        Assert.True(Lattice.Same(sorted.Rects[Id("x")], FenceCells.Cell(cells, 3)));
        Assert.True(Lattice.Same(sorted.Rects[Id("a")], FenceCells.Cell(cells, 0)));

        // A fence whose head searches takes no drop: neither shown nor dropped ([S-18810]).
        var searched = new HashSet<string>(["fence"], StringComparer.Ordinal);
        Assert.Null(DesktopFences.Preview(FenceIndex.Of(layout), landed, Id("x"), Screen, Box, searched)!.Target);
        layout.Find(Id("x"))!.Rect = landed[Id("x")];
        DesktopFences.Land(layout, [Id("x")], Id("x"), Screen, Box, searched: searched);
        Assert.Equal(3, config.Items.Count);
    }

    public static TheoryData<ItemStyle, bool, int, HeadPlace, bool> ResizedFences()
    {
        var fences = new TheoryData<ItemStyle, bool, int, HeadPlace, bool>();
        foreach (var kind in new[] { ItemStyle.Grid, ItemStyle.List, ItemStyle.RowList })
        {
            foreach (var transparent in new[] { false, true })
            {
                foreach (var head in Enum.GetValues<HeadPlace>())
                {
                    fences.Add(kind, transparent, 0, head, false);
                    fences.Add(kind, transparent, 2, head, false);
                    fences.Add(kind, transparent, 0, head, true);
                }
            }
        }

        return fences;
    }

    [Theory]
    [MemberData(nameof(ResizedFences))]
    public void S24268_a_held_resize_shows_exactly_what_letting_go_gives(ItemStyle kind, bool transparent, int scroll, HeadPlace head, bool rolled)
    {
        foreach (var (dx, dy, dw, dh) in new[] { (0, 0, 7, 0), (0, 0, -9, -11), (-6, 0, 6, 0), (4, 3, -4, -3), (0, 0, -30, -40), (0, 0, 1, 1) })
        {
            var (layout, fence, config) = Made(kind, transparent, 14, scroll, head: head);
            if (rolled)
            {
                RollUps.Roll(config.Head, up: true);
                DesktopFences.Lay(layout, Screen);
            }

            var to = new FracRect(fence.X + ((double)dx / Grid.Cols), fence.Y + ((double)dy / Grid.Rows), fence.W + ((double)dw / Grid.Cols), fence.H + ((double)dh / Grid.Rows));
            var before = layout.Widgets.ToDictionary(w => w.Id, w => w.Rect);
            var held = DesktopFences.Resized(FenceIndex.Of(layout), new Dictionary<string, FracRect>(StringComparer.Ordinal) { ["fence"] = to }, Screen)!;
            Assert.All(layout.Widgets, w => Assert.Equal(before[w.Id], w.Rect));

            fence.Rect = FenceCells.Landed(fence, to);
            DesktopFences.Lay(layout, Screen);
            Assert.Equal(DesktopFences.Hidden(layout, Screen).Order(), held.Hidden.Order());
            Assert.Equal(14, held.Rects.Count);
            Assert.All(held.Rects, r => Assert.True(Lattice.Same(layout.Find(r.Key)!.Rect, r.Value), $"{r.Key}: shown at {r.Value}, let go at {layout.Find(r.Key)!.Rect}"));
        }

        Assert.Null(DesktopFences.Resized(FenceIndex.Of(Made(kind, transparent, 3).Layout), new Dictionary<string, FracRect>(StringComparer.Ordinal) { [Id("x")] = default }, Screen));
    }

    [Fact]
    public void S24268_an_icon_goes_with_the_edge_at_once_and_glides_to_another_place()
    {
        var fence = new FracRect(0.2, 0.2, 0.3, 0.3);
        var icon = new FracRect(0.2, 0.25, 0.05, 0.05);
        Assert.True(DesktopFences.Carried(icon, icon with { X = 0.19 }, fence, fence with { X = 0.19, W = 0.31 }));
        Assert.True(DesktopFences.Carried(icon, icon with { W = 0.06 }, fence, fence with { W = 0.31 }));
        Assert.False(DesktopFences.Carried(icon, icon with { X = 0.25, Y = 0.3 }, fence, fence with { W = 0.25 }));
    }

    [Fact]
    public void S24898_a_fence_that_collects_takes_and_previews_only_what_its_rules_match()
    {
        // x is free, a and b are the fence's. It takes what has "x" in its name, and keeps what it holds.
        var (layout, fence, config) = Made(ItemStyle.Grid, transparent: false, count: 2);
        config.Source = FenceSource.Desktop;
        IReadOnlySet<string>? Closed(string rule, params string[] names)
        {
            config.Rules = new FenceRuleSet { NameContains = rule };
            return DesktopFences.Closed(FenceIndex.Of(layout), names.Select(n => Desk + n), key => new DesktopItem(key, key[Desk.Length..], DesktopItemKind.File));
        }

        Assert.Null(Closed("x", "x"));
        Assert.Null(Closed("x", "a"));
        Assert.Equal(["fence"], Closed("x", "y")!);
        Assert.Equal(["fence"], Closed("x", "x", "y")!);

        var landed = Over(layout, fence, config, 0, "x");
        Assert.NotNull(DesktopFences.Preview(FenceIndex.Of(layout), landed, Id("x"), Screen, Box, Closed("x", "x"))!.Target);

        // Refused: no cell of it, nothing makes room, and let go the icon is free beside it at once.
        var closed = Closed("other", "x");
        var moving = new HashSet<string>([Id("x")], StringComparer.Ordinal);
        var off = landed[Id("x")] with { X = landed[Id("x")].X + (2.0 / Grid.Cols) };
        Assert.Equal(off, DesktopFences.DropCell(FenceIndex.Of(layout), off, Screen, moving, closed));
        var preview = DesktopFences.Preview(FenceIndex.Of(layout), landed, Id("x"), Screen, Box, closed)!;
        Assert.Null(preview.Target);
        Assert.Empty(preview.Counts);
        Assert.Equal([Id("x")], preview.Rects.Keys);

        layout.Find(Id("x"))!.Rect = landed[Id("x")];
        DesktopFences.Land(layout, [Id("x")], Id("x"), Screen, Box, searched: closed);
        Assert.Equal([Desk + "a", Desk + "b"], config.Items);
        var (at, box) = (layout.Find(Id("x"))!.Rect, fence.Rect);
        Assert.False(at.X + (at.W / 2) > box.X && at.X + (at.W / 2) < box.Right && at.Y + (at.H / 2) > box.Y && at.Y + (at.H / 2) < box.Bottom);

        // One that holds what is put in it takes anything, whatever rules it has for new items.
        config.Source = FenceSource.Held;
        Assert.Null(Closed("other", "x"));
    }

    [Theory]
    [InlineData("a.png", false, true)]
    [InlineData("a.txt", false, false)]
    [InlineData("a.png.lnk", false, false)]
    [InlineData("a.png", true, false)]
    public void S24898_files_from_outside_are_judged_by_what_they_would_be_on_the_desktop(string name, bool folder, bool takes)
    {
        var rules = new FenceRuleSet { Types = [FenceFileType.Images] };
        var item = FenceRules.ItemAt(@"D:\Work\" + name, name, folder);
        Assert.Equal(takes, FenceRules.Takes(FenceSource.Desktop, rules, item));
        Assert.True(FenceRules.Takes(FenceSource.Held, rules, item));
        Assert.False(FenceRules.Takes(FenceSource.Search, rules, item));
    }

    [Fact]
    public void S20224_a_row_is_carried_by_the_part_it_was_grabbed_at()
    {
        var row = new FracRect(20.0 / Grid.Cols, 30.0 / Grid.Rows, 60.0 / Grid.Cols, 4.0 / Grid.Rows);
        foreach (var grab in new[] { 0.0, 0.1, 0.37, 0.5, 0.82, 1.0 })
        {
            var at = row.X + (grab * row.W);
            var grip = DesktopFences.Grip(row, at, Box.W, Screen);

            // An icon's width of the row, on the grid's lines, the pointer in it.
            Assert.Equal(Box.W, grip.W, 9);
            Assert.InRange(at, grip.X - 1e-9, grip.Right + 1e-9);
            Assert.True(grip.X >= row.X - 1e-9 && grip.Right <= row.Right + 1e-9);
            Assert.Equal(Math.Round(grip.X * Grid.Cols), grip.X * Grid.Cols, 6);
            Assert.Equal((row.Y, row.H), (grip.Y, grip.H));
        }

        // A row no wider than an icon is itself.
        Assert.Equal(row with { W = Box.W }, DesktopFences.Grip(row with { W = Box.W }, row.X, Box.W, Screen));
    }
}
