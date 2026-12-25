using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Header.Tests;

/// <summary>[S-9600]..[S-9603] The Header widget's rules.</summary>
public sealed class HeaderTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("header"));

    [Fact]
    public void S9600_a_clone_keeps_title_glyph_and_caption()
    {
        var config = new HeaderConfig { Text = "Weather", Glyph = "", Caption = "Zürich" };
        var copy = Assert.IsType<HeaderConfig>(config.Clone());
        Assert.NotSame(config, copy);
        Assert.Equal((config.Text, config.Glyph, config.Caption), (copy.Text, copy.Glyph, copy.Caption));
    }

    [Fact]
    public void S9600_repair_keeps_one_short_line_and_drops_a_glyph_that_is_not_one()
    {
        var config = new HeaderConfig { Text = " My\r\nday ", Caption = new string('x', 120), Glyph = "AB" };
        Assert.Equal(3, config.Repair().Count);
        Assert.Equal("My day", config.Text);
        Assert.Equal(HeaderText.MostText, config.Caption.Length);
        Assert.Equal(string.Empty, config.Glyph);

        var fine = new HeaderConfig { Text = "This PC", Glyph = "" };
        Assert.Empty(fine.Repair());
    }

    [Fact]
    public void S9601_a_new_one_is_the_heading_four_cells_high_whatever_it_says()
    {
        Assert.Equal((300.0, 40.0), (Kind.SizingOf(new HeaderConfig()).Natural.Width, Kind.SizingOf(new HeaderConfig()).Natural.Height));
        Assert.Equal(40, Kind.SizingOf(new HeaderConfig { Text = "Weather", Caption = "Today" }).Natural.Height);
        Assert.Equal(string.Empty, new HeaderConfig().Glyph);
    }

    [Fact]
    public void S9602_title_and_caption_are_typed_in_place_S9604_and_the_place_is_its_location_alone()
    {
        var saves = 0;
        var header = new HeaderConfig { Text = "Weather" };
        var menu = new Themia.Sdk.WinUI.WidgetMenuLines(() => saves++);
        new HeaderModule().MenuLines(menu, header);

        // Title, Caption, Icon; then the Location alone: no Show the place, no Use my location (owner, 2026-11-19).
        var lines = menu.Lines.Where(l => !l.IsSeparator).ToList();
        Assert.Equal(4, lines.Count);
        var title = lines[0].Field!;
        var caption = lines[1].Field!;
        Assert.NotNull(lines[2].Icon);
        Assert.NotNull(lines[3].Search);
        Assert.Equal(SharedSettings.Place.Key, lines[3].Shares);
        Assert.True(menu.Lines[3].IsSeparator);

        Assert.Equal("Weather", title.Initial);
        title.Done(" Weather now ");
        caption.Done("Zürich");
        title.Done("Weather");
        Assert.Equal(("Weather now", "Zürich"), (header.Text, header.Caption));
        Assert.Equal(2, saves);
        Assert.DoesNotContain(menu.Lines, l => l.Asks);
    }

    [Theory]
    [InlineData(" My\r\nday ", "My day")]
    [InlineData("  ", "")]
    [InlineData("", "")]
    [InlineData("Title", "")]
    [InlineData("Title page", "Title page")]
    public void S23700_a_title_typed_over_the_one_that_stands_is_one_line_and_nothing_or_the_quiet_word_clears_it(string typed, string kept)
        => Assert.Equal(kept, HeaderText.Typed(typed, "Title"));

    [Fact]
    public void S9600_it_aligns_its_block_and_starts_on_a_card_like_any_widget()
    {
        Assert.IsAssignableFrom<IContentAligned>(new HeaderConfig());
        Assert.Equal(WidgetTraits.HasItems, Kind.Traits);
        Assert.False(HeaderText.IsGlyph("ab"));
        Assert.True(HeaderText.IsGlyph(string.Empty));
        Assert.True(HeaderText.IsGlyph(""));
    }

    [Fact]
    public void S9604_it_says_its_title_the_places_city_alone_and_its_caption()
    {
        var none = HeaderText.Said(new HeaderConfig(), "Title");
        Assert.Equal(("Title", true, "", ""), (none.Title, none.Untitled, none.Place, none.Caption));

        var placed = HeaderText.Said(new HeaderConfig { Text = "Weather", Caption = "Today", Latitude = 47.37, Longitude = 8.54, PlaceName = "Zürich, Zurich, Switzerland" }, "Title");
        Assert.Equal(("Weather", false, "Zürich", "Today"), (placed.Title, placed.Untitled, placed.Place, placed.Caption));
    }
}
