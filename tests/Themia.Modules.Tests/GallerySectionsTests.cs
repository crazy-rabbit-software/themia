using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-23980] [S-23982] The widget gallery's tabs in sections (owner, 2026-12-25: "the gallery should show every individual widget and also
/// every layout of it ... every widget has a header almost. this should not be. you should try to nicely pack and display the widgets").
/// </summary>
public sealed class GallerySectionsTests
{
    /// <summary>The tabs not in sections yet: neither laid by the rule nor holding every widget. Take one out here when its file is.</summary>
    private static readonly AddFolderId[] NotYet = [AddFolderId.System, AddFolderId.Devices, AddFolderId.QuickSettings];

    /// <summary>Kinds no tab shows, and why.</summary>
    private static readonly Dictionary<string, string> Elsewhere = new(StringComparer.Ordinal)
    {
        ["desktopItem"] = "a desktop icon: the icon gallery's, under Add icon ([S-23460])",
    };

    private static readonly AddFolderId[] InSections = [.. CuratedLayouts.Shipped().Except(NotYet)];

    private static IEnumerable<CuratedWidget> Cards(AddFolderId tab)
        => CuratedLayouts.Load(tab, 2)!.Columns.SelectMany(c => c.Sections).SelectMany(s => s.Widgets);

    /// <summary>A new widget cannot be forgotten: it stands in a tab, in every style it has (a card that names none is its kind's first look).</summary>
    [Fact]
    public void S23982_every_widget_stands_in_a_tab_in_every_style_it_has()
    {
        var shown = CuratedLayouts.Shipped().SelectMany(Cards).Select(c => (Pick: CuratedLayouts.PickOf(c.Pick)!.Value, c.Style))
            .Select(c => (c.Pick.Key, Style: c.Style?.ToUpperInvariant() ?? Default(c.Pick))).ToHashSet();
        var page = AddPage.Of([.. ModuleCatalog.Widgets.Select(w => w.Id)], ReadyMadeGroups.Offered());
        var home = page.Rail.Where(r => r.Id != AddFolderId.Start)
            .SelectMany(r => page.Sections(r.Id).SelectMany(s => s.Tiles.OfType<AddWidgetTile>()).Select(t => (t.Pick.Kind, r.Id)))
            .DistinctBy(h => h.Kind).ToDictionary(h => h.Kind, h => h.Id);
        var missing = new List<string>();
        foreach (var kind in ModuleCatalog.Widgets.Where(k => !Elsewhere.ContainsKey(k.Id.Value)))
        {
            if (home.TryGetValue(kind.Id, out var tab) && NotYet.Contains(tab))
            {
                continue;
            }

            foreach (var pick in kind.Picks)
            {
                IReadOnlyList<string?> styles = WidgetStyles.For(kind.Id) is { Count: > 0 } all ? [.. all.Select(s => s.Name.ToUpperInvariant())] : [null];
                missing.AddRange(styles.Where(s => !shown.Contains((pick.Key, s))).Select(s => $"{pick.Key}{(s is null ? "" : "@" + s)}"));
            }
        }

        Assert.True(missing.Count == 0, $"in no tab of the gallery (src/Themia.Core/Widgets/GalleryLayouts): {string.Join(", ", missing)}");
        Assert.All(Elsewhere.Keys, k => Assert.Contains(ModuleCatalog.Widgets, w => w.Id.Value == k));
    }

    private static string? Default(WidgetPick pick)
        => WidgetStyles.For(pick.Kind) is { Count: > 0 } styles && pick.CreateConfig() is IStyled styled ? styles.First(s => s.Value == styled.StyleValue).Name.ToUpperInvariant() : null;

    /// <summary>One quiet title a section, no name over a card and no card with a title bar of its own.</summary>
    [Fact]
    public void S23980_a_section_says_its_widgets_name_once_and_no_card_has_a_title_bar()
    {
        Assert.NotEmpty(InSections);
        foreach (var tab in InSections)
        {
            var layout = CuratedLayouts.Load(tab, 2)!;
            Assert.False(layout.Titles, $"{tab}: a name over every card");
            Assert.All(layout.Columns.SelectMany(c => c.Sections), s => Assert.False(string.IsNullOrWhiteSpace(s.Title), $"{tab}: a section without its title"));
            foreach (var card in Cards(tab))
            {
                Assert.True(HeadedBoxesTests.ConfigOf(card) is not IHeaded { Head.Place: not HeadPlace.Hidden }, $"{tab}: {card.Pick} has a title bar of its own");
            }
        }
    }

    /// <summary>Packed: one cell between two cards and no hole in a section, every column of a tab ending on one row.</summary>
    [Fact]
    public void S23980_a_tab_has_no_hole_and_its_columns_end_on_one_row()
    {
        foreach (var tab in InSections)
        {
            var sheet = CuratedBento.Lay(tab, LocalText.Fixed(tab.ToString()), CuratedLayouts.Load(tab, 0)!, CuratedFit.AsStored, 0, 3);
            Assert.Single(sheet.Areas.GroupBy(a => a.Slot.Column).Select(c => c.Max(a => a.Box.Bottom)).Distinct());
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

    /// <summary>[S-23981] A card without a title bar takes less room than one with it: the gallery holds it to the sizing of what it shows.</summary>
    [Fact]
    public void S23981_a_curated_card_is_held_to_the_sizing_of_its_own_config()
    {
        var screen = new ScreenMetrics(1920, 1080);
        foreach (var card in InSections.SelectMany(Cards))
        {
            var sizing = SizeFit.Of(HeadedBoxesTests.ConfigOf(card));
            var limits = SizeFit.Limits(sizing, screen, 1)!;
            var (w, h) = new GallerySizes(screen, 1, 147).Curated.Size(card with { W = 1, H = 1 }, 147);
            var (cols, rows) = GridGeometry.GridDims(screen);
            Assert.Equal(((int)Math.Ceiling((limits.Width.Min * cols) - 1e-6), (int)Math.Ceiling((limits.Height.Min * rows) - 1e-6)), (w, h));
        }
    }
}
