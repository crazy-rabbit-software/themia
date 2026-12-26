using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20791] [S-20792] What a widget with a title bar gives up as its box gets smaller, and in which order.</summary>
public sealed class HeadFormsTests
{
    private const double Band = 30;

    /// <summary>A dense row with a lead: a column of leads down to the least size.</summary>
    private static readonly HeadItem Row = HeadItem.Row(96, 40, lead: true);

    private static readonly HeadItem Tile = new(110, 100);

    [Theory]
    [InlineData(300, 230, HeadForm.Bar)]
    [InlineData(110, 100, HeadForm.Body)]
    [InlineData(110, 110, HeadForm.Bar)]
    [InlineData(110, 60, HeadForm.Headline)]
    [InlineData(160, 70, HeadForm.Bar)]
    [InlineData(160, 60, HeadForm.Body)]
    [InlineData(100, 30, HeadForm.Headline)]
    [InlineData(600, 20, HeadForm.Headline)]
    [InlineData(60, 60, HeadForm.Headline)]
    [InlineData(60, 160, HeadForm.Bar)]
    [InlineData(60, 130, HeadForm.Body)]
    [InlineData(20, 120, HeadForm.Body)]
    [InlineData(20, 80, HeadForm.Headline)]
    [InlineData(20, 60, HeadForm.Headline)]
    [InlineData(20, 20, HeadForm.Headline)]
    public void S20791_content_wins_over_chrome(double width, double height, HeadForm form)
        => Assert.Equal(form, HeadForms.Fit(width, height, Band, 60, Row));

    [Theory]
    [InlineData(110, 130, HeadForm.Bar)]
    [InlineData(110, 100, HeadForm.Body)]
    [InlineData(100, 400, HeadForm.Headline)]
    [InlineData(400, 90, HeadForm.Headline)]
    public void S20791_a_cell_that_does_not_fit_whole_is_the_headline(double width, double height, HeadForm form)
        => Assert.Equal(form, HeadForms.Fit(width, height, Band, 60, Tile));

    [Fact]
    public void S20791_a_larger_box_never_says_less_and_a_hidden_bar_never_comes()
    {
        foreach (var item in new[] { Row, Tile })
        {
            for (var width = 20.0; width <= 800; width += 10)
            {
                for (var height = 20.0; height <= 800; height += 10)
                {
                    var here = HeadForms.Fit(width, height, Band, 80, item);
                    Assert.True(HeadForms.Fit(width + 10, height, Band, 80, item) <= here, $"{width}x{height}, wider");
                    Assert.True(HeadForms.Fit(width, height + 10, Band, 80, item) <= here, $"{width}x{height}, taller");
                    Assert.NotEqual(HeadForm.Bar, HeadForms.Fit(width, height, 0, 80, item));
                }
            }
        }
    }

    [Theory]
    [InlineData(160, 100, true)]
    [InlineData(150, 100, false)]
    [InlineData(150, 200, true)]
    [InlineData(110, 200, true)]
    [InlineData(110, 190, false)]
    [InlineData(100, 400, false)]
    [InlineData(600, 90, false)]
    public void S21610_a_card_is_a_list_from_160_by_100_or_110_by_200(double width, double height, bool list)
        => Assert.Equal(list, HeadForms.IsList(width, height));

    /// <summary>
    /// [S-24471] (owner, 2026-12-26: "technically it would still fit the height but it hides the header") One grid cell at a time down from a new card, the bar and
    /// the items stay while the bar and one whole item fit, on a card drawn at 100, 125 and 150 %, and a taller item never asks for more than the 100 of any list.
    /// </summary>
    [Theory]
    [InlineData(1.0, 30, 60)]
    [InlineData(1.0, 40, 70)]
    [InlineData(1.0, 60, 90)]
    [InlineData(1.0, 90, 100)]
    [InlineData(1.25, 30, 64)]
    [InlineData(1.25, 40, 72)]
    [InlineData(1.5, 30, 66.6)]
    [InlineData(1.5, 40, 73.3)]
    public void S24471_a_list_keeps_its_title_bar_down_to_one_whole_item(double drawnAt, double item, double least)
    {
        var grid = new ItemGrid(ItemGrid.DefaultCell / drawnAt, drawnAt);
        var needs = HeadLayout.Height(grid) + grid.Whole(item);
        for (var cells = 40; cells > 0; cells--)
        {
            var height = cells * grid.Pitch;
            Assert.Equal(height >= least, HeadForms.IsList(200, height, least: needs));
            Assert.Equal(height >= least, HeadForms.IsSmallList(120, height, needs));
        }
    }

    /// <summary>A body with small forms of its own (the forecast's curve) is drawn at every size, the bar only over its real form.</summary>
    [Theory]
    [InlineData(300, 196, HeadForm.Bar)]
    [InlineData(300, 114, HeadForm.Bar)]
    [InlineData(300, 100, HeadForm.Body)]
    [InlineData(110, 100, HeadForm.Body)]
    [InlineData(600, 20, HeadForm.Body)]
    [InlineData(20, 20, HeadForm.Body)]
    public void S20791_a_body_with_its_own_forms_never_gives_way_to_the_bar(double width, double height, HeadForm form)
        => Assert.Equal(form, HeadForms.Fit(width, height, Band, 60, new HeadItem(96, 84, Own: true)));

    [Fact]
    public void S20792_the_search_leaves_then_the_chevron_then_the_title_gets_smaller_and_is_cut_last()
    {
        Assert.Equal(new HeadLine(true, true, true, true, 14), HeadForms.Bar(120, 60, 0, 28, 24));
        Assert.Equal(new HeadLine(false, true, false, true, 14), HeadForms.Bar(100, 60, 0, 28, 24));
        Assert.Equal(new HeadLine(false, false, false, true, 14), HeadForms.Bar(70, 60, 0, 28, 24));

        var small = HeadForms.Bar(45, 60, 0, 28, 24);
        Assert.InRange(small.Type, 9, 10.5);
        Assert.True(60 * small.Type / 14 <= 45);
        Assert.Equal(9, HeadForms.Bar(20, 60, 0, 28, 24).Type);
    }

    [Fact]
    public void S20960_a_whole_unit_stands_before_the_chevron_does()
    {
        // A title of 60: the whole figure (70) asks for its room and the chevron (28) leaves; where it has none, the brief one (45).
        HeadLine At(double room) => HeadForms.Bar(room, 60, 0, 0, 28, HeadForms.Overview(room - 60, 70, 45));
        Assert.Equal((true, false), (At(134).Overview, At(134).Chevron));
        Assert.Equal((true, true), (At(160).Overview, At(160).Chevron));
        Assert.Equal((true, false), (At(110).Overview, At(110).Chevron));
        Assert.Equal(45, HeadForms.Overview(69, 70, 45));
    }

    /// <summary>[S-20792] Rolled up: the count, then the name, then the overview, then the buttons; a wider bar never shows less.</summary>
    [Fact]
    public void S20792_a_rolled_up_bar_says_what_it_is_before_it_shows_a_button()
    {
        HeadLine At(double room) => HeadForms.Bar(room, 80, 0, 28, 24, overview: 40, mark: true);
        Assert.Equal((false, true), (At(16).Title, At(16).Overview));
        Assert.Equal((true, false), (At(60).Title, At(60).Overview));
        Assert.Equal((true, true, false), (At(120).Title, At(120).Overview, At(120).Chevron));
        Assert.Equal((true, false), (At(144).Chevron, At(144).Search));
        Assert.True(At(172).Search);

        var most = 0;
        for (var room = 36; room < 300; room++)
        {
            var line = At(room);
            var parts = (line.Title ? 1 : 0) + (line.Overview ? 1 : 0) + (line.Chevron ? 1 : 0) + (line.Search ? 1 : 0);
            Assert.True(parts >= most);
            most = parts;
        }
    }

    // ---- the picked icon ([S-23802]) ---------------------------------------------------------------

    /// <summary>The line of an open bar with an icon, as the head lays it: the icon's room first, the rest in what it leaves.</summary>
    private static (bool Icon, HeadSaid Said) Open(double room, double title, double search, double chevron, double[] phrase, bool figure)
    {
        var icon = HeadForms.HoldsIcon(room, title, figure && search + chevron <= 0 && phrase.Length > 0 ? HeadForms.PhraseGap + phrase[^1] : 0);
        return (icon, HeadForms.Say(room - (icon ? HeadForms.LeadRoom : 0), title, 0, 0, search, chevron, phrase, figure));
    }

    [Theory]
    [InlineData(60, 28, 24, false)]
    [InlineData(240, 28, 24, false)]
    [InlineData(60, 0, 0, true)]
    [InlineData(240, 0, 0, true)]
    [InlineData(20, 28, 0, false)]
    public void S23802_the_title_gives_way_before_the_picked_icon_and_nothing_runs_into_it(double title, double search, double chevron, bool figure)
    {
        double[] phrase = [80, 24];
        var stood = false;
        for (var room = 36; room <= 600; room++)
        {
            var (icon, said) = Open(room, title, search, chevron, phrase, figure);
            Assert.True(icon || !stood, $"{room}: a wider bar loses the icon");
            stood = icon;

            var left = room - (icon ? HeadForms.LeadRoom : 0) - (said.Line.Search ? search : 0) - (said.Line.Chevron ? chevron : 0)
                - (said.Phrase < 0 ? 0 : HeadForms.PhraseGap + phrase[said.Phrase]);
            Assert.True(left >= Math.Min(title, HeadForms.LeastLetters), $"{room}: {left} left for the title");

            // A cut title still has its icon, wherever two letters stand beside it.
            Assert.True(icon || room < HeadForms.LeadRoom + Math.Min(title, HeadForms.LeastLetters) + (figure ? HeadForms.PhraseGap + phrase[^1] : 0), $"{room}: no icon");

            // And the figure that outlasts the title's letters is never the icon's price.
            Assert.True(!figure || !icon || said.Phrase >= 0, $"{room}: the icon took the figure's room");
        }

        Assert.True(stood);
        Assert.True(Open(HeadForms.LeadRoom + HeadForms.LeastLetters, 240, 28, 24, [], false).Icon);
    }

    [Fact]
    public void S23802_rolled_up_the_figure_and_the_titles_first_letters_stand_beside_the_icon()
    {
        const double title = 120, letters = 30, overview = 48;
        for (var room = 36; room <= 400; room++)
        {
            var icon = HeadForms.HoldsIcon(room, title, overview, letters);
            var said = HeadForms.Up(room - (icon ? HeadForms.LeadRoom : 0), title, 0, 0, 28, 24, overview, mark: true, lead: false, letters);
            Assert.True(said.Line.Overview, $"{room}: no figure");
            Assert.True(!icon || said.Line.Title, $"{room}: an icon before no title");
        }

        Assert.True(HeadForms.HoldsIcon(HeadForms.LeadRoom + overview + letters, title, overview, letters));
        Assert.False(HeadForms.HoldsIcon(HeadForms.LeadRoom + overview + letters - 1, title, overview, letters));
    }

    [Fact]
    public void S23802_only_a_picked_icon_takes_room()
    {
        Assert.Equal(0, HeadForms.IconRoom(new HeadConfig()));
        Assert.Equal(0, HeadForms.IconRoom(null));
        Assert.Equal(HeadForms.LeadRoom, HeadForms.IconRoom(new HeadConfig { Icon = Glyphs.Flag }));
    }

    /// <summary>A price of 60 and a name of 40, a chevron of 24: narrower, the change goes, the chevron, the name, never the price.</summary>
    [Fact]
    public void S23965_a_figure_that_lasts_is_the_last_on_the_bar_and_what_left_stays_gone()
    {
        double[] phrase = [110, 60];
        HeadSaid Said(double room, bool lasts = true) => HeadForms.Say(room, 40, 0, 0, 0, 24, phrase, figure: true, lead: true, lasts: lasts);
        var before = (Phrase: 0, Chevron: true, Title: true, Lead: true);
        for (var room = 300.0; room >= 60; room--)
        {
            var said = Said(room);
            Assert.True(said.Phrase >= 0, $"no figure at {room}");
            Assert.True(said.Phrase >= before.Phrase && (before.Chevron || !said.Line.Chevron) && (before.Title || !said.Line.Title) && (before.Lead || !said.Lead), $"back at {room}");
            before = (said.Phrase, said.Line.Chevron, said.Line.Title, said.Lead);
        }

        Assert.False(before.Title);

        // Too narrow for the figure itself: the name, as every bar; and any other figure leaves before the name does.
        Assert.Equal((-1, true), (Said(59).Phrase, Said(59).Line.Title));
        Assert.Equal((-1, true), (Said(70, lasts: false).Phrase, Said(70, lasts: false).Line.Title));
    }

    [Theory]
    [InlineData(100, 30, true)]
    [InlineData(100, 160, true)]
    [InlineData(160, 60, true)]
    [InlineData(99, 400, false)]
    [InlineData(600, 20, false)]
    public void S24220_a_list_of_names_is_its_rows_in_every_card_that_holds_one(double width, double height, bool rows) => Assert.Equal(rows, HeadForms.HoldsRow(width, height));
}
