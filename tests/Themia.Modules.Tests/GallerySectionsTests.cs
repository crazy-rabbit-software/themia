using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-23980]..[S-23984] The widget gallery's tabs in sections (owner, 2026-12-25: "the gallery should show every individual widget and also
/// every layout of it ... every widget has a header almost. this should not be. you should try to nicely pack and display the widgets"; 2026-12-26:
/// "you can obviously still show the headers of the widgets themselves. what was not that good before was just that there was an additional
/// header over almost every widget as well").
/// </summary>
public sealed class GallerySectionsTests
{
    /// <summary>Kinds no tab shows, and why.</summary>
    private static readonly Dictionary<string, string> Elsewhere = new(StringComparer.Ordinal)
    {
        ["desktopItem"] = "a desktop icon: the icon gallery's, under Add icon ([S-23460])",
        ["weatherUv"] = "reads as the air's UV index beside it, card for card ([S-23985])",
        ["weatherSunrise"] = "reads as Sunrise beside it ([S-23985])",
        ["weatherSunset"] = "reads as Sunset beside it ([S-23985])",
    };

    private static readonly AddFolderId[] InSections = [.. CuratedLayouts.Shipped()];

    /// <summary>
    /// The owner's own arrangement, a row of columns by look with the small buttons under them: its columns end where their buttons do, so it is
    /// not held to even feet and full sections. Every other rule is its too.
    /// </summary>
    private const AddFolderId OwnersOwn = AddFolderId.QuickSettings;

    /// <summary>[S-17162] The view on a 1920 by 1080 display, in blocks.</summary>
    private const int View = 147;

    private static IEnumerable<CuratedWidget> Cards(AddFolderId tab)
        => CuratedLayouts.Load(tab, 2)!.Columns.SelectMany(c => c.Sections).SelectMany(s => s.Widgets);

    /// <summary>A new widget cannot be forgotten: it stands in a tab, in every style it has (a card that names none is its kind's first look).</summary>
    [Fact]
    public void S23982_every_widget_stands_in_a_tab_in_every_style_it_has()
    {
        var shown = CuratedLayouts.Shipped().SelectMany(Cards).Select(c => (Pick: CuratedLayouts.PickOf(c.Pick)!.Value, c.Style))
            .Select(c => (c.Pick.Key, Style: c.Style?.ToUpperInvariant() ?? Default(c.Pick))).ToHashSet();
        var missing = new List<string>();
        foreach (var kind in ModuleCatalog.Widgets.Where(k => !Elsewhere.ContainsKey(k.Id.Value)))
        {
            foreach (var pick in kind.Picks)
            {
                IReadOnlyList<string?> styles = WidgetStyles.For(kind.Id) is { Count: > 0 } all ? [.. all.Select(s => s.Name.ToUpperInvariant())] : [null];
                missing.AddRange(styles.Where(s => !shown.Contains((pick.Key, s))).Select(s => $"{pick.Key}{(s is null ? "" : "@" + s)}"));
            }
        }

        Assert.True(missing.Count == 0, $"in no tab of the gallery (src/Themia.Core/Widgets/GalleryLayouts): {string.Join(", ", missing)}");
        Assert.All(Elsewhere.Keys, k => Assert.Contains(ModuleCatalog.Widgets, w => w.Id.Value == k));
    }

    /// <summary>[S-24707] What the website lists: every widget but those no tab shows.</summary>
    [Fact]
    public void S24707_the_widgets_shown_are_all_but_those_that_stand_elsewhere()
    {
        var all = ModuleCatalog.Widgets.Where(k => !Elsewhere.ContainsKey(k.Id.Value)).SelectMany(k => k.Picks).Select(p => p.Key);
        Assert.Equal(all.Order(StringComparer.Ordinal), CuratedLayouts.Shown().Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Once each (owner, 2026-12-26: "dont show the same layout of the same widget duplicate"): another size, glyph or chart is no other layout.
    /// Quick settings' small buttons are the owner's own: an icon alone beside the named button.
    /// </summary>
    [Fact]
    public void S23985_no_layout_of_a_widget_stands_twice()
    {
        var twice = InSections.Where(t => t != OwnersOwn).SelectMany(Cards)
            .Select(c => (Pick: CuratedLayouts.PickOf(c.Pick)!.Value, c.Style))
            .GroupBy(c => (c.Pick.Key, Style: c.Style?.ToUpperInvariant() ?? Default(c.Pick)))
            .Where(g => g.Count() > 1).Select(g => $"{g.Key.Key}{(g.Key.Style is { } style ? "@" + style : "")} x{g.Count()}").ToList();
        Assert.True(twice.Count == 0, $"the same layout more than once: {string.Join(", ", twice)}");
    }

    private static string? Default(WidgetPick pick)
        => WidgetStyles.For(pick.Kind) is { Count: > 0 } styles && pick.CreateConfig() is IStyled styled ? styles.First(s => s.Value == styled.StyleValue).Name.ToUpperInvariant() : null;

    /// <summary>What a card says of itself: the name in its own title bar or beside its one reading; null where it shows none (a clock, a date).</summary>
    private static string? NameOn(CuratedWidget card)
        => HeadedBoxesTests.ConfigOf(card) switch
        {
            IHeaded { Head: { Place: not HeadPlace.Hidden } head } => HeadLayout.Title(head.Title, CuratedLayouts.PickOf(card.Pick)!.Value.Name),
            IMetric => CuratedLayouts.PickOf(card.Pick)!.Value.Name,
            _ => null,
        };

    /// <summary>A card is its widget as it is by default, its own title bar with it: nothing in a file hides, moves or renames one.</summary>
    [Fact]
    public void S23983_a_card_keeps_its_widgets_own_title_bar()
    {
        Assert.NotEmpty(InSections);
        var off = InSections.SelectMany(tab => Cards(tab).Where(c => c.Config?.ContainsKey("head") == true).Select(c => $"{tab}: {c.Pick}@{c.Style}")).ToList();
        Assert.True(off.Count == 0, $"cards whose title bar the file changes: {string.Join(", ", off)}");
    }

    /// <summary>No second title: none over a card, and a section has one only where a card in it does not say its own name.</summary>
    [Fact]
    public void S23983_a_section_has_a_title_only_where_its_cards_do_not_say_their_own_name()
    {
        var twice = new List<string>();
        foreach (var tab in InSections)
        {
            var layout = CuratedLayouts.Load(tab, 2)!;
            Assert.False(layout.Titles, $"{tab}: a name over every card");
            foreach (var section in layout.Columns.SelectMany(c => c.Sections).Where(s => s.Title is not null))
            {
                var names = section.Widgets.Select(NameOn).ToList();
                if (names.TrueForAll(n => n is not null))
                {
                    twice.Add($"{tab}: '{section.Title}' over cards that say their name ({string.Join(", ", names.Distinct())})");
                }
                else if (names.Contains(section.Title, StringComparer.OrdinalIgnoreCase))
                {
                    twice.Add($"{tab}: '{section.Title}' repeats a card's own title");
                }
            }
        }

        Assert.True(twice.Count == 0, string.Join("; ", twice));
    }

    /// <summary>Without a title over them a widget's layouts are found by where they stand: next to each other (Quick settings is grouped by look).</summary>
    [Fact]
    public void S23980_a_widgets_layouts_stand_together()
    {
        var apart = new List<string>();
        foreach (var tab in InSections.Where(t => t != OwnersOwn))
        {
            var sheet = Sheet(tab);
            foreach (var kind in sheet.Tiles.GroupBy(t => t.Piece.Pick!.Value.Key))
            {
                var left = kind.Select(sheet.CardOf).ToList();
                var reached = new Queue<CellBox>([left[0]]);
                left.RemoveAt(0);
                while (reached.TryDequeue(out var from))
                {
                    foreach (var near in left.Where(c => c.X <= from.Right + CuratedBento.ColumnGap && from.X <= c.Right + CuratedBento.ColumnGap && c.Y <= from.Bottom + 1 && from.Y <= c.Bottom + 1).ToList())
                    {
                        left.Remove(near);
                        reached.Enqueue(near);
                    }
                }

                if (left.Count > 0)
                {
                    apart.Add($"{tab}: {kind.Key}");
                }
            }
        }

        Assert.True(apart.Count == 0, $"widgets whose layouts stand apart: {string.Join(", ", apart)}");
    }

    private static GallerySheet Sheet(AddFolderId tab)
        => CuratedBento.Lay(tab, LocalText.Fixed(tab.ToString()), CuratedLayouts.Load(tab, 0)!, CuratedFit.AsStored, 0, 3);

    /// <summary>Nothing is wider than the view on a 1920 by 1080 display: a tab scrolls down alone.</summary>
    [Fact]
    public void S23984_a_tab_is_no_wider_than_the_view()
        => Assert.All(InSections, tab => Assert.True(Sheet(tab).Cols <= View, $"{tab}: {Sheet(tab).Cols} blocks wide, the view {View}"));

    /// <summary>Packed: one cell between two cards and no hole in a section, every column of a tab ending on one row.</summary>
    [Fact]
    public void S23984_a_tab_has_no_hole_and_its_columns_end_on_one_row()
    {
        foreach (var tab in InSections.Where(t => t != OwnersOwn))
        {
            var sheet = Sheet(tab);
            var feet = sheet.Areas.GroupBy(a => a.Slot.Column).Select(c => c.Max(a => a.Box.Bottom)).ToList();
            Assert.True(feet.Distinct().Count() == 1, $"{tab}: its columns end at {string.Join(", ", feet)}");
            foreach (var area in sheet.Areas)
            {
                var cards = sheet.Tiles.Where(t => t.Slot!.Value with { Widget = -1 } == area.Slot).Select(sheet.CardOf).ToList();
                var column = sheet.Columns[area.Slot.Column];
                bool Empty(int x, int y) => !cards.Any(c => x >= c.X && x < c.Right && y >= c.Y && y < c.Bottom);
                for (var y = area.Room; y < area.Box.Bottom - 1; y++)
                {
                    for (var x = column.X; x < column.Right - 1; x++)
                    {
                        Assert.False(Empty(x, y) && Empty(x + 1, y) && Empty(x, y + 1) && Empty(x + 1, y + 1), $"{tab}: section {area.Slot} has a hole at {x},{y}");
                    }
                }

                Assert.Equal((column.X, column.Right), (cards.Min(c => c.X), cards.Max(c => c.Right)));
            }
        }
    }

    /// <summary>[S-23981] What a card shows decides its room (a hidden title bar takes none): the gallery holds it to the sizing of what it shows.</summary>
    [Fact]
    public void S23981_a_curated_card_is_held_to_the_sizing_of_its_own_config()
    {
        var screen = new ScreenMetrics(1920, 1080);
        var off = new List<string>();
        foreach (var card in InSections.SelectMany(Cards))
        {
            var sizing = SizeFit.Of(HeadedBoxesTests.ConfigOf(card));
            var limits = SizeFit.Limits(sizing, screen, 1)!;
            var (w, h) = new GallerySizes(screen, 1, View).Curated.Size(card with { W = 1, H = 1 }, View);
            var (cols, rows) = GridGeometry.GridDims(screen);
            var least = ((int)Math.Ceiling((limits.Width.Min * cols) - 1e-6), (int)Math.Ceiling((limits.Height.Min * rows) - 1e-6));
            if (least != (w, h))
            {
                off.Add($"{card.Pick}@{card.Style}: {(w, h)}, its sizing {least}");
            }
        }

        Assert.True(off.Count == 0, string.Join("; ", off));
    }
}
