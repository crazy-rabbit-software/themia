using Themia.Core.Model;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-18800]..[S-18804] The head base: the fence's title bar as every head's row, its search as a state and its filter.</summary>
public sealed class HeadBaseTests
{
    [Fact]
    public void S18800_the_head_is_the_fences_title_bar_in_whole_grid_cells()
    {
        Assert.Equal(FenceGrid.TitleDip, HeadLayout.Natural);
        Assert.Equal(30, HeadLayout.Height(ItemGrid.Default()));
        Assert.Equal(30, HeadLayout.NaturalBand);
        foreach (var cell in new[] { 9.5, 10, 10.5, 12 })
        {
            var grid = new ItemGrid(cell);
            var height = HeadLayout.Height(grid);
            Assert.True(grid.IsWhole(height), $"{height} is whole cells of {cell}");
            Assert.True(height >= HeadLayout.Natural && height < HeadLayout.Natural + grid.Pitch);
        }
    }

    [Fact]
    public void S18800_the_search_icon_glyph_stands_on_the_inset_and_follows_the_parts_by_their_gap()
    {
        Assert.Equal(4, HeadLayout.ButtonOverhang);
        Assert.Equal(0, HeadLayout.GapBeforeSearch(afterButton: true));

        // Glyph to glyph the parts' gap: the gap and the button's own padding before its glyph.
        Assert.Equal(HeadLayout.PartGap, HeadLayout.GapBeforeSearch(afterButton: false) + HeadLayout.ButtonOverhang);
    }

    [Fact]
    public void S19904_over_items_that_stand_apart_the_head_has_no_side_inset_and_its_button_ends_on_the_edge()
    {
        // WR-118: "then the header should go edge to edge without any padding".
        Assert.Equal(0, HeadLayout.SideInset(apart: true));
        Assert.Equal(0, HeadLayout.Overhang(apart: true));

        // Without the gap the fence's title bar as it was: the 12 inset, the glyph on it.
        Assert.Equal(HeadLayout.Side, HeadLayout.SideInset(apart: false));
        Assert.Equal(HeadLayout.ButtonOverhang, HeadLayout.Overhang(apart: false));
    }

    [Fact]
    public void S18801_a_kinds_sizing_counts_the_head_at_its_least_natural_and_most()
    {
        var body = WidgetSizing.Range(new(220, 60), new(300, 200), new(800, 640));
        var head = HeadLayout.Over(body, new HeadConfig());
        Assert.Equal(90, head.Min.Height);
        Assert.Equal(230, head.Natural.Height);
        Assert.Equal(670, head.Max.Height);
        Assert.Equal(body.Min.Width, head.Min.Width);
        Assert.Equal(body.Max.Width, head.Max.Width);

        // A relaxed most stays the ceiling.
        var relaxed = HeadLayout.Over(SizeStretch.Relax(body), new HeadConfig());
        Assert.Equal(SizeStretch.Ceiling, relaxed.Max.Height);
    }

    [Theory]
    [InlineData("  Work  ", "Work")]
    [InlineData("Wo\u0007rk", "Work")]
    [InlineData("Contacts", "")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void S18802_a_title_typed_is_cleaned_and_the_default_is_kept_as_none(string? typed, string kept)
    {
        Assert.Equal(kept, HeadLayout.CleanTitle(typed, "Contacts"));
    }

    [Fact]
    public void S18802_a_long_title_is_cut_and_an_empty_one_shows_the_default()
    {
        Assert.Equal(HeadLayout.MaxTitle, HeadLayout.CleanTitle(new string('x', 200), "Contacts").Length);
        Assert.Equal("Contacts", HeadLayout.Title(string.Empty, "Contacts"));
        Assert.Equal("Family", HeadLayout.Title("Family", "Contacts"));
    }

    [Fact]
    public void S18803_the_icon_opens_the_search_and_again_closes_and_empties_it()
    {
        var search = new HeadSearch();
        Assert.False(search.Typed("abc"));
        Assert.True(search.Press());
        Assert.True(search.Open);
        Assert.True(search.Typed("abc"));
        Assert.Equal("abc", search.Query);
        Assert.False(search.Typed("abc"));
        Assert.True(search.Press());
        Assert.False(search.Open);
        Assert.Equal(string.Empty, search.Query);
    }

    [Fact]
    public void S18803_escape_closes_with_words_and_a_box_left_empty_closes_but_one_with_words_stays()
    {
        var search = new HeadSearch();
        search.Press();
        search.Typed("ana");
        Assert.False(search.Left("ana"));
        Assert.True(search.Open);
        Assert.True(search.Escape());
        Assert.False(search.Open);
        Assert.Equal(string.Empty, search.Query);
        Assert.False(search.Escape());

        search.Press();
        Assert.True(search.Left(string.Empty));
        Assert.False(search.Open);
    }

    [Fact]
    public void S20110_the_button_is_the_cross_while_the_search_is_open_and_the_magnifier_after_every_way_out()
    {
        Func<HeadSearch, bool>[] waysOut =
        [
            search => search.Press(),
            search => search.Escape(),
            search => search.Close(),
            search => search.Typed(string.Empty) && search.Left(string.Empty),
        ];
        foreach (var end in waysOut)
        {
            var search = new HeadSearch();
            Assert.Equal(Glyphs.Search, search.Glyph);
            search.OpenIt();
            Assert.Equal(Glyphs.Dismiss, search.Glyph);
            search.Typed("ana");
            Assert.False(search.Left("ana"));
            Assert.Equal(Glyphs.Dismiss, search.Glyph);
            Assert.True(end(search));
            Assert.Equal(Glyphs.Search, search.Glyph);
        }
    }

    [Fact]
    public void S20111_the_cross_pressed_on_an_empty_input_ends_the_search_and_the_next_press_opens_it()
    {
        var search = new HeadSearch();
        search.Down();
        search.Press();
        Assert.True(search.Open);

        // The press takes the keys from the empty input, which closes before the tap.
        search.Down();
        Assert.True(search.Left(string.Empty));
        search.Press();
        Assert.False(search.Open);

        search.Down();
        Assert.True(search.Press());
        Assert.True(search.Open);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("ana", true)]
    [InlineData("ANA silva", true)]
    [InlineData("silva design", true)]
    [InlineData("silva finance", false)]
    [InlineData("bob", false)]
    public void S18804_every_word_of_the_search_is_found_in_one_of_the_items_words(string query, bool matches)
    {
        Assert.Equal(matches, HeadSearch.Matches(query, "Ana Silva", "Design review", null));
    }

    [Fact]
    public void S18804_the_filter_keeps_the_matching_items_in_their_order()
    {
        string[] items = ["Budget 2027", "Expenses October", "budget notes"];
        Assert.Equal(["Budget 2027", "budget notes"], HeadSearch.Filter(items, "budget", i => [i]));
        Assert.Same(items, HeadSearch.Filter(items, "  ", i => [i]));
        Assert.Empty(HeadSearch.Filter(items, "zzz", i => [i]));
    }

    [Fact]
    public void S18805_a_kit_list_is_searched_by_its_items_title_and_subtitle()
    {
        KitItem[] mail = [new("1", "Ana Silva", "Design review at 11", "the preview mentions budget"), new("2", "Dana Ruiz", "Quarterly numbers")];
        Assert.Equal(["1"], KitSearch.Found(mail, "design").Select(i => i.Id));
        Assert.Equal(["2"], KitSearch.Found(mail, "dana quarterly").Select(i => i.Id));
        Assert.Empty(KitSearch.Found(mail, "budget"));
        Assert.Equal(2, KitSearch.Found(mail, string.Empty).Count);
        Assert.True(KitSearch.HidesAll(2, 0, "budget"));
        Assert.False(KitSearch.HidesAll(0, 0, "budget"));
        Assert.False(KitSearch.HidesAll(2, 0, " "));
    }

    [Fact]
    public void S20452_an_item_that_says_what_is_searched_is_read_by_that_alone_and_whole()
    {
        var whole = string.Concat(Enumerable.Repeat("filler ", 500)) + "signature";
        var items = KitItems.Clean([new("1", "Dear team", "3,509 characters", Search: whole), new("2", "Characters of a play")]);

        // Past every bound a drawn text is cut to; the caption beside it is not what was asked for.
        Assert.Equal(["1"], KitSearch.Found(items, "signature").Select(i => i.Id));
        Assert.Equal(["2"], KitSearch.Found(items, "characters").Select(i => i.Id));
    }

    [Fact]
    public void S18801_the_body_is_planned_on_the_card_less_the_heads_band()
    {
        Assert.Equal(new WidgetArea(300, 210), HeadLayout.Body(new WidgetArea(300, 240)));
        Assert.Equal(0, HeadLayout.Body(new WidgetArea(300, 20)).Height);

        // A larger grid's band is its whole cells; an area not measured yet stays as it is.
        Assert.Equal(240 - HeadLayout.Height(new WidgetArea(300, 240, Cell: 12).Grid()), HeadLayout.Body(new WidgetArea(300, 240, Cell: 12)).Height);
        Assert.Equal(new WidgetArea(0, 0), HeadLayout.Body(new WidgetArea(0, 0)));
    }
}
